using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fingerly;

/// <summary>
/// One identification: what <see cref="EventsService.GetAsync"/> and
/// <see cref="EventsService.ListAsync"/> return, and the data of the
/// <c>identification.completed</c> and <c>visitor.suspect</c> webhooks.
/// </summary>
/// <remarks>
/// <para>
/// Every key is always sent. A key with no value is
/// <see langword="null"/>: <see cref="Risk"/> and <see cref="Signals"/> on an
/// event that was not scored, <see cref="Network"/> when the request had no
/// usable address, <see cref="Velocity"/> when nothing was counted. A body
/// missing a key, or holding <see langword="null"/> where this type has no
/// null, is refused as a <see cref="FingerlyException"/>.
/// </para>
/// <para>
/// Every value from a closed set, such as <see cref="State"/> or
/// <see cref="EventVisitor.Kind"/>, stays a string, so a value the API adds
/// later still reads; compare it with the named values, such as
/// <see cref="EventStates"/>, and keep a default branch. A key the API adds
/// later is reachable through <see cref="Raw"/>.
/// </para>
/// <code>
/// if (ev.Risk is null) return "unscored";
/// if (ev.Risk.Level == SuspectLevels.High) return "review";
/// if (ev.Signals?.Vpn?.Result == CheckResults.Found) return "step-up";
/// </code>
/// </remarks>
public sealed class EventObject : IJsonOnDeserialized
{
    /// <summary>The identification's id, a UUIDv7: what <see cref="EventsService.GetAsync"/> reads.</summary>
    [JsonPropertyName("request_id")]
    [JsonRequired]
    public string RequestId { get; init; } = string.Empty;

    /// <summary>The project of the key that sent the report, a UUID.</summary>
    [JsonPropertyName("project_id")]
    [JsonRequired]
    public string ProjectId { get; init; } = string.Empty;

    /// <summary>
    /// When the identification happened, in UTC. A body whose time is not
    /// RFC 3339 with an offset does not read.
    /// </summary>
    [JsonPropertyName("occurred_at")]
    [JsonRequired]
    [JsonConverter(typeof(Rfc3339Converter))]
    public DateTimeOffset OccurredAt { get; init; }

    /// <summary>
    /// The environment of the key that sent the report: <c>production</c>,
    /// <c>staging</c> or <c>development</c>. See <see cref="Environments"/>.
    /// </summary>
    [JsonPropertyName("environment")]
    [JsonRequired]
    public string Environment { get; init; } = string.Empty;

    /// <summary>
    /// The page origin a browser sent, such as <c>https://shop.example.com</c>.
    /// <see langword="null"/> when there was none, as from an app.
    /// </summary>
    [JsonPropertyName("origin")]
    [JsonRequired]
    public string? Origin { get; init; }

    /// <summary>The tag the SDK was given, echoed back. <see langword="null"/> when none was set.</summary>
    [JsonPropertyName("tag")]
    [JsonRequired]
    public string? Tag { get; init; }

    /// <summary>
    /// <c>enriched</c>, or <c>unavailable</c> when the address could not be
    /// looked up. See <see cref="EventStates"/>.
    /// </summary>
    [JsonPropertyName("state")]
    [JsonRequired]
    public string State { get; init; } = string.Empty;

    /// <summary>
    /// Why the event is unavailable, as a short stable token. See
    /// <see cref="StateReasons"/>. <see langword="null"/> when
    /// <see cref="State"/> is <see cref="EventStates.Enriched"/>.
    /// </summary>
    [JsonPropertyName("state_reason")]
    [JsonRequired]
    public string? StateReason { get; init; }

    /// <summary>The page the report came from. <see langword="null"/> when the report named none.</summary>
    [JsonPropertyName("page")]
    [JsonRequired]
    public EventPage? Page { get; init; }

    /// <summary>Who the visitor is. Never null.</summary>
    [JsonPropertyName("visitor")]
    [JsonRequired]
    public EventVisitor Visitor { get; init; } = null!;

    /// <summary>
    /// The score and its level. <see langword="null"/> when the event was not
    /// scored, which must never be read as a score of 0.
    /// </summary>
    [JsonPropertyName("risk")]
    [JsonRequired]
    public EventRisk? Risk { get; init; }

    /// <summary>
    /// Every signal group and what it found. <see langword="null"/> when the
    /// event was not scored.
    /// </summary>
    [JsonPropertyName("signals")]
    [JsonRequired]
    public EventSignals? Signals { get; init; }

    /// <summary>What the report came from. Never null.</summary>
    [JsonPropertyName("device")]
    [JsonRequired]
    public EventDevice Device { get; init; } = null!;

    /// <summary>The SDK that sent the report and the key it used. Never null.</summary>
    [JsonPropertyName("sdk")]
    [JsonRequired]
    public EventSdk Sdk { get; init; } = null!;

    /// <summary>What is known about the address. <see langword="null"/> when the address was unusable.</summary>
    [JsonPropertyName("network")]
    [JsonRequired]
    public EventNetwork? Network { get; init; }

    /// <summary>
    /// How often this visitor and this address were identified, over three
    /// windows. <see langword="null"/> when nothing was counted.
    /// </summary>
    [JsonPropertyName("velocity")]
    [JsonRequired]
    public EventVelocity? Velocity { get; init; }

    /// <summary>
    /// The event object exactly as it arrived, so a key the API adds after
    /// this SDK was released is reachable without an upgrade.
    /// </summary>
    [JsonIgnore]
    public JsonElement Raw { get; internal set; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(RequestId, "request_id");
        Decode.Present(ProjectId, "project_id");
        Decode.Present(Environment, "environment");
        Decode.Present(State, "state");
        Decode.Present(Visitor, "visitor");
        Decode.Present(Device, "device");
        Decode.Present(Sdk, "sdk");
    }

    /// <summary>Reads one event object out of a tree, keeping the tree as <see cref="Raw"/>.</summary>
    /// <exception cref="FingerlyException">The tree is not an event object.</exception>
    internal static EventObject Read(JsonElement tree)
    {
        EventObject value = Json.Read(tree, FingerlyJsonContext.Default.EventObject);
        value.Raw = tree;
        return value;
    }

    /// <inheritdoc/>
    public override string ToString() =>
        "EventObject[requestId=" + RequestId + ", visitorId=" + Visitor?.Id + "]";
}

/// <summary>The page a report came from.</summary>
public sealed class EventPage : IJsonOnDeserialized
{
    /// <summary>The page's host, such as <c>shop.example.com</c>.</summary>
    [JsonPropertyName("host")]
    [JsonRequired]
    public string Host { get; init; } = string.Empty;

    /// <summary>The page's path; <c>/</c> when the report named only a host.</summary>
    [JsonPropertyName("path")]
    [JsonRequired]
    public string Path { get; init; } = string.Empty;

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(Host, "page.host");
        Decode.Present(Path, "page.path");
    }

    /// <inheritdoc/>
    public override string ToString() => "EventPage[" + Host + Path + "]";
}

/// <summary>Who an event's visitor is.</summary>
public sealed class EventVisitor : IJsonOnDeserialized
{
    /// <summary>
    /// Who this visitor is, stable across their visits.
    /// <see langword="null"/> when <see cref="Identifiable"/> is false.
    /// </summary>
    [JsonPropertyName("id")]
    [JsonRequired]
    public string? Id { get; init; }

    /// <summary>
    /// <c>human</c>, <c>ai_bot</c>, <c>automation</c> or <c>search_crawler</c>.
    /// See <see cref="VisitorKinds"/>.
    /// </summary>
    [JsonPropertyName("kind")]
    [JsonRequired]
    public string Kind { get; init; } = string.Empty;

    /// <summary>False when the report carried too little to identify anyone.</summary>
    [JsonPropertyName("identifiable")]
    [JsonRequired]
    public bool Identifiable { get; init; }

    /// <summary>
    /// Whether this is the first time this visitor has been seen; false when
    /// <see cref="Identifiable"/> is false.
    /// </summary>
    [JsonPropertyName("is_new")]
    [JsonRequired]
    public bool IsNew { get; init; }

    /// <summary>
    /// How sure the identification is, 0 to 100; 0 when
    /// <see cref="Identifiable"/> is false.
    /// </summary>
    [JsonPropertyName("confidence")]
    [JsonRequired]
    public int Confidence { get; init; }

    /// <summary>
    /// When this visitor was first seen. <see langword="null"/> when
    /// <see cref="Identifiable"/> is false or the time was not recorded.
    /// </summary>
    [JsonPropertyName("first_seen_at")]
    [JsonRequired]
    public DateTimeOffset? FirstSeenAt { get; init; }

    /// <summary>
    /// When this visitor was seen before this event. <see langword="null"/>
    /// on a first visit (<see cref="IsNew"/> is true), when
    /// <see cref="Identifiable"/> is false, or when the time was not recorded.
    /// </summary>
    [JsonPropertyName("last_seen_at")]
    [JsonRequired]
    public DateTimeOffset? LastSeenAt { get; init; }

    /// <summary>
    /// The AI agent, when <see cref="Kind"/> is <see cref="VisitorKinds.AiBot"/>.
    /// <see langword="null"/> otherwise.
    /// </summary>
    [JsonPropertyName("ai")]
    [JsonRequired]
    public EventAi? Ai { get; init; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Present(Kind, "visitor.kind");

    /// <inheritdoc/>
    public override string ToString() =>
        "EventVisitor[id=" + Id + ", kind=" + Kind + ", identifiable=" + (Identifiable ? "true" : "false") + "]";
}

/// <summary>
/// The AI agent behind a visitor whose <see cref="EventVisitor.Kind"/> is
/// <see cref="VisitorKinds.AiBot"/>.
/// </summary>
/// <remarks>
/// Code compares <see cref="Id"/> and <see cref="Provider"/> with
/// <see cref="AiAgentIds"/> and <see cref="AiProviders"/>, never
/// <see cref="Name"/> or <see cref="ProviderName"/>, which are display text.
/// An identifier names the agent's claim, so a decision to let an agent in
/// also checks that <see cref="EventAiVerification.Result"/> is
/// <see cref="AiVerificationResults.Pass"/>.
/// <code>
/// if (ev.Visitor.Ai?.Id == AiAgentIds.ChatgptAgent
///     &amp;&amp; ev.Visitor.Ai.Verification.Result == AiVerificationResults.Pass)
/// {
///     // OpenAI's agent, verified
/// }
/// </code>
/// </remarks>
public sealed class EventAi : IJsonOnDeserialized
{
    /// <summary>
    /// The agent's fixed identifier, such as <c>chatgpt-agent</c>: the value
    /// to compare, against <see cref="AiAgentIds"/>. <see langword="null"/>
    /// when <see cref="Declared"/> is false.
    /// </summary>
    [JsonPropertyName("id")]
    [JsonRequired]
    public string? Id { get; init; }

    /// <summary>
    /// The agent's name as its operator writes it. Display text: compare
    /// <see cref="Id"/> instead.
    /// </summary>
    [JsonPropertyName("name")]
    [JsonRequired]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// The fixed identifier of the company behind the agent, such as
    /// <c>openai</c>: the value to compare, against <see cref="AiProviders"/>.
    /// <see langword="null"/> when <see cref="Declared"/> is false.
    /// </summary>
    [JsonPropertyName("provider")]
    [JsonRequired]
    public string? Provider { get; init; }

    /// <summary>
    /// The company's name as it writes it. Display text: compare
    /// <see cref="Provider"/> instead.
    /// </summary>
    [JsonPropertyName("provider_name")]
    [JsonRequired]
    public string ProviderName { get; init; } = string.Empty;

    /// <summary>
    /// What the operator says the traffic is for: <c>training</c>,
    /// <c>search</c>, <c>user_fetch</c> or <c>agent</c>. See <see cref="AiPurposes"/>.
    /// </summary>
    [JsonPropertyName("purpose")]
    [JsonRequired]
    public string Purpose { get; init; } = string.Empty;

    /// <summary>
    /// Where the agent runs: <c>provider_cloud</c>, <c>hosted_browser</c> or
    /// <c>user_device</c>. See <see cref="AiRuntimes"/>.
    /// </summary>
    [JsonPropertyName("runtime")]
    [JsonRequired]
    public string Runtime { get; init; } = string.Empty;

    /// <summary>True when the agent named itself.</summary>
    [JsonPropertyName("declared")]
    [JsonRequired]
    public bool Declared { get; init; }

    /// <summary>How the agent's claimed identity was checked, and what that found. Never null.</summary>
    [JsonPropertyName("verification")]
    [JsonRequired]
    public EventAiVerification Verification { get; init; } = null!;

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(Name, "visitor.ai.name");
        Decode.Present(ProviderName, "visitor.ai.provider_name");
        Decode.Present(Purpose, "visitor.ai.purpose");
        Decode.Present(Runtime, "visitor.ai.runtime");
        Decode.Present(Verification, "visitor.ai.verification");
    }

    /// <inheritdoc/>
    public override string ToString() =>
        "EventAi[id=" + Id + ", name=" + Name + ", provider=" + Provider + ", purpose=" + Purpose + "]";
}

/// <summary>How an <see cref="EventAi"/>'s claimed identity was checked.</summary>
public sealed class EventAiVerification : IJsonOnDeserialized
{
    /// <summary>
    /// Which check confirmed the claim: <c>signature</c>, <c>ip_list</c>,
    /// <c>reverse_dns</c>, or <c>none</c>. See <see cref="AiVerificationMethods"/>.
    /// </summary>
    [JsonPropertyName("method")]
    [JsonRequired]
    public string Method { get; init; } = string.Empty;

    /// <summary>
    /// <c>pass</c>, <c>fail</c> or <c>not_attempted</c>. See
    /// <see cref="AiVerificationResults"/>.
    /// </summary>
    [JsonPropertyName("result")]
    [JsonRequired]
    public string Result { get; init; } = string.Empty;

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(Method, "visitor.ai.verification.method");
        Decode.Present(Result, "visitor.ai.verification.result");
    }

    /// <inheritdoc/>
    public override string ToString() =>
        "EventAiVerification[method=" + Method + ", result=" + Result + "]";
}

/// <summary>An event's score, its level and the threshold that banded it.</summary>
public sealed class EventRisk : IJsonOnDeserialized
{
    /// <summary>The weighted sum of the signals that counted, 0 to 65,535.</summary>
    [JsonPropertyName("score")]
    [JsonRequired]
    public int Score { get; init; }

    /// <summary>
    /// <c>low</c>, <c>medium</c> or <c>high</c>, against the project's
    /// threshold. See <see cref="SuspectLevels"/>.
    /// </summary>
    [JsonPropertyName("level")]
    [JsonRequired]
    public string Level { get; init; } = string.Empty;

    /// <summary>
    /// The project's threshold the level was set against.
    /// <see langword="null"/> on an event recorded before it was kept.
    /// </summary>
    [JsonPropertyName("threshold")]
    [JsonRequired]
    public int? Threshold { get; init; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Present(Level, "risk.level");

    /// <inheritdoc/>
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Diagnostic text, not a formatted value a caller parses.")]
    public override string ToString() => "EventRisk[score=" + Score + ", level=" + Level + "]";
}

/// <summary>What an event's report came from.</summary>
public sealed class EventDevice : IJsonOnDeserialized
{
    /// <summary>
    /// What the report was scored as: <c>web</c>, <c>android</c> or
    /// <c>ios</c>. See <see cref="Platforms"/>. <see cref="EventSdk.Platform"/>
    /// names the SDK, which can be a bridge.
    /// </summary>
    [JsonPropertyName("platform")]
    [JsonRequired]
    public string Platform { get; init; } = string.Empty;

    /// <summary>
    /// <c>desktop</c>, <c>mobile</c>, <c>tablet</c> or <c>server</c>. See
    /// <see cref="DeviceKinds"/>. <see langword="null"/> when unknown.
    /// </summary>
    [JsonPropertyName("kind")]
    [JsonRequired]
    public string? Kind { get; init; }

    /// <summary>
    /// The operating system, without a release. See
    /// <see cref="OperatingSystems"/>. <see langword="null"/> when unknown.
    /// </summary>
    [JsonPropertyName("os")]
    [JsonRequired]
    public string? Os { get; init; }

    /// <summary>The browser or app that sent the report. <see langword="null"/> when unknown.</summary>
    [JsonPropertyName("agent")]
    [JsonRequired]
    public EventDeviceAgent? Agent { get; init; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Present(Platform, "device.platform");

    /// <inheritdoc/>
    public override string ToString() => "EventDevice[platform=" + Platform + ", os=" + Os + "]";
}

/// <summary>The browser or app that sent a report.</summary>
public sealed class EventDeviceAgent : IJsonOnDeserialized
{
    /// <summary>
    /// The browser or app by name, such as <c>Chrome</c> or <c>iOS App</c>.
    /// See <see cref="Browsers"/>; it also names apps, so let any other value
    /// through.
    /// </summary>
    [JsonPropertyName("name")]
    [JsonRequired]
    public string Name { get; init; } = string.Empty;

    /// <summary>The browser's major version. <see langword="null"/> on an app.</summary>
    [JsonPropertyName("version")]
    [JsonRequired]
    public string? Version { get; init; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Present(Name, "device.agent.name");

    /// <inheritdoc/>
    public override string ToString() => "EventDeviceAgent[" + Name + " " + Version + "]";
}

/// <summary>The SDK that sent a report and the key it used.</summary>
public sealed class EventSdk : IJsonOnDeserialized
{
    /// <summary>
    /// The SDK that sent the report: <c>web</c>, <c>ios</c>, <c>android</c>,
    /// or a bridge such as <c>react-native-ios</c>. See <see cref="SdkPlatforms"/>.
    /// </summary>
    [JsonPropertyName("platform")]
    [JsonRequired]
    public string Platform { get; init; } = string.Empty;

    /// <summary>The SDK's version.</summary>
    [JsonPropertyName("version")]
    [JsonRequired]
    public string Version { get; init; } = string.Empty;

    /// <summary>The SDK key the report was sent with.</summary>
    [JsonPropertyName("key_id")]
    [JsonRequired]
    public string KeyId { get; init; } = string.Empty;

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(Platform, "sdk.platform");
        Decode.Present(Version, "sdk.version");
        Decode.Present(KeyId, "sdk.key_id");
    }

    /// <inheritdoc/>
    public override string ToString() => "EventSdk[" + Platform + "/" + Version + "]";
}

/// <summary>What is known about a request's address.</summary>
/// <remarks>
/// <see cref="Anonymity"/> is what the address is. <see cref="EventObject.Signals"/>
/// is what counted for the project. The two can differ: an address can be a
/// <see cref="Anonymities.Vpn"/> while the project's weighting leaves
/// the <see cref="Fingerly.Signals.Vpn"/> group not found.
/// </remarks>
public sealed class EventNetwork : IJsonOnDeserialized
{
    /// <summary>
    /// The network the request came from: an IPv4 /24 or an IPv6 /40, such as
    /// <c>203.0.113.0/24</c>. Fingerly never returns the address itself.
    /// </summary>
    [JsonPropertyName("ip_network")]
    [JsonRequired]
    public string IpNetwork { get; init; } = string.Empty;

    /// <summary>The autonomous system announcing the address. <see langword="null"/> when unknown.</summary>
    [JsonPropertyName("asn")]
    [JsonRequired]
    public EventAsn? Asn { get; init; }

    /// <summary>The country the address is in. <see langword="null"/> when unknown.</summary>
    [JsonPropertyName("location")]
    [JsonRequired]
    public EventLocation? Location { get; init; }

    /// <summary>
    /// The kind of anonymizing network the address belongs to: <c>tor</c>,
    /// <c>relay</c>, <c>vpn</c>, <c>proxy</c> or <c>hosting</c>, or
    /// <c>none</c> for an ordinary one. See <see cref="Anonymities"/>.
    /// <see langword="null"/> when the address could not be classified.
    /// </summary>
    [JsonPropertyName("anonymity")]
    [JsonRequired]
    public string? Anonymity { get; init; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Present(IpNetwork, "network.ip_network");

    /// <inheritdoc/>
    public override string ToString() => "EventNetwork[" + IpNetwork + ", anonymity=" + Anonymity + "]";
}

/// <summary>The autonomous system an address belongs to.</summary>
public sealed class EventAsn
{
    /// <summary>The AS number, such as 3320.</summary>
    [JsonPropertyName("number")]
    [JsonRequired]
    public long Number { get; init; }

    /// <summary>The network's name. <see langword="null"/> when unknown.</summary>
    [JsonPropertyName("name")]
    [JsonRequired]
    public string? Name { get; init; }

    /// <inheritdoc/>
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Diagnostic text, not a formatted value a caller parses.")]
    public override string ToString() => "EventAsn[AS" + Number + " " + Name + "]";
}

/// <summary>The country an address is in.</summary>
public sealed class EventLocation : IJsonOnDeserialized
{
    /// <summary>The ISO 3166-1 alpha-2 country code.</summary>
    [JsonPropertyName("country_code")]
    [JsonRequired]
    public string CountryCode { get; init; } = string.Empty;

    /// <summary>The country's English name.</summary>
    [JsonPropertyName("country_name")]
    [JsonRequired]
    public string CountryName { get; init; } = string.Empty;

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(CountryCode, "network.location.country_code");
        Decode.Present(CountryName, "network.location.country_name");
    }

    /// <inheritdoc/>
    public override string ToString() => "EventLocation[" + CountryCode + "]";
}

/// <summary>How often a visitor and an address were identified, over three windows.</summary>
public sealed class EventVelocity : IJsonOnDeserialized
{
    /// <summary>The 5 minutes up to and including this event. Never null.</summary>
    [JsonPropertyName("minutes_5")]
    [JsonRequired]
    public EventVelocityWindow Minutes5 { get; init; } = null!;

    /// <summary>The hour up to and including this event. Never null.</summary>
    [JsonPropertyName("hours_1")]
    [JsonRequired]
    public EventVelocityWindow Hours1 { get; init; } = null!;

    /// <summary>The 24 hours up to and including this event. Never null.</summary>
    [JsonPropertyName("hours_24")]
    [JsonRequired]
    public EventVelocityWindow Hours24 { get; init; } = null!;

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(Minutes5, "velocity.minutes_5");
        Decode.Present(Hours1, "velocity.hours_1");
        Decode.Present(Hours24, "velocity.hours_24");
    }
}

/// <summary>The four counts of one velocity window.</summary>
/// <remarks>
/// A count is <see langword="null"/> in all three windows when it was not
/// counted, which is never the same as 0: the current event is always one of
/// a counted window.
/// </remarks>
public sealed class EventVelocityWindow
{
    /// <summary>
    /// Identifications of this visitor. <see langword="null"/> when the
    /// visitor is not identifiable, or when not counted.
    /// </summary>
    [JsonPropertyName("events")]
    [JsonRequired]
    public int? Events { get; init; }

    /// <summary>
    /// Identifications from this address, by anyone. <see langword="null"/>
    /// when <see cref="EventObject.Network"/> is null, or when not counted.
    /// </summary>
    [JsonPropertyName("ip_events")]
    [JsonRequired]
    public int? IpEvents { get; init; }

    /// <summary>
    /// Networks this visitor was seen from. <see langword="null"/> when the
    /// visitor is not identifiable, the network is null, or when not counted.
    /// </summary>
    [JsonPropertyName("distinct_networks")]
    [JsonRequired]
    public int? DistinctNetworks { get; init; }

    /// <summary>
    /// Countries this visitor was seen from. <see langword="null"/> when the
    /// visitor is not identifiable, the location is null, or when not counted.
    /// </summary>
    [JsonPropertyName("distinct_countries")]
    [JsonRequired]
    public int? DistinctCountries { get; init; }
}

/// <summary>
/// What <see cref="EventsService.GetAsync"/> returns: the event, and what the
/// archive and the consume route add beside it.
/// </summary>
public sealed class EventRead : IJsonOnDeserialized
{
    /// <summary>The identification. Never null.</summary>
    [JsonPropertyName("event")]
    [JsonRequired]
    public EventObject Event { get; init; } = null!;

    /// <summary>
    /// Whether the archived submission can be read now: false in the seconds
    /// after the identification, until it has been archived.
    /// </summary>
    [JsonPropertyName("has_document")]
    [JsonRequired]
    public bool HasDocument { get; init; }

    /// <summary>
    /// When the event was first consumed with
    /// <see cref="EventsService.ConsumeAsync"/>. <see langword="null"/> while
    /// it has not been.
    /// </summary>
    [JsonPropertyName("consumed_at")]
    [JsonRequired]
    public DateTimeOffset? ConsumedAt { get; init; }

    /// <summary>
    /// What Fingerly keeps of the submission: the scoring record and the IP
    /// intelligence, with no raw signals, user agent or address.
    /// <see langword="null"/> while <see cref="HasDocument"/> is false, or
    /// when the archive could not answer in time. Its contents are
    /// deliberately opaque, not a public contract.
    /// <see cref="AttestationStates"/>, <see cref="AttestationStatuses"/> and
    /// <see cref="AttestSkippedReasons"/> name the values of
    /// <c>attestation.state</c>, <c>attestation.status</c> and
    /// <c>attestation.attest_skipped</c>.
    /// </summary>
    [JsonPropertyName("document")]
    [JsonRequired]
    public JsonElement? Document { get; init; }

    /// <summary>The response body exactly as it arrived.</summary>
    [JsonIgnore]
    public JsonElement Raw { get; internal set; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Present(Event, "event");

    /// <inheritdoc/>
    public override string ToString() =>
        "EventRead[requestId=" + Event?.RequestId + ", hasDocument=" + (HasDocument ? "true" : "false") + "]";
}

/// <summary>What <see cref="EventsService.ListAsync"/> returns: one page of events, newest first.</summary>
public sealed class EventList : IJsonOnDeserialized
{
    /// <summary>The events on this page. Never null; possibly empty.</summary>
    [JsonPropertyName("rows")]
    [JsonRequired]
    public IReadOnlyList<EventObject> Rows { get; init; } = Array.Empty<EventObject>();

    /// <summary>The one-based page number returned.</summary>
    [JsonPropertyName("page")]
    [JsonRequired]
    public int Page { get; init; }

    /// <summary>Rows per page the server applied.</summary>
    [JsonPropertyName("page_size")]
    [JsonRequired]
    public int PageSize { get; init; }

    /// <summary>The response body exactly as it arrived.</summary>
    [JsonIgnore]
    public JsonElement Raw { get; internal set; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Entries(Rows, "rows");

    /// <inheritdoc/>
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Diagnostic text, not a formatted value a caller parses.")]
    public override string ToString() =>
        "EventList[page=" + Page + ", pageSize=" + PageSize + ", rows=" + Rows.Count + "]";
}

/// <summary>
/// The data of an <c>identification.refused</c> webhook: which request was
/// refused, and why.
/// </summary>
public sealed class Refusal : IJsonOnDeserialized
{
    /// <summary>Identifies the refused request.</summary>
    [JsonPropertyName("request_id")]
    [JsonRequired]
    public string RequestId { get; init; } = string.Empty;

    /// <summary>The SDK key the request was sent with.</summary>
    [JsonPropertyName("sdk_key_id")]
    [JsonRequired]
    public string SdkKeyId { get; init; } = string.Empty;

    /// <summary>The key's project. <see langword="null"/> when the request named no key that exists.</summary>
    [JsonPropertyName("project_id")]
    [JsonRequired]
    public string? ProjectId { get; init; }

    /// <summary>Why the request was refused. See <see cref="RefusalReasons"/>.</summary>
    [JsonPropertyName("reason")]
    [JsonRequired]
    public string Reason { get; init; } = string.Empty;

    /// <summary>The HTTP status the request was answered with.</summary>
    [JsonPropertyName("status")]
    [JsonRequired]
    public int Status { get; init; }

    /// <summary>When a rate refusal can be retried, in seconds. <see langword="null"/> for any other reason.</summary>
    [JsonPropertyName("retry_after_seconds")]
    [JsonRequired]
    public int? RetryAfterSeconds { get; init; }

    /// <summary>Which limit refused the request. See <see cref="RateLimitScopes"/>. <see langword="null"/> when none applies.</summary>
    [JsonPropertyName("scope")]
    [JsonRequired]
    public string? Scope { get; init; }

    /// <summary>How many refusals of the same reason were folded into this one since the last one sent.</summary>
    [JsonPropertyName("suppressed")]
    [JsonRequired]
    public int Suppressed { get; init; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(RequestId, "request_id");
        Decode.Present(SdkKeyId, "sdk_key_id");
        Decode.Present(Reason, "reason");
    }

    /// <inheritdoc/>
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Diagnostic text, not a formatted value a caller parses.")]
    public override string ToString() =>
        "Refusal[requestId=" + RequestId + ", reason=" + Reason + ", status=" + Status + "]";
}

/// <summary>The checks every decoded type runs on itself once bound.</summary>
internal static class Decode
{
    /// <summary>
    /// Refuses a <see langword="null"/> where the type has none: the binder
    /// stores a JSON <c>null</c> whatever the annotation says.
    /// </summary>
    /// <exception cref="JsonException">The value is null. The message names the key, never a value.</exception>
    internal static void Present(object? value, string key)
    {
        if (value is null)
        {
            throw new JsonException(key + " is null");
        }
    }

    /// <summary>Refuses a null list, or a list holding a null entry.</summary>
    /// <exception cref="JsonException">The list or one of its entries is null.</exception>
    internal static void Entries<T>(IReadOnlyList<T>? items, string key)
        where T : class
    {
        Present(items, key);
        foreach (T? item in items!)
        {
            Present(item, key + "[]");
        }
    }
}
