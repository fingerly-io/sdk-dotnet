using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Fingerly.Tests;

public class EventsServiceTest
{
    private const string SecretKey = "fly_sk_staging_abc123";
    private static readonly string EventJson = Fixtures.EventRead(ev => ev["extra"] = 1);
    private const string NotFound =
        """{"error":{"code":"event_not_found"},"request_id":"trace"}""";

    [Fact]
    public async Task KeepsTheResponseBodyAsItArrived()
    {
        await using TestApi api = await TestApi.RespondAsync(200, EventJson);
        using FingerlyClient fingerly = Client(api);

        EventRead read = await fingerly.Events.GetAsync("r1");

        // A key this SDK does not know about is still reachable, on the event
        // and on the whole body.
        Assert.Equal(1, read.Event.Raw.GetProperty("extra").GetInt32());
        Assert.Equal(1, read.Raw.GetProperty("event").GetProperty("extra").GetInt32());
    }

    [Fact]
    public async Task ReadsTheEventAndWhatTheReadAddsBesideIt()
    {
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.Named("event_read_archived").Json);
        using FingerlyClient fingerly = Client(api);

        EventRead read = await fingerly.Events.GetAsync("r1");

        Assert.Equal("01a0a7f2-8b61-7d05-a3c9-1e4f7a2b6c80", read.Event.ProjectId);
        Assert.True(read.HasDocument);
        Assert.Equal(new DateTimeOffset(2026, 9, 17, 12, 1, 0, TimeSpan.Zero), read.ConsumedAt);
        Assert.Equal(System.Text.Json.JsonValueKind.Object, read.Document?.ValueKind);
    }

    [Fact]
    public async Task ReadsEveryPartOfTheEvent()
    {
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.EventRead());
        using FingerlyClient fingerly = Client(api);

        EventObject ev = (await fingerly.Events.GetAsync("r1")).Event;

        Assert.Equal(new DateTimeOffset(2026, 9, 16, 9, 41, 12, 482, TimeSpan.Zero), ev.OccurredAt);
        Assert.Equal(Environments.Production, ev.Environment);
        Assert.Equal("checkout:8412", ev.Tag);
        Assert.Equal(EventStates.Enriched, ev.State);
        Assert.Null(ev.StateReason);
        Assert.Equal("/checkout", ev.Page?.Path);
        Assert.Equal("X9pL2mRc7KvT4bQw8NdF", ev.Visitor.Id);
        Assert.True(ev.Visitor.Identifiable);
        Assert.Equal(96, ev.Visitor.Confidence);
        Assert.Equal(new DateTimeOffset(2026, 9, 2, 18, 7, 51, 204, TimeSpan.Zero), ev.Visitor.FirstSeenAt);
        Assert.Equal(12, ev.Risk?.Score);
        Assert.Equal(SuspectLevels.Low, ev.Risk?.Level);
        Assert.Equal(40, ev.Risk?.Threshold);
        EventSignalGroup bot = Assert.IsType<EventSignalGroup>(ev.Signals?.Bot);
        Assert.Equal(CheckResults.Found, bot.Result);
        Assert.Equal(Confidences.Medium, bot.Confidence);
        EventFiredSignal fired = Assert.Single(bot.Fired);
        Assert.Equal(Signals.Automation, fired.Signal);
        Assert.Equal(12, fired.Weight);
        Assert.Equal(Platforms.Web, ev.Device.Platform);
        Assert.Equal(DeviceKinds.Desktop, ev.Device.Kind);
        Assert.Equal(OperatingSystems.MacOs, ev.Device.Os);
        Assert.Equal(Browsers.Chrome, ev.Device.Agent?.Name);
        Assert.Equal(SdkPlatforms.Web, ev.Sdk.Platform);
        Assert.Equal(64502, ev.Network?.Asn?.Number);
        Assert.Equal("DE", ev.Network?.Location?.CountryCode);
        Assert.Equal(AnonymityNetworks.None, ev.Network?.Anonymity);
        Assert.Equal(3, ev.Velocity?.Minutes5.Events);
        Assert.Equal(310, ev.Velocity?.Hours24.IpEvents);
        Assert.Equal(6, ev.Velocity?.Hours24.DistinctNetworks);
        Assert.Equal(4, ev.Velocity?.Hours24.DistinctCountries);
    }

    [Fact]
    public async Task RefusesAnEventWithoutARequiredKey()
    {
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.EventRead(ev => ev.Remove("project_id")));
        using FingerlyClient fingerly = Client(api);

        FingerlyException refused = await Assert.ThrowsAsync<FingerlyException>(() => fingerly.Events.GetAsync("r1"));

        Assert.Equal("Fingerly API returned an unexpected EventRead", refused.Message);
    }

    [Fact]
    public async Task KeepsEachRowsOwnBody()
    {
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.Named("event_list").Json);
        using FingerlyClient fingerly = Client(api);

        EventList list = await fingerly.Events.ListAsync();

        Assert.Equal(2, list.Rows.Count);
        foreach (EventObject row in list.Rows)
        {
            Assert.Equal(row.RequestId, row.Raw.GetProperty("request_id").GetString());
            Assert.False(row.Raw.TryGetProperty("rows", out _));
        }
        Assert.Equal(2, list.Raw.GetProperty("rows").GetArrayLength());
    }

    [Fact]
    public async Task EscapesARequestIdIntoOnePathSegment()
    {
        await using TestApi api = await TestApi.RespondAsync(200, EventJson);
        using FingerlyClient fingerly = Client(api);

        await fingerly.Events.GetAsync("a b/../admin");

        Assert.Equal("/api/v1/events/a b%2F..%2Fadmin", api.Requests[0].Path);
    }

    [Fact]
    public async Task RefusesAnEmptyRequestId()
    {
        await using TestApi api = await TestApi.RespondAsync(200, EventJson);
        using FingerlyClient fingerly = Client(api);

        await Assert.ThrowsAsync<ArgumentException>(() => fingerly.Events.GetAsync(""));
        Assert.Empty(api.Requests);
    }

    [Fact]
    public async Task SendsNoQueryWhenNoFilterIsSet()
    {
        await using TestApi api = await TestApi.RespondAsync(200, """{"rows":[],"page":1,"page_size":50}""");
        using FingerlyClient fingerly = Client(api);

        await fingerly.Events.ListAsync();
        await fingerly.Events.ListAsync(new EventListOptions());

        Assert.Equal("/api/v1/events", api.Requests[0].Path);
        Assert.Equal(string.Empty, api.Requests[0].QueryString);
        Assert.Equal(string.Empty, api.Requests[1].QueryString);
    }

    [Fact]
    public async Task SendsOnlyTheFiltersThatWereSet()
    {
        await using TestApi api = await TestApi.RespondAsync(200, """{"rows":[],"page":2,"page_size":25}""");
        using FingerlyClient fingerly = Client(api);

        await fingerly.Events.ListAsync(new EventListOptions
        {
            From = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2)),
            Page = 2,
            Limit = 25,
            Level = "high",
            Visitor = "v 1",
            Kind = VisitorKinds.AiBot,
            AiProvider = AiProviders.Openai,
            AiAgent = AiAgentIds.ChatgptAgent,
            AiPurpose = AiPurposes.UserFetch,
        });

        string query = api.Requests[0].QueryString;
        Assert.Contains("kind=ai_bot", query, StringComparison.Ordinal);
        Assert.Contains("ai_provider=openai", query, StringComparison.Ordinal);
        Assert.Contains("ai_agent=chatgpt-agent", query, StringComparison.Ordinal);
        Assert.Contains("ai_purpose=user_fetch", query, StringComparison.Ordinal);
        // The window start is sent as UTC, whatever offset it was written in.
        Assert.Contains("from=2026-01-02T01%3A04%3A05.000Z", query, StringComparison.Ordinal);
        Assert.Contains("page=2", query, StringComparison.Ordinal);
        Assert.Contains("limit=25", query, StringComparison.Ordinal);
        Assert.Contains("level=high", query, StringComparison.Ordinal);
        Assert.Contains("visitor=v%201", query, StringComparison.Ordinal);
        Assert.DoesNotContain("to=", query, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    public async Task RefusesANonPositivePageOrLimit(int page, int limit)
    {
        await using TestApi api = await TestApi.RespondAsync(200, """{"rows":[],"page":1,"page_size":50}""");
        using FingerlyClient fingerly = Client(api);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => fingerly.Events.ListAsync(new EventListOptions { Page = page, Limit = limit }));
        Assert.Empty(api.Requests);
    }

    /// <summary>
    /// A missing event (never issued, or past retention) is reported at once,
    /// in one request, rather than waited through.
    /// </summary>
    [Fact]
    public async Task ReportsAMissingEventWithoutRetrying()
    {
        await using TestApi api = await TestApi.RespondAsync(404, NotFound);
        using FingerlyClient fingerly = Client(api);

        FingerlyApiException failure = await Assert.ThrowsAsync<FingerlyApiException>(
            () => fingerly.Events.GetAsync("r1"));

        Assert.Equal(404, failure.Status);
        Assert.True(failure.IsEventNotFound);
        Assert.False(failure.IsPending);
        Assert.Equal("trace", failure.RequestId);
        Assert.Single(api.Requests);
    }

    /// <summary>
    /// An accepted request id whose event is still being recorded is a 404 of
    /// its own: an API error carrying Retry-After, distinct from a missing
    /// event, and never retried by the SDK.
    /// </summary>
    [Fact]
    public async Task ReportsAPendingEventWithRetryAfterWithoutRetrying()
    {
        await using TestApi api = await TestApi.StartAsync(async context =>
        {
            context.Response.StatusCode = 404;
            context.Response.Headers.RetryAfter = "2";
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("""{"error":{"code":"event_pending"},"request_id":"trace"}""");
        });
        using FingerlyClient fingerly = Client(api);

        FingerlyApiException failure = await Assert.ThrowsAsync<FingerlyApiException>(
            () => fingerly.Events.GetAsync("r1"));

        Assert.Equal(404, failure.Status);
        Assert.Equal("event_pending", failure.Code);
        Assert.True(failure.IsPending);
        Assert.False(failure.IsEventNotFound);
        Assert.Equal(2, failure.RetryAfter);
        Assert.Single(api.Requests);
    }

    [Fact]
    public async Task PendingIsNarrow()
    {
        await using TestApi api = await TestApi.RespondAsync(
            429, """{"error":{"code":"event_pending"}}""");
        using FingerlyClient fingerly = Client(api);

        FingerlyApiException failure = await Assert.ThrowsAsync<FingerlyApiException>(
            () => fingerly.Events.GetAsync("r1"));

        Assert.False(failure.IsPending);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(403)]
    [InlineData(429)]
    [InlineData(500)]
    public async Task PropagatesEveryOtherFailure(int status)
    {
        await using TestApi api = await TestApi.RespondAsync(
            status, """{"error":{"code":"other"}}""");
        using FingerlyClient fingerly = Client(api);

        FingerlyApiException failure = await Assert.ThrowsAsync<FingerlyApiException>(
            () => fingerly.Events.GetAsync("r1"));

        Assert.Equal(status, failure.Status);
        Assert.False(failure.IsEventNotFound);
        Assert.False(failure.IsPending);
        Assert.Single(api.Requests);
    }

    [Fact]
    public async Task StopsWhenTheCallerCancels()
    {
        await using TestApi api = await TestApi.StartAsync(async context =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), context.RequestAborted);
        });
        using FingerlyClient fingerly = Client(api);
        using var caller = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => fingerly.Events.GetAsync("r1", caller.Token));
    }

    private static FingerlyClient Client(TestApi api) =>
        new(new FingerlyOptions { SecretKey = SecretKey, Endpoint = api.Origin, AllowInsecureLoopback = true });
}
