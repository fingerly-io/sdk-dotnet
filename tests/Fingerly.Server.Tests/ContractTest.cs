using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Xunit;

namespace Fingerly.Tests;

/// <summary>
/// Every recorded response and delivery, read through the public API.
/// </summary>
/// <remarks>
/// These are the tests that would fail if the server changed a key or a
/// signing rule, rather than if this SDK changed its mind about one.
/// </remarks>
public class ContractTest
{
    private const string SecretKey = "fly_sk_production_contract";

    [Fact]
    public void SnapshotMatchesItsManifest()
    {
        using JsonDocument manifest = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, "manifest.json")));
        JsonElement files = manifest.RootElement.GetProperty("files");

        int checkedFiles = 0;
        foreach (JsonProperty file in files.EnumerateObject())
        {
            byte[] content = File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, file.Name));
            string actual = Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
            Assert.Equal(file.Value.GetString(), actual);
            checkedFiles++;
        }
        Assert.NotEqual(0, checkedFiles);
    }

    [Fact]
    public void SnapshotIsTheGroupedSchema()
    {
        using JsonDocument document = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, "fixtures.json")));
        Assert.Equal(2, document.RootElement.GetProperty("schema").GetInt32());
    }

    /// <summary>
    /// Every response fixture goes through the path an application would use
    /// for it, and every key it holds comes back out of the typed result.
    /// </summary>
    [Fact]
    public async Task ReadsEveryResponseFixture()
    {
        IReadOnlyList<ResponseFixture> fixtures = Fixtures.AllResponses();
        Assert.NotEmpty(fixtures);
        var read = new List<string>();

        foreach (ResponseFixture fixture in fixtures)
        {
            switch (fixture.Schema)
            {
                case "EventReadOut":
                    await ReadsTheEventRead(fixture);
                    break;
                case "EventListOut":
                    await ReadsTheEventList(fixture);
                    break;
                case "EventObject":
                    await ReadsTheEventObject(fixture);
                    break;
                case "WebhookEnvelope":
                    ParsesTheDelivery(fixture);
                    break;
                case "IdentifyBackendOut":
                    // A backend reads the event of its own identify answer
                    // with the same type, so the event in it must read too.
                    JsonElement inner = fixture.Body.GetProperty("event");
                    if (inner.ValueKind != JsonValueKind.Null)
                    {
                        AssertRoundTrip(inner, EventObject.Read(inner));
                    }
                    break;
                case "IdentifyOut":
                case "IdentifyLegacyFlat":
                    // The client contract: answered to browser and app SDKs,
                    // never to a server SDK, which only needs to see it is an
                    // answer it will never be handed.
                    Assert.Equal(JsonValueKind.String, fixture.Body.GetProperty("request_id").ValueKind);
                    Assert.False(fixture.Body.TryGetProperty("event", out _));
                    break;
                case "AgentSightingsOut":
                    await ReadsTheSightingsAnswer(fixture);
                    break;
                case "ErrorResponse":
                    await MapsTheError(fixture);
                    break;
                default:
                    Assert.Fail("no reader for fixture " + fixture.Name + " of schema " + fixture.Schema);
                    break;
            }
            read.Add(fixture.Name);
        }

        Assert.Equal(fixtures.Select(fixture => fixture.Name), read);
    }

    private static async Task ReadsTheEventRead(ResponseFixture fixture)
    {
        await using TestApi api = await TestApi.RespondAsync(fixture.Status, fixture.Json);
        using FingerlyClient fingerly = Client(api);

        EventRead read = await fingerly.Events.GetAsync("id");

        Assert.Equal(fixture.Body.GetProperty("has_document").GetBoolean(), read.HasDocument);
        JsonElement consumed = fixture.Body.GetProperty("consumed_at");
        Assert.Equal(
            consumed.ValueKind == JsonValueKind.Null ? null : DateTimeOffset.Parse(consumed.GetString()!, CultureInfo.InvariantCulture),
            read.ConsumedAt);
        JsonElement document = fixture.Body.GetProperty("document");
        Assert.Equal(document.ValueKind == JsonValueKind.Null, read.Document is null);
        if (read.Document is JsonElement kept)
        {
            Assert.Equal(document.GetRawText(), kept.GetRawText());
        }
        Assert.Equal(fixture.Json, read.Raw.GetRawText());
        AssertRoundTrip(fixture.Body.GetProperty("event"), read.Event);
    }

    private static async Task ReadsTheEventList(ResponseFixture fixture)
    {
        await using TestApi api = await TestApi.RespondAsync(fixture.Status, fixture.Json);
        using FingerlyClient fingerly = Client(api);

        EventList list = await fingerly.Events.ListAsync();

        Assert.Equal(fixture.Body.GetProperty("page").GetInt32(), list.Page);
        Assert.Equal(fixture.Body.GetProperty("page_size").GetInt32(), list.PageSize);
        List<JsonElement> rows = [.. fixture.Body.GetProperty("rows").EnumerateArray()];
        Assert.Equal(rows.Count, list.Rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            AssertRoundTrip(rows[i], list.Rows[i]);
        }
    }

    private static async Task ReadsTheEventObject(ResponseFixture fixture)
    {
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.ReadOf(fixture.Body));
        using FingerlyClient fingerly = Client(api);

        EventRead read = await fingerly.Events.GetAsync("id");

        AssertRoundTrip(fixture.Body, read.Event);
    }

    private static void ParsesTheDelivery(ResponseFixture fixture)
    {
        WebhookEvent delivery = Webhooks.Parse(Encoding.UTF8.GetBytes(fixture.Json));

        Assert.Equal(fixture.Body.GetProperty("id").GetString(), delivery.Id);
        Assert.Equal(fixture.Body.GetProperty("type").GetString(), delivery.Type);
        Assert.Equal(fixture.Body.GetProperty("version").GetInt32(), delivery.Version);
        Assert.Equal(fixture.Body.GetProperty("organization_id").GetString(), delivery.OrganizationId);
        Assert.Equal(fixture.Body.GetProperty("environment").GetString(), delivery.Environment);
        Assert.Equal(
            DateTimeOffset.Parse(fixture.Body.GetProperty("created_at").GetString()!, CultureInfo.InvariantCulture),
            delivery.CreatedAt);
        JsonElement data = fixture.Body.GetProperty("data");
        Assert.Equal(data.GetRawText(), delivery.Data.GetRawText());

        switch (delivery.Type)
        {
            case WebhookEventTypes.IdentificationCompleted:
            case WebhookEventTypes.VisitorSuspect:
                Assert.Null(delivery.Refusal);
                AssertRoundTrip(data, Assert.IsType<EventObject>(delivery.Event));
                break;
            case WebhookEventTypes.IdentificationRefused:
                Assert.Null(delivery.Event);
                Refusal refusal = Assert.IsType<Refusal>(delivery.Refusal);
                AssertSameJson(data, JsonSerializer.SerializeToElement(refusal, FingerlyJsonContext.Default.Refusal));
                break;
            default:
                Assert.Fail("no webhook fixture of type " + delivery.Type + " is expected");
                break;
        }
    }

    private static async Task ReadsTheSightingsAnswer(ResponseFixture fixture)
    {
        await using TestApi api = await TestApi.RespondAsync(fixture.Status, fixture.Json);
        using FingerlyClient fingerly = Client(api);

        AgentSightingsResult result = await fingerly.Agents.ReportSightingsAsync(
            [new AgentSighting { UserAgent = "GPTBot/1.4", ClientIp = "203.0.113.7", Host = "shop.example" }]);

        Assert.Equal(fixture.Body.GetProperty("rules_version").GetString(), result.RulesVersion);
        Assert.Equal(fixture.Body.GetProperty("items").GetArrayLength(), result.Items.Count);
    }

    private static async Task MapsTheError(ResponseFixture fixture)
    {
        await using TestApi api = await TestApi.RespondAsync(fixture.Status, fixture.Json);
        using FingerlyClient fingerly = Client(api);

        FingerlyApiException failure = await Assert.ThrowsAsync<FingerlyApiException>(
            () => fingerly.Events.GetAsync("id"));

        Assert.Equal(fixture.Status, failure.Status);
        Assert.Equal(fixture.Body.GetProperty("error").GetProperty("code").GetString(), failure.Code);
        Assert.Equal(fixture.Body.GetProperty("request_id").GetString(), failure.RequestId);
    }

    /// <summary>
    /// A key, a group and a value from a later server: the key stays in Raw,
    /// the group in Other, and the value reads as its own string.
    /// </summary>
    [Fact]
    public async Task ReadsTheForwardCompatibleFixture()
    {
        ResponseFixture fixture = Fixtures.Named("forward_compat");
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.ReadOf(fixture.Body));
        using FingerlyClient fingerly = Client(api);

        EventObject ev = (await fingerly.Events.GetAsync("id")).Event;

        Assert.Equal("later", ev.Raw.GetProperty("future_key").GetProperty("added").GetString());
        Assert.Equal("future_kind", ev.Visitor.Kind);
        Assert.NotEqual(VisitorKinds.Human, ev.Visitor.Kind);

        EventSignals signals = Assert.IsType<EventSignals>(ev.Signals);
        KeyValuePair<string, EventSignalGroup> future = Assert.Single(signals.Other);
        Assert.Equal("future_group", future.Key);
        Assert.Equal(CheckResults.Found, future.Value.Result);
        Assert.Equal("future_signal", Assert.Single(future.Value.Fired).Signal);
        Assert.Same(future.Value, signals.Get("future_group"));
        Assert.Null(signals.Get("no_such_group"));
        // Every known group still reads beside the unknown one.
        Assert.All(EventSignals.GroupNames, name => Assert.NotNull(signals.Get(name)));
        Assert.Equal(Anonymities.None, ev.Network?.Anonymity);
    }

    [Fact]
    public async Task ReadsEveryGroupOfAnEventRecordedBeforeGroupsWereKept()
    {
        ResponseFixture fixture = Fixtures.Named("event_before_checks");
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.ReadOf(fixture.Body));
        using FingerlyClient fingerly = Client(api);

        EventObject ev = (await fingerly.Events.GetAsync("id")).Event;

        EventSignals signals = Assert.IsType<EventSignals>(ev.Signals);
        Assert.All(EventSignals.GroupNames, name => Assert.Null(signals.Get(name)));
        Assert.Empty(signals.Other);
        Assert.NotNull(ev.Risk);
        Assert.Null(ev.Velocity);
    }

    [Fact]
    public async Task ReadsAnUnscoredEventWithoutAScore()
    {
        ResponseFixture fixture = Fixtures.Named("event_unscored");
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.ReadOf(fixture.Body));
        using FingerlyClient fingerly = Client(api);

        EventObject ev = (await fingerly.Events.GetAsync("id")).Event;

        Assert.Null(ev.Risk);
        Assert.Null(ev.Signals);
    }

    [Fact]
    public async Task ReadsTheUnidentifiableAgentFixture()
    {
        ResponseFixture fixture = Fixtures.Named("event_unidentifiable");
        await using TestApi api = await TestApi.RespondAsync(200, Fixtures.ReadOf(fixture.Body));
        using FingerlyClient fingerly = Client(api);

        EventVisitor visitor = (await fingerly.Events.GetAsync("id")).Event.Visitor;

        Assert.False(visitor.Identifiable);
        Assert.Null(visitor.Id);
        Assert.Equal(0, visitor.Confidence);
        Assert.Equal(VisitorKinds.AiBot, visitor.Kind);
        EventAi ai = Assert.IsType<EventAi>(visitor.Ai);
        Assert.Equal(AiAgentIds.ChatgptUser, ai.Id);
        Assert.Equal(AiProviders.Openai, ai.Provider);
        Assert.Equal(AiPurposes.UserFetch, ai.Purpose);
        Assert.Equal(AiRuntimes.ProviderCloud, ai.Runtime);
        Assert.True(ai.Declared);
        Assert.Equal(AiVerificationMethods.IpList, ai.Verification.Method);
        Assert.Equal(AiVerificationResults.Pass, ai.Verification.Result);
    }

    [Fact]
    public async Task ReadsAnUndeclaredAgentWithoutIdOrProvider()
    {
        string body = Fixtures.ReadOf(Fixtures.Named("event_unidentifiable").Body, ev =>
        {
            JsonObject ai = ev["visitor"]!["ai"]!.AsObject();
            ai["id"] = null;
            ai["provider"] = null;
            ai["declared"] = false;
            ai["name"] = "AI agent";
            ai["verification"] = new JsonObject { ["method"] = "none", ["result"] = "not_attempted" };
        });
        await using TestApi api = await TestApi.RespondAsync(200, body);
        using FingerlyClient fingerly = Client(api);

        EventAi ai = Assert.IsType<EventAi>((await fingerly.Events.GetAsync("id")).Event.Visitor.Ai);

        Assert.False(ai.Declared);
        Assert.Null(ai.Id);
        Assert.Null(ai.Provider);
        Assert.Equal("AI agent", ai.Name);
        Assert.Equal(AiVerificationResults.NotAttempted, ai.Verification.Result);
    }

    /// <summary>
    /// Every key of the event object is required. Removing any one refuses the
    /// body; so does a null where the contract has none, while a null where it
    /// has one reads as null.
    /// </summary>
    [Theory]
    [InlineData("event_unidentifiable")]
    [InlineData("event_web")]
    public void EveryKeyIsRequiredAndOnlyNullableKeysTakeNull(string name)
    {
        JsonElement source = Fixtures.Named(name).Body;
        using JsonDocument openApi = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, "openapi.json")));
        JsonElement schemas = openApi.RootElement.GetProperty("components").GetProperty("schemas");

        var paths = new List<(string[] Path, bool Nullable)>();
        Collect(schemas, "EventObject", JsonNode.Parse(source.GetRawText())!.AsObject(), [], paths);
        Assert.True(paths.Count > 100, "only " + paths.Count + " keys were found");

        foreach ((string[] path, bool nullable) in paths)
        {
            string label = string.Join(".", path);
            string removed = Fixtures.ReadOf(source, ev => Parent(ev, path).Remove(path[^1]));
            Assert.True(Refused(removed), label + " was not required");

            string nulled = Fixtures.ReadOf(source, ev => Parent(ev, path)[path[^1]] = null);
            Assert.True(nullable != Refused(nulled), label + (nullable ? " refused null" : " took null"));
        }

        static bool Refused(string body)
        {
            try
            {
                Json.Read(Encoding.UTF8.GetBytes(body), FingerlyJsonContext.Default.EventRead);
                return false;
            }
            catch (FingerlyException)
            {
                return true;
            }
        }
    }

    private static JsonObject Parent(JsonObject root, string[] path)
    {
        JsonNode node = root;
        for (int i = 0; i < path.Length - 1; i++)
        {
            node = int.TryParse(path[i], NumberStyles.None, CultureInfo.InvariantCulture, out int index)
                ? node[index]!
                : node[path[i]]!;
        }
        return node.AsObject();
    }

    /// <summary>
    /// Every key of an object in the fixture, with whether the contract lets
    /// it be null.
    /// </summary>
    private static void Collect(
        JsonElement schemas, string schema, JsonObject value, string[] prefix, List<(string[] Path, bool Nullable)> paths)
    {
        JsonElement properties = schemas.GetProperty(schema).GetProperty("properties");
        foreach (KeyValuePair<string, JsonNode?> member in value)
        {
            if (!properties.TryGetProperty(member.Key, out JsonElement property))
            {
                Assert.Equal("EventSignals", schema);
                continue;
            }
            string[] path = [.. prefix, member.Key];
            bool nullable = IsNullable(property);
            paths.Add((path, nullable));

            string? reference = Reference(property);
            if (reference is not null && member.Value is JsonObject inner)
            {
                Collect(schemas, reference, inner, path, paths);
            }
            if (member.Value is JsonArray items && property.TryGetProperty("items", out JsonElement itemSchema)
                && Reference(itemSchema) is string itemReference)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] is JsonObject item)
                    {
                        Collect(schemas, itemReference, item, [.. path, i.ToString(CultureInfo.InvariantCulture)], paths);
                    }
                }
            }
        }
    }

    private static bool IsNullable(JsonElement property)
    {
        if (property.TryGetProperty("type", out JsonElement type) && type.ValueKind == JsonValueKind.Array)
        {
            return type.EnumerateArray().Any(t => t.GetString() == "null");
        }
        return Options(property).Any(option =>
            option.TryGetProperty("type", out JsonElement t) && t.GetString() == "null");
    }

    /// <summary>The choices of an <c>anyOf</c> or a <c>oneOf</c>, or none.</summary>
    private static IEnumerable<JsonElement> Options(JsonElement property)
    {
        foreach (string keyword in new[] { "anyOf", "oneOf" })
        {
            if (property.TryGetProperty(keyword, out JsonElement options))
            {
                return options.EnumerateArray().ToArray();
            }
        }
        return [];
    }

    private static string? Reference(JsonElement property)
    {
        if (property.TryGetProperty("$ref", out JsonElement direct))
        {
            return direct.GetString()!.Split('/')[^1];
        }
        foreach (JsonElement option in Options(property))
        {
            if (option.TryGetProperty("$ref", out JsonElement inner))
            {
                return inner.GetString()!.Split('/')[^1];
            }
        }
        return null;
    }

    [Fact]
    public void GroupPropertiesAreTheContractGroups()
    {
        IReadOnlyList<string> groups = Fixtures.Groups();
        Assert.Equal(36, groups.Count);
        Assert.Equal(groups, EventSignals.GroupNames);

        PropertyInfo[] properties = typeof(EventSignals).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.PropertyType == typeof(EventSignalGroup))
            .ToArray();
        Assert.Equal(36, properties.Length);
        foreach (PropertyInfo property in properties)
        {
            // Each property is named for its group, as the Signals constant is.
            string key = property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name;
            FieldInfo constant = typeof(Signals).GetField(property.Name)!;
            Assert.Equal(key, (string)constant.GetRawConstantValue()!);
            Assert.Contains(key, groups);
        }
    }

    [Fact]
    public async Task KeepsUnknownReasonsAndDropsAMalformedUnknownGroup()
    {
        string body = Fixtures.EventRead(ev =>
        {
            JsonObject signals = ev["signals"]!.AsObject();
            signals["another_new_group"] = "not an object";
            signals["a_group_from_the_future"] = new JsonObject
            {
                ["result"] = "not_checked",
                ["confidence"] = null,
                ["partial"] = false,
                ["reason"] = "a_reason_from_the_future",
                ["fired"] = new JsonArray(),
            };
            signals["broken_group"] = new JsonObject { ["result"] = "found" };
        });
        await using TestApi api = await TestApi.RespondAsync(200, body);
        using FingerlyClient fingerly = Client(api);

        EventSignals signals = (await fingerly.Events.GetAsync("id")).Event.Signals!;

        KeyValuePair<string, EventSignalGroup> future = Assert.Single(signals.Other);
        Assert.Equal("a_group_from_the_future", future.Key);
        Assert.Equal(CheckResults.NotChecked, future.Value.Result);
        Assert.Equal("a_reason_from_the_future", future.Value.Reason);
        Assert.Same(signals.Other, signals.Other);
        Assert.Equal(CheckResults.Found, signals.Bot?.Result);
    }

    [Fact]
    public async Task RefusesAListWithANullRowOrANullFiredSignal()
    {
        string row = Fixtures.Named("event_web").Json;
        await using (TestApi api = await TestApi.RespondAsync(200, "{\"rows\":[null," + row + "],\"page\":1,\"page_size\":2}"))
        {
            using FingerlyClient fingerly = Client(api);
            await Assert.ThrowsAsync<FingerlyException>(() => fingerly.Events.ListAsync());
        }

        string fired = Fixtures.EventRead(ev => ev["signals"]!["bot"]!["fired"]!.AsArray().Add(null));
        await using (TestApi api = await TestApi.RespondAsync(200, fired))
        {
            using FingerlyClient fingerly = Client(api);
            await Assert.ThrowsAsync<FingerlyException>(() => fingerly.Events.GetAsync("id"));
        }
    }

    [Fact]
    public void VerifiesEveryWebhookFixture()
    {
        IReadOnlyList<WebhookFixture> fixtures = Fixtures.Webhooks();
        Assert.NotEmpty(fixtures);

        foreach (WebhookFixture fixture in fixtures)
        {
            // Each is verified at the instant it was signed.
            DateTimeOffset signedAt = DateTimeOffset.FromUnixTimeSeconds(
                long.Parse(fixture.Timestamp, CultureInfo.InvariantCulture));

            bool verified = Webhooks.Verify(
                fixture.Secret,
                Encoding.UTF8.GetBytes(fixture.Payload),
                fixture.Timestamp,
                fixture.Signature,
                now: signedAt);

            Assert.Equal(fixture.Valid, verified);
        }

        // The same fixture, past the replay window, must be refused.
        WebhookFixture stale = fixtures[0];
        DateTimeOffset tooLate = DateTimeOffset
            .FromUnixTimeSeconds(long.Parse(stale.Timestamp, CultureInfo.InvariantCulture))
            .AddSeconds(301);
        Assert.False(Webhooks.Verify(
            stale.Secret,
            Encoding.UTF8.GetBytes(stale.Payload),
            stale.Timestamp,
            stale.Signature,
            now: tooLate));
    }

    [Fact]
    public void RefusesToParseTheSignatureFixturesWhoseDataIsNotAWholeEvent()
    {
        // They exist to pin the signature, so they carry only a sketch of an
        // envelope; parsing is for the real deliveries above.
        foreach (WebhookFixture fixture in Fixtures.Webhooks())
        {
            Assert.Throws<FingerlyException>(() => Webhooks.Parse(Encoding.UTF8.GetBytes(fixture.Payload)));
        }
    }

    [Fact]
    public void OpenApiRetiresSupplementAndDeferredToken()
    {
        using JsonDocument openApi = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, "openapi.json")));
        JsonElement paths = openApi.RootElement.GetProperty("paths");

        Assert.True(paths.TryGetProperty("/api/v1/ingest", out _));
        foreach (JsonProperty route in paths.EnumerateObject())
        {
            Assert.DoesNotContain("supplement", route.Name, StringComparison.OrdinalIgnoreCase);
        }

        JsonElement schemas = openApi.RootElement.GetProperty("components").GetProperty("schemas");
        Assert.False(schemas.TryGetProperty("SupplementOut", out _));
        JsonElement identifyProps = schemas.GetProperty("IdentifyOut").GetProperty("properties");
        Assert.False(identifyProps.TryGetProperty("deferred_token", out _));
    }

    /// <summary>
    /// The typed result, written back out, is the JSON it was read from: no
    /// key was dropped, renamed or misread. Times compare as instants, since
    /// the writer spells UTC as an offset.
    /// </summary>
    private static void AssertRoundTrip(JsonElement expected, EventObject actual)
    {
        AssertSameJson(expected, actual.Raw);
        JsonElement written = JsonSerializer.SerializeToElement(actual, FingerlyJsonContext.Default.EventObject);
        AssertSameJson(Known(expected), written);
    }

    /// <summary>The event without the top-level keys this SDK has no property for.</summary>
    private static JsonElement Known(JsonElement ev)
    {
        JsonObject copy = JsonNode.Parse(ev.GetRawText())!.AsObject();
        foreach (string key in copy.Select(member => member.Key).ToList())
        {
            if (typeof(EventObject).GetProperties()
                .All(p => p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name != key))
            {
                copy.Remove(key);
            }
        }
        return JsonSerializer.SerializeToElement(copy);
    }

    private static void AssertSameJson(JsonElement expected, JsonElement actual, string path = "$")
    {
        if (expected.ValueKind == JsonValueKind.String && actual.ValueKind == JsonValueKind.String
            && expected.GetString() != actual.GetString())
        {
            Assert.True(
                DateTimeOffset.TryParse(expected.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset left)
                && DateTimeOffset.TryParse(actual.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset right)
                && left == right,
                path + ": " + expected.GetString() + " != " + actual.GetString());
            return;
        }
        Assert.True(expected.ValueKind == actual.ValueKind, path + ": " + expected.ValueKind + " != " + actual.ValueKind);
        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                Assert.Equal(
                    expected.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal),
                    actual.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal));
                foreach (JsonProperty property in expected.EnumerateObject())
                {
                    AssertSameJson(property.Value, actual.GetProperty(property.Name), path + "." + property.Name);
                }
                break;
            case JsonValueKind.Array:
                Assert.Equal(expected.GetArrayLength(), actual.GetArrayLength());
                for (int i = 0; i < expected.GetArrayLength(); i++)
                {
                    AssertSameJson(expected[i], actual[i], path + "[" + i.ToString(CultureInfo.InvariantCulture) + "]");
                }
                break;
            default:
                Assert.True(expected.GetRawText() == actual.GetRawText(), path + ": " + expected.GetRawText() + " != " + actual.GetRawText());
                break;
        }
    }

    private static FingerlyClient Client(TestApi api) =>
        new(new FingerlyOptions { SecretKey = SecretKey, Endpoint = api.Origin, AllowInsecureLoopback = true });
}
