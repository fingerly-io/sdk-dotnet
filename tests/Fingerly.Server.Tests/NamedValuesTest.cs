using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;

namespace Fingerly.Tests;

// Pins every named constant to the exact string the server sends. The expected
// lists are copied from the server's own definitions (the risk signal catalogue
// and its groups, the suspect level bands, the attestation report, the webhook
// event types). A constant added without a server value, or a server value
// missing here, fails.
public class NamedValuesTest
{
    private static readonly string[] ServerDetectors =
    {
        "high_activity", "tampering", "device_farm", "developer_tools", "geo_mismatch",
        "device_inconsistent", "tor", "proxy", "residential_proxy",
        "residential_proxy_low_confidence", "residential_proxy_medium_confidence",
        "residential_proxy_high_confidence", "vpn_public", "vpn_relay",
        "vpn_mobile", "vpn_os_mismatch", "vpn_low_confidence", "vpn_medium_confidence",
        "vpn_high_confidence", "ip_blocklist_email_spam", "ip_blocklist_attack_source",
        "ip_abuser", "datacenter_ip", "bogon_ip", "anycast_ip", "incognito", "private_recurrence", "bad_bot",
        "ai_spoofed", "automation", "fetch_metadata_missing", "web_ticket_missing", "web_ticket_invalid",
        "antidetect_browser", "virtual_machine", "fingerprint_suppressed", "identity_obfuscated", "privacy_settings",
        "embedded_web_view", "remote_control", "emulator", "root_apps", "bootloader_unlocked", "app_cloner",
        "jailbreak", "simulator", "instrumentation", "mitm_attack", "active_call", "attestation_missing",
        "attestation_downgrade", "repeated_reinstall", "device_activity_high",
        "device_activity_very_high", "play_device_integrity_failed", "play_app_unrecognized",
        "attestation_failed", "report_incomplete", "probe_errors", "custom_root_ca",
        "secondary_user_profile", "private_profile",
    };

    private static readonly string[] ServerGroups =
    {
        "tor", "datacenter_proxy", "residential_proxy", "vpn", "ip_blocklist", "ip_reputation",
        "network_anomaly", "location_spoofing", "ios_simulator", "android_emulator",
        "virtual_machine", "jailbroken_device", "rooted_device", "bootloader_unlocked", "cloned_app", "device_farm",
        "mitm_attack", "instrumentation_detected", "browser_tampering", "fingerprint_suppressed",
        "identity_obfuscated", "developer_tools", "remote_control", "bot", "high_activity", "incognito_mode",
        "privacy_settings", "embedded_web_view", "active_call", "attestation_missing",
        "attestation_failed", "device_inconsistent", "report_incomplete", "custom_root_ca",
        "secondary_user_profile", "private_profile",
    };

    private static Dictionary<string, string> Constants(Type type)
    {
        var constants = new Dictionary<string, string>();
        foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
        {
            Assert.True(
                field.IsPublic && field.IsLiteral && field.FieldType == typeof(string),
                type.Name + "." + field.Name + " is not a public string constant");
            constants[field.Name] = (string)field.GetRawConstantValue()!;
        }
        return constants;
    }

    // "residential_proxy_low_confidence" -> "ResidentialProxyLowConfidence",
    // "identification.completed" -> "IdentificationCompleted", "" -> "Ok".
    private static string PascalCase(string value) =>
        value.Length == 0
            ? "Ok"
            : string.Concat(value.Split('_', '.', '-', ' ').Select(part =>
                char.ToUpper(part[0], CultureInfo.InvariantCulture) + part.Substring(1)));

    private static void AssertConstants(Type type, params string[] expected)
    {
        Dictionary<string, string> constants = Constants(type);
        Assert.Equal(expected.OrderBy(v => v, StringComparer.Ordinal), constants.Values.OrderBy(v => v, StringComparer.Ordinal));
        foreach (KeyValuePair<string, string> constant in constants)
        {
            // A value with its own capitals, such as "macOS", is a name of one word here: MacOs.
            Assert.Equal(PascalCase(constant.Value), constant.Key, ignoreCase: constant.Value.Any(char.IsUpper));
        }
    }

    [Fact]
    public void SignalsCoverEveryServerDetectorAndGroup()
    {
        string[] expected = ServerDetectors.Union(ServerGroups).ToArray();
        Assert.Equal(77, expected.Length);
        AssertConstants(typeof(Signals), expected);
    }

    [Fact]
    public void ClosedSetsMatchTheServer()
    {
        AssertConstants(typeof(SuspectLevels), "low", "medium", "high");
        AssertConstants(typeof(Confidences), "low", "medium", "high");
        AssertConstants(typeof(CheckResults), "found", "not_found", "not_checked");
        AssertConstants(typeof(CheckReasons), "no_history", "learning", "not_in_report", "not_supported");
        AssertConstants(typeof(AttestationStates), "attested", "not_attested", "failed");
        AssertConstants(typeof(AttestationStatuses),
            "verified", "indeterminate", "invalid", "absent", "unconfigured");
        AssertConstants(typeof(AttestSkippedReasons), "not_offered", "unsupported",
            "challenge_unavailable", "key_error", "timeout", "backoff", "install_unavailable");
        AssertConstants(typeof(WebhookEventTypes), "identification.completed",
            "identification.refused", "visitor.suspect", "billing.status_changed",
            "usage.daily_settled", "webhook.test");
        AssertConstants(typeof(WebhookEnvironments), "live", "test");
        AssertConstants(typeof(EventStates), "pending", "enriched", "unavailable");
        AssertConstants(typeof(Environments), "production", "staging", "development");
        AssertConstants(typeof(Platforms), "web", "android", "ios");
        AssertConstants(typeof(AnonymityNetworks), "tor", "relay", "vpn", "proxy", "hosting", "none");
        AssertConstants(typeof(StateReasons), "no-ip-database", "client-address-unusable", "ip-database-not-loaded",
            "ip-database-record-unreadable", "no-enricher-configured", "unknown");
        AssertConstants(typeof(DeviceKinds), "desktop", "mobile", "tablet", "server");
        AssertConstants(
            typeof(Browsers),
            "Brave", "Chrome", "DuckDuckGo", "Edge", "Firefox", "Opera", "Safari", "Samsung Internet",
            "Tor Browser", "Vivaldi", "Yandex Browser");
        AssertConstants(typeof(OperatingSystems), "Android", "ChromeOS", "iOS", "Linux", "macOS", "Windows");
        AssertConstants(
            typeof(SdkPlatforms),
            "web", "ios", "android", "react-native-ios", "react-native-android", "flutter-ios",
            "flutter-android", "lynx-ios", "lynx-android");
        AssertConstants(typeof(RiskSources), "key", "organization", "default");
        AssertConstants(
            typeof(RefusalReasons),
            "expired_key", "revoked_key", "origin_not_allowed", "secret_key_in_app", "app_not_configured",
            "app_not_allowed", "organization_suspended", "billing_blocked", "no_credit", "rate_limited");
        AssertConstants(
            typeof(RateLimitScopes),
            "key", "organization", "organization_nonproduction", "organization_reserve", "project_share",
            "address", "daily");
        AssertConstants(typeof(BillingStatuses), "free", "active", "past_due", "blocked");
        AssertConstants(typeof(VisitorKinds), "human", "ai_bot", "automation", "search_crawler", "unknown");
        AssertConstants(typeof(AiPurposes), "training", "search", "user_fetch", "agent");
        AssertConstants(typeof(AiRuntimes), "provider_cloud", "hosted_browser", "user_device");
        AssertConstants(typeof(AiVerificationMethods), "signature", "ip_list", "reverse_dns", "none");
        AssertConstants(typeof(AiVerificationResults), "pass", "fail", "not_attempted");
        AssertConstants(typeof(AiAgentIds), AgentIds);
        AssertConstants(typeof(AiProviders), ProviderIds);
    }

    // The agent and provider identifiers, in the order of the server's catalogue.
    private static readonly string[] AgentIds =
    {
        "gptbot", "oai-searchbot", "chatgpt-user", "chatgpt-agent", "claude-agent", "claude-user",
        "claude-searchbot", "claudebot", "claude-web", "anthropic-ai", "google-agent", "google-notebooklm",
        "gemini-deep-research", "google-cloudvertexbot", "perplexity-user", "perplexitybot",
        "meta-externalfetcher", "meta-externalagent", "meta-webindexer", "amzn-user", "amzn-searchbot",
        "amazonbot", "mistralai-user", "duckassistbot", "bytespider", "ccbot", "youbot", "diffbot",
        "cohere-ai", "timpibot", "omgili", "imagesiftbot", "ai2bot", "browserbase",
        "anchor-browser",
    };

    private static readonly string[] ProviderIds =
    {
        "openai", "anthropic", "google", "perplexity", "meta", "amazon", "mistral-ai", "duckduckgo",
        "bytedance", "common-crawl", "you-com", "diffbot", "cohere", "timpi", "webz-io", "imagesift",
        "allen-institute-for-ai", "browserbase", "anchor-browser",
    };

    // The enum's values, without the null a nullable key also lists.
    private static string[] ContractEnum(string schema, string property)
    {
        using JsonDocument openApi = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, "openapi.json")));
        return openApi.RootElement
            .GetProperty("components").GetProperty("schemas").GetProperty(schema)
            .GetProperty("properties").GetProperty(property).GetProperty("enum")
            .EnumerateArray()
            .Where(value => value.ValueKind == JsonValueKind.String)
            .Select(value => value.GetString()!).ToArray();
    }

    // The server publishes both sets as enums; a new agent turns this red until
    // its constant is added here and in the class.
    [Fact]
    public void AiIdentifiersMatchTheContract()
    {
        Assert.Equal(35, AgentIds.Length);
        Assert.Equal(19, ProviderIds.Length);
        Assert.Equal(AgentIds, ContractEnum("AIAgentOut", "id"));
        Assert.Equal(ProviderIds, ContractEnum("AIAgentOut", "provider"));
        Assert.Equal(AgentIds, EventsQueryEnum("ai_agent"));
        Assert.Equal(ProviderIds, EventsQueryEnum("ai_provider"));
    }

    // Every closed set of the event object is an enum in the contract; a
    // value added there turns this red until it is named here.
    [Fact]
    public void EventObjectValuesMatchTheContract()
    {
        AssertSameSet(ContractEnum("EventSignalGroup", "result"), typeof(CheckResults));
        AssertSameSet(ContractEnum("EventSignalGroup", "reason"), typeof(CheckReasons));
        AssertSameSet(ContractEnum("EventSignalGroup", "confidence"), typeof(Confidences));
        AssertSameSet(ContractEnum("EventFiredSignal", "confidence"), typeof(Confidences));
        AssertSameSet(ContractEnum("EventRisk", "level"), typeof(SuspectLevels));
        AssertSameSet(ContractEnum("EventObject", "state_reason"), typeof(StateReasons));
        AssertSameSet(ContractEnum("EventObject", "environment"), typeof(Environments));
        AssertSameSet(ContractEnum("EventNetwork", "anonymity"), typeof(AnonymityNetworks));
        AssertSameSet(ContractEnum("EventDevice", "platform"), typeof(Platforms));
        AssertSameSet(ContractEnum("EventDevice", "kind"), typeof(DeviceKinds));
        AssertSameSet(ContractEnum("EventDevice", "os"), typeof(OperatingSystems));
        AssertSameSet(ContractEnum("EventSDK", "platform"), typeof(SdkPlatforms));
        AssertSameSet(ContractEnum("EventAI", "purpose"), typeof(AiPurposes));
        AssertSameSet(ContractEnum("EventAI", "runtime"), typeof(AiRuntimes));
        AssertSameSet(ContractEnum("EventAIVerification", "method"), typeof(AiVerificationMethods));
        AssertSameSet(ContractEnum("EventAIVerification", "result"), typeof(AiVerificationResults));
        Assert.Equal(AgentIds, ContractEnum("EventAI", "id"));
        Assert.Equal(ProviderIds, ContractEnum("EventAI", "provider"));

        // The event states and visitor kinds hold one more value each, used
        // outside the event object: a pending read, and a sightings answer.
        HashSet<string> states = [.. Constants(typeof(EventStates)).Values];
        Assert.All(ContractEnum("EventObject", "state"), value => Assert.Contains(value, states));
        HashSet<string> kinds = [.. Constants(typeof(VisitorKinds)).Values];
        Assert.All(ContractEnum("EventVisitor", "kind"), value => Assert.Contains(value, kinds));
        HashSet<string> reasons = [.. Constants(typeof(RefusalReasons)).Values];
        Assert.All(ContractEnum("Refusal", "reason"), value => Assert.Contains(value, reasons));

        HashSet<string> signals = [.. Constants(typeof(Signals)).Values];
        Assert.All(ContractEnum("EventFiredSignal", "signal"), value => Assert.Contains(value, signals));
        Assert.Equal(
            ServerGroups.OrderBy(v => v, StringComparer.Ordinal),
            Fixtures.Groups().OrderBy(v => v, StringComparer.Ordinal));
    }

    private static void AssertSameSet(string[] contract, Type constants) =>
        Assert.Equal(
            contract.OrderBy(v => v, StringComparer.Ordinal),
            Constants(constants).Values.OrderBy(v => v, StringComparer.Ordinal));

    private static string[] EventsQueryEnum(string name)
    {
        using JsonDocument openApi = JsonDocument.Parse(
            File.ReadAllBytes(Path.Combine(Fixtures.ContractDirectory, "openapi.json")));
        JsonElement parameter = openApi.RootElement
            .GetProperty("paths").GetProperty("/api/v1/events").GetProperty("get").GetProperty("parameters")
            .EnumerateArray().Single(p => p.GetProperty("name").GetString() == name);
        return parameter.GetProperty("schema").GetProperty("enum")
            .EnumerateArray().Select(value => value.GetString()!).ToArray();
    }

    [Fact]
    public void VerifyReasonsMatchEverySdk()
    {
        Dictionary<string, string> constants = Constants(typeof(VerifyReasons));
        Assert.Equal(
            new[] { "", "already_consumed", "not_found", "tag_mismatch", "too_old", "unidentifiable", "unscored" },
            constants.Values.Distinct().OrderBy(v => v, StringComparer.Ordinal));
        Assert.Equal(VerifyReasons.Ok, VerifyReasons.None);
    }

    // Constants rather than a wrapper type, so they work as switch labels.
    private static string Route(string? level) => level switch
    {
        SuspectLevels.High => "review",
        SuspectLevels.Medium or SuspectLevels.Low => "allow",
        _ => "unknown",
    };

    [Fact]
    public async Task UnknownServerValuesStillDeserialize()
    {
        string body = Fixtures.EventRead(ev =>
        {
            ev["state"] = "a_state_from_the_future";
            ev["risk"]!["level"] = "severe";
            ev["network"]!["anonymity"] = "mesh";
            JsonObject bot = ev["signals"]!["bot"]!.AsObject();
            bot["result"] = "a_result_from_the_future";
            bot["confidence"] = "certain";
            bot["fired"]!.AsArray().Add(new JsonObject
            {
                ["signal"] = "a_signal_from_the_future",
                ["weight"] = 9,
                ["confidence"] = null,
            });
        });
        await using TestApi api = await TestApi.RespondAsync(200, body);
        using FingerlyClient fingerly = new(new FingerlyOptions
        {
            SecretKey = "fly_sk_staging_abc123",
            Endpoint = api.Origin,
            AllowInsecureLoopback = true,
        });

        EventObject stored = (await fingerly.Events.GetAsync("r1")).Event;

        Assert.Equal("severe", stored.Risk?.Level);
        Assert.Equal("unknown", Route(stored.Risk?.Level));
        Assert.Equal("mesh", stored.Network?.Anonymity);
        Assert.Equal("a_state_from_the_future", stored.State);
        EventSignalGroup bot = Assert.IsType<EventSignalGroup>(stored.Signals?.Bot);
        Assert.Equal("a_result_from_the_future", bot.Result);
        Assert.Equal("certain", bot.Confidence);
        Assert.Contains(bot.Fired, f => f.Signal == Signals.Automation);
        Assert.Equal("a_signal_from_the_future", bot.Fired[^1].Signal);
        Assert.NotEqual(SuspectLevels.High, stored.Risk?.Level);
    }

    [Fact]
    public void UnknownWebhookTypeStillParses()
    {
        WebhookEvent delivery = Webhooks.Parse(Encoding.UTF8.GetBytes(
            """{"id":"evt_1","type":"something.new","version":1,"organization_id":"o1","environment":"live","created_at":"2026-09-17T12:00:00Z","data":{"any":"shape"}}"""));

        Assert.Equal("something.new", delivery.Type);
        Assert.Null(delivery.Event);
        Assert.Null(delivery.Refusal);
        Assert.Equal("shape", delivery.Data.GetProperty("any").GetString());
        Assert.Equal(WebhookEnvironments.Live, delivery.Environment);
        Assert.NotEqual(WebhookEventTypes.VisitorSuspect, delivery.Type);
    }
}
