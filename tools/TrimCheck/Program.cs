// Touches every code path that serializes or deserializes, so the trimmer has
// something to complain about if one of them stopped using the source
// generator. It is never expected to reach a network.
using System;
using System.IO;
using System.Text;
using Fingerly;

using var fingerly = new FingerlyClient(new FingerlyOptions
{
    SecretKey = "fly_sk_production_trimcheck",
    Endpoint = "http://127.0.0.1:9",
    AllowInsecureLoopback = true,
    Timeout = TimeSpan.FromMilliseconds(250),
});

await Expect<FingerlyException>(() => fingerly.Events.GetAsync("r1"));
await Expect<FingerlyException>(
    () => fingerly.Events.ListAsync(new EventListOptions { Level = "high", Limit = 5 }));
await Expect<FingerlyException>(() => fingerly.Events.ConsumeAsync("r1"));
await Expect<FingerlyException>(
    () => fingerly.Events.VerifyAsync("r1", new VerifyOptions { Tag = "checkout" }));
await Expect<FingerlyException>(() => fingerly.DeviceCheck.QueryAsync("r1"));
await Expect<FingerlyException>(
    () => fingerly.DeviceCheck.WriteAsync("r1", new DeviceCheckWrite { Bit0 = true }));
await Expect<FingerlyException>(() => fingerly.Agents.ReportSightingsAsync(
    [new AgentSighting { UserAgent = "GPTBot/1.4", ClientIp = "203.0.113.7", Host = "shop.example" }]));

Console.WriteLine(Webhooks.Verify(
    "whsec", Encoding.UTF8.GetBytes("{}"), "1800000000", "sha256=nope"));
Console.WriteLine(Webhooks.Parse(Encoding.UTF8.GetBytes(
    """{"id":"evt_1","type":"t","version":1,"organization_id":"o","environment":"live","created_at":"2026-09-17T12:00:00Z","data":{}}""")).Id);
// The typed data of every identification webhook goes through the source
// generator too, unknown groups included.
Console.WriteLine(Webhooks.Parse(Encoding.UTF8.GetBytes(
    """{"id":"evt_2","type":"identification.refused","version":1,"organization_id":"o","environment":"live","created_at":"2026-09-17T12:00:00Z","data":{"request_id":"r","sdk_key_id":"k","project_id":null,"reason":"rate_limited","status":429,"retry_after_seconds":1,"scope":"key","suppressed":0}}""")).Refusal);
await Expect<FingerlyException>(() => System.Threading.Tasks.Task.FromResult(Webhooks.Parse(Encoding.UTF8.GetBytes(
    """{"id":"evt_3","type":"visitor.suspect","version":1,"organization_id":"o","environment":"live","created_at":"2026-09-17T12:00:00Z","data":{"request_id":"r","signals":{"future_group":{}}}}"""))));

using var proxy = new FingerlyProxy(new FingerlyProxyOptions
{
    ProxyKey = "fly_px_production_trimcheck",
    Path = "/k7x2qm4a",
    Upstream = "http://127.0.0.1:9",
    AllowInsecureLoopback = true,
    ClientIp = _ => "203.0.113.7",
});
var request = new ProxyRequest("POST", "/k7x2qm4a")
{
    Body = new MemoryStream(Encoding.UTF8.GetBytes("{}")),
};
request.AddHeader("X-API-Key", "fly_pk_production_trimcheck");
request.AddHeader("Origin", "https://shop.example");
Console.WriteLine((await proxy.HandleAsync(request)).Status);

await using (var sightings = new AgentSightings(fingerly, new AgentSightingsOptions { ClientIp = _ => "203.0.113.7" }))
{
    var served = new ProxyRequest("GET", "/");
    served.AddHeader("User-Agent", "GPTBot/1.4");
    sightings.Report(served, "text/html");
    await sightings.FlushAsync();
    Console.WriteLine(sightings.Lookup(served).IsUnknown);
}

Console.WriteLine("trim check ok");

static async System.Threading.Tasks.Task Expect<T>(Func<System.Threading.Tasks.Task> call)
    where T : Exception
{
    try
    {
        await call();
    }
    catch (T failure)
    {
        Console.WriteLine(failure.GetType().Name);
        return;
    }
    throw new InvalidOperationException("expected " + typeof(T).Name);
}
