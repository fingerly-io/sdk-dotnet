using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Xunit;

namespace Fingerly.Tests;

/// <summary>
/// The per-group checks, the visitor times, the velocity counts and the
/// per-signal triggers, read from the contract snapshot.
/// </summary>
public class ChecksTest
{
    private const string SecretKey = "fly_sk_production_contract";

    [Fact]
    public async Task ReadsTheChecksFixture()
    {
        await using TestApi api = await TestApi.RespondAsync(200, Fixture("event_checks").Json);
        using FingerlyClient fingerly = Client(api);

        Event stored = await fingerly.Events.GetAsync("id");

        Checks checks = Assert.IsType<Checks>(stored.Checks);
        Check tor = Assert.IsType<Check>(checks.Tor);
        Assert.Equal(CheckResults.NotFound, tor.Result);
        Assert.False(tor.Partial);
        Assert.Null(tor.Reason);
        Assert.Null(tor.Confidence);

        Check residential = Assert.IsType<Check>(checks.ResidentialProxy);
        Assert.Equal(CheckResults.NotFound, residential.Result);
        Assert.True(residential.Partial);

        Check vpn = Assert.IsType<Check>(checks.Vpn);
        Assert.Equal(CheckResults.Found, vpn.Result);
        Assert.Equal(Confidences.High, vpn.Confidence);
        Assert.Null(vpn.Reason);
        Assert.False(vpn.Partial);

        AssertNotChecked(checks.DeviceFarm, CheckReasons.NoHistory);
        AssertNotChecked(checks.BrowserTampering, CheckReasons.NotInReport);
        AssertNotChecked(checks.DeveloperTools, CheckReasons.NotSupported);
        AssertNotChecked(checks.HighActivity, CheckReasons.Learning);

        // A group the server did not report is null, and nothing is unknown.
        Assert.Null(checks.Bot);
        Assert.Null(checks.NetworkAnomaly);
        Assert.Empty(checks.Other);

        VisitorTimes visitor = Assert.IsType<VisitorTimes>(stored.Visitor);
        Assert.Equal(new DateTimeOffset(2026, 9, 15, 8, 30, 0, 123, TimeSpan.Zero), visitor.FirstSeenAt);
        Assert.Equal(new DateTimeOffset(2026, 9, 17, 11, 0, 0, TimeSpan.Zero), visitor.LastSeenAt);

        Velocity velocity = Assert.IsType<Velocity>(stored.Velocity);
        VelocityWindow events = Assert.IsType<VelocityWindow>(velocity.Events);
        Assert.Equal(1, events.Minutes5);
        Assert.Equal(3, events.Hours1);
        Assert.Equal(12, events.Hours24);
        VelocityWindow ipEvents = Assert.IsType<VelocityWindow>(velocity.IpEvents);
        Assert.Equal(2, ipEvents.Minutes5);
        Assert.Equal(7, ipEvents.Hours1);
        Assert.Equal(40, ipEvents.Hours24);
        VelocityWindow networks = Assert.IsType<VelocityWindow>(velocity.DistinctNetworks);
        Assert.Equal(1, networks.Minutes5);
        Assert.Equal(2, networks.Hours1);
        Assert.Equal(3, networks.Hours24);
        VelocityWindow countries = Assert.IsType<VelocityWindow>(velocity.DistinctCountries);
        Assert.Equal(1, countries.Minutes5);
        Assert.Equal(1, countries.Hours1);
        Assert.Equal(2, countries.Hours24);

        // One trigger per signal, each naming the group it was scored under.
        Assert.Equal(2, stored.Triggers.Count);
        Assert.Equal(Signals.VpnPublic, stored.Triggers[0].Signal);
        Assert.Equal(Signals.Vpn, stored.Triggers[0].Group);
        Assert.Equal(20, stored.Triggers[0].Weight);
        Assert.Equal(Confidences.High, stored.Triggers[0].Confidence);
        Assert.Equal(Signals.VpnMobile, stored.Triggers[1].Signal);
        Assert.Equal(Signals.Vpn, stored.Triggers[1].Group);
        Assert.Equal(10, stored.Triggers[1].Weight);
        Assert.Equal(Confidences.Medium, stored.Triggers[1].Confidence);
        Assert.All(stored.Triggers, trigger => Assert.Equal(Signals.Vpn, trigger.Group));
    }

    [Fact]
    public async Task ReadsAnEventWithoutTheNewFields()
    {
        ResponseFixture fixture = Fixture("event");
        Assert.False(fixture.Body.TryGetProperty("checks", out _));
        await using TestApi api = await TestApi.RespondAsync(200, fixture.Json);
        using FingerlyClient fingerly = Client(api);

        Event stored = await fingerly.Events.GetAsync("id");

        Assert.Null(stored.Checks);
        Assert.Null(stored.Visitor);
        Assert.Null(stored.Velocity);
        Assert.All(stored.Triggers, trigger => Assert.Null(trigger.Group));
    }

    [Fact]
    public async Task ReadsVelocityWithoutTheDistinctWindows()
    {
        JsonObject body = JsonNode.Parse(Fixture("event_checks").Json)!.AsObject();
        JsonObject velocityBody = body["velocity"]!.AsObject();
        Assert.True(velocityBody.Remove("distinct_networks"));
        Assert.True(velocityBody.Remove("distinct_countries"));
        await using TestApi api = await TestApi.RespondAsync(200, body.ToJsonString());
        using FingerlyClient fingerly = Client(api);

        Event stored = await fingerly.Events.GetAsync("id");

        Velocity velocity = Assert.IsType<Velocity>(stored.Velocity);
        Assert.Null(velocity.DistinctNetworks);
        Assert.Null(velocity.DistinctCountries);
        // The windows the server did send still read.
        Assert.Equal(12, velocity.Events?.Hours24);
        Assert.Equal(40, velocity.IpEvents?.Hours24);
    }

    [Fact]
    public void GroupPropertiesAreTheContractGroups()
    {
        using JsonDocument document = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, "fixtures.json")));
        string[] groups = document.RootElement.GetProperty("groups").EnumerateArray()
            .Select(group => group.GetString()!)
            .ToArray();
        Assert.Equal(36, groups.Length);

        PropertyInfo[] properties = typeof(Checks).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(Check))
            .ToArray();
        string[] keys = properties
            .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name)
            .ToArray();

        Assert.Equal(groups.OrderBy(g => g, StringComparer.Ordinal), keys.OrderBy(k => k, StringComparer.Ordinal));
        foreach (PropertyInfo property in properties)
        {
            // Each property is named for its group, as the Signals constant is.
            string key = property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name;
            FieldInfo constant = typeof(Signals).GetField(property.Name)!;
            Assert.Equal(key, (string)constant.GetRawConstantValue()!);
        }
    }

    [Fact]
    public async Task KeepsUnknownGroupsAndReasons()
    {
        // Compact, so the replacements below see one spelling of each key.
        string body = JsonSerializer.Serialize(Fixture("event_checks").Body)
            .Replace("\"tor\":", "\"a_group_from_the_future\":", StringComparison.Ordinal)
            .Replace("\"learning\"", "\"a_reason_from_the_future\"", StringComparison.Ordinal)
            .Replace("\"vpn\":{", "\"another_new_group\":\"not an object\",\"vpn\":{", StringComparison.Ordinal);
        Assert.Contains("a_group_from_the_future", body, StringComparison.Ordinal);
        Assert.Contains("another_new_group", body, StringComparison.Ordinal);
        await using TestApi api = await TestApi.RespondAsync(200, body);
        using FingerlyClient fingerly = Client(api);

        Event stored = await fingerly.Events.GetAsync("id");

        Checks checks = Assert.IsType<Checks>(stored.Checks);
        Assert.Null(checks.Tor);
        Check future = Assert.Single(checks.Other).Value;
        Assert.Equal("a_group_from_the_future", Assert.Single(checks.Other).Key);
        Assert.Equal(CheckResults.NotFound, future.Result);
        Assert.Equal("a_reason_from_the_future", checks.HighActivity?.Reason);
        Assert.Equal(CheckResults.NotChecked, checks.HighActivity?.Result);
        // The known groups still read beside the unknown ones.
        Assert.Equal(CheckResults.Found, checks.Vpn?.Result);
        Assert.Same(checks.Other, checks.Other);
    }

    private static void AssertNotChecked(Check? check, string reason)
    {
        Check value = Assert.IsType<Check>(check);
        Assert.Equal(CheckResults.NotChecked, value.Result);
        Assert.Equal(reason, value.Reason);
        Assert.Null(value.Confidence);
        Assert.False(value.Partial);
    }

    private static ResponseFixture Fixture(string name) =>
        Fixtures.Responses("SDKEventOut").Single(fixture => fixture.Name == name);

    private static FingerlyClient Client(TestApi api) =>
        new(new FingerlyOptions { SecretKey = SecretKey, Endpoint = api.Origin, AllowInsecureLoopback = true });
}
