using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fingerly;

/// <summary>One signal that contributed to an event's suspect score, with the group it was scored under.</summary>
/// <remarks>
/// An event carries one trigger per signal, so two signals of one group are
/// two triggers. Compare <see cref="Group"/> to ask about a group, such as
/// <see cref="Signals.Vpn"/>, and <see cref="Signal"/> to ask about one signal.
/// </remarks>
public sealed class EventTrigger
{
    /// <summary>Hardware attestation failed cryptographic, chain, replay or ownership verification.</summary>
    public const string SignalAttestationFailed = Signals.AttestationFailed;

    /// <summary>Native device could have offered hardware attestation proof and did not.</summary>
    public const string SignalAttestationMissing = Signals.AttestationMissing;

    /// <summary>Unproven or rejected native report naming an install an attested key owns.</summary>
    public const string SignalAttestationDowngrade = Signals.AttestationDowngrade;

    /// <summary>Reported hardware, OS or runtime realms contradict each other.</summary>
    public const string SignalDeviceInconsistent = Signals.DeviceInconsistent;

    /// <summary>Evidence a report always carries is missing: a required native security source or the web worker-realm cross-check.</summary>
    public const string SignalReportIncomplete = Signals.ReportIncomplete;

    /// <summary>Native security source ran but lists probes that threw, were denied or timed out.</summary>
    public const string SignalProbeErrors = Signals.ProbeErrors;

    /// <summary>Browser report without <c>Sec-Fetch-*</c> headers from a browser that always sends them.</summary>
    public const string SignalFetchMetadataMissing = Signals.FetchMetadataMissing;

    /// <summary>Browser report that carried no single-use freshness ticket.</summary>
    public const string SignalWebTicketMissing = Signals.WebTicketMissing;

    /// <summary>Browser report whose freshness ticket did not verify: bad signature, another key's or origin's, expired, or already used.</summary>
    public const string SignalWebTicketInvalid = Signals.WebTicketInvalid;

    /// <summary>Runtime code or natives were patched or tampered with.</summary>
    public const string SignalTampering = Signals.Tampering;

    /// <summary>Browser tampering signal group key on stored event rows.</summary>
    public const string SignalBrowserTampering = Signals.BrowserTampering;

    /// <summary>TLS chain anchored at a non-WebPKI or user-installed root authority.</summary>
    public const string SignalCustomRootCa = Signals.CustomRootCa;

    /// <summary>Managed Android work profile or secondary OS user profile without cloner indicators.</summary>
    public const string SignalSecondaryUserProfile = Signals.SecondaryUserProfile;

    /// <summary>The v3 anti-spoofing signal identifiers.</summary>
    public static IReadOnlyList<string> V3Signals { get; } = new[]
    {
        SignalAttestationFailed,
        SignalAttestationDowngrade,
        SignalDeviceInconsistent,
        SignalReportIncomplete,
        SignalProbeErrors,
        SignalFetchMetadataMissing,
        SignalWebTicketMissing,
        SignalWebTicketInvalid,
        SignalTampering,
        SignalCustomRootCa,
        SignalSecondaryUserProfile,
    };

    /// <summary>
    /// The signal, such as <c>vpn_public</c>, <c>tampering</c> or
    /// <c>attestation_failed</c>; <see cref="Group"/> is its group. Some
    /// names are both a signal and a group, such as <c>device_farm</c>. See
    /// <see cref="Signals"/>.
    /// </summary>
    [JsonPropertyName("signal")]
    public string? Signal { get; init; }

    /// <summary>
    /// The group the signal was scored under, such as <c>vpn</c>, or
    /// <see langword="null"/> when the server did not send it. See
    /// <see cref="Signals"/>.
    /// </summary>
    [JsonPropertyName("group")]
    public string? Group { get; init; }

    /// <summary>The signal's weight in this score.</summary>
    [JsonPropertyName("weight")]
    public int Weight { get; init; }

    /// <summary><c>low</c>, <c>medium</c> or <c>high</c>. See <see cref="Confidences"/>.</summary>
    [JsonPropertyName("confidence")]
    public string? Confidence { get; init; }

    /// <inheritdoc/>
    public override string ToString() =>
        "EventTrigger[" + (Group is null ? string.Empty : Group + "/") + Signal + "=" + Weight + "]";
}

/// <summary>
/// The AI agent behind an event whose <see cref="Event.VisitorKind"/> is
/// <see cref="VisitorKinds.AiBot"/>.
/// </summary>
/// <remarks>
/// The <see cref="Verification"/> result is
/// <see cref="AiVerificationResults.Pass"/> (confirmed to come from the
/// operator it names), <see cref="AiVerificationResults.Fail"/> (the name is
/// borrowed: the request did not come from that operator) or
/// <see cref="AiVerificationResults.NotAttempted"/> with method
/// <see cref="AiVerificationMethods.None"/> (it could not be confirmed; the
/// name is only the client's claim). The method names which check confirmed
/// it. Code compares <see cref="Id"/> and <see cref="Provider"/>
/// with <see cref="AiAgentIds"/> and <see cref="AiProviders"/>, never
/// <see cref="Name"/>, <see cref="ProviderName"/> or <see cref="Event.Agent"/>.
/// <see cref="Id"/>, <see cref="Provider"/>, <see cref="Purpose"/>,
/// <see cref="Runtime"/> and the verification values are plain strings, so a
/// value the API adds later still reads.
/// </remarks>
public sealed class AiAgent
{
    /// <summary>
    /// The agent's fixed identifier, such as <c>gptbot</c> or
    /// <c>chatgpt-agent</c>: the value code compares, against
    /// <see cref="AiAgentIds"/>. Present when <see cref="Declared"/> is true,
    /// otherwise null.
    /// </summary>
    /// <remarks>
    /// It names the agent's claim, so a decision to let an agent in also
    /// checks that <see cref="AiVerification.Result"/> is
    /// <see cref="AiVerificationResults.Pass"/>.
    /// </remarks>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>
    /// The agent's name as its operator writes it, such as <c>GPTBot</c> or
    /// <c>ChatGPT agent</c>. Display text that can change: compare
    /// <see cref="Id"/> instead.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// The fixed identifier of the company that operates the agent, such as
    /// <c>openai</c>, <c>anthropic</c> or <c>google</c>: the value code
    /// compares, against <see cref="AiProviders"/>. Present when
    /// <see cref="Declared"/> is true, otherwise null.
    /// </summary>
    [JsonPropertyName("provider")]
    public string? Provider { get; init; }

    /// <summary>
    /// The company's name as it writes it, such as <c>OpenAI</c>. Display
    /// text: compare <see cref="Provider"/> instead.
    /// </summary>
    [JsonPropertyName("provider_name")]
    public string? ProviderName { get; init; }

    /// <summary>
    /// What the operator says the traffic is for: <c>training</c>,
    /// <c>search</c>, <c>user_fetch</c> or <c>agent</c>. See <see cref="AiPurposes"/>.
    /// </summary>
    [JsonPropertyName("purpose")]
    public string? Purpose { get; init; }

    /// <summary>
    /// Where the agent runs: <c>provider_cloud</c>, <c>hosted_browser</c> or
    /// <c>user_device</c>. See <see cref="AiRuntimes"/>.
    /// </summary>
    [JsonPropertyName("runtime")]
    public string? Runtime { get; init; }

    /// <summary>True when the agent named itself.</summary>
    [JsonPropertyName("declared")]
    public bool Declared { get; init; }

    /// <summary>Whether the agent's claimed identity was confirmed, and by which check.</summary>
    [JsonPropertyName("verification")]
    public AiVerification? Verification { get; init; }

    /// <inheritdoc/>
    public override string ToString() =>
        "AiAgent[id=" + Id + ", name=" + Name + ", provider=" + Provider + ", purpose=" + Purpose + "]";
}

/// <summary>Whether an <see cref="AiAgent"/>'s claimed identity was confirmed, and by which check.</summary>
public sealed class AiVerification
{
    /// <summary>
    /// <c>signature</c>, <c>ip_list</c>, <c>reverse_dns</c> or <c>none</c>.
    /// See <see cref="AiVerificationMethods"/>.
    /// </summary>
    [JsonPropertyName("method")]
    public string? Method { get; init; }

    /// <summary>
    /// <c>pass</c>, <c>fail</c> or <c>not_attempted</c>. See
    /// <see cref="AiVerificationResults"/>.
    /// </summary>
    [JsonPropertyName("result")]
    public string? Result { get; init; }

    /// <inheritdoc/>
    public override string ToString() =>
        "AiVerification[method=" + Method + ", result=" + Result + "]";
}

/// <summary>
/// A stored identification event.
/// </summary>
/// <remarks>
/// <see cref="SuspectScore"/> is <see langword="null"/> when the request was
/// not scored, which must not be read as zero: a visitor about whom nothing
/// fired scores 0, while a submission that was never enriched has no score at
/// all.
/// </remarks>
public sealed class Event
{
    private readonly IReadOnlyList<EventTrigger>? _triggers;

    /// <summary>The identification's id, a UUIDv7.</summary>
    [JsonPropertyName("request_id")]
    public string? RequestId { get; init; }

    /// <summary>
    /// The visitor the device was identified as, or <c>""</c> when the
    /// submission was unidentifiable.
    /// </summary>
    [JsonPropertyName("visitor_id")]
    public string? VisitorId { get; init; }

    /// <summary>When the request arrived.</summary>
    [JsonPropertyName("occurred_at")]
    public DateTimeOffset OccurredAt { get; init; }

    /// <summary>
    /// <c>enriched</c>, or <c>unavailable</c> when the network lookup could
    /// not run. See <see cref="EventStates"/>.
    /// </summary>
    [JsonPropertyName("state")]
    public string? State { get; init; }

    /// <summary>Why enrichment did not happen, on an unavailable event.</summary>
    [JsonPropertyName("reason")]
    public string? Reason { get; init; }

    /// <summary>
    /// The deployment the event came from: <c>production</c>, <c>staging</c>
    /// or <c>development</c>. See <see cref="Environments"/>.
    /// </summary>
    [JsonPropertyName("environment")]
    public string? Environment { get; init; }

    /// <summary>
    /// The scoring profile applied. It differs from <see cref="SdkPlatform"/>:
    /// react-native-ios reports itself as such and is scored as ios. See
    /// <see cref="Platforms"/>.
    /// </summary>
    [JsonPropertyName("platform")]
    public string? Platform { get; init; }

    /// <summary>What the SDK called itself.</summary>
    [JsonPropertyName("sdk_platform")]
    public string? SdkPlatform { get; init; }

    /// <summary>The SDK build that submitted the identification.</summary>
    [JsonPropertyName("sdk_version")]
    public string? SdkVersion { get; init; }

    /// <summary>The browser origin the submission came from.</summary>
    [JsonPropertyName("origin")]
    public string? Origin { get; init; }

    /// <summary>The host of the page that identified the visitor.</summary>
    [JsonPropertyName("url_host")]
    public string? UrlHost { get; init; }

    /// <summary>The path of the page that identified the visitor.</summary>
    [JsonPropertyName("url_path")]
    public string? UrlPath { get; init; }

    /// <summary>Your own reference, as the client sent it.</summary>
    [JsonPropertyName("tag")]
    public string? Tag { get; init; }

    /// <summary>
    /// The Fingerly project the event belongs to, a UUID. <see langword="null"/>
    /// when the server predates projects and did not send it.
    /// </summary>
    [JsonPropertyName("project_id")]
    public string? ProjectId { get; init; }

    /// <summary>
    /// The network the request came from: an IPv4 /24 or an IPv6 /40, such as
    /// <c>203.0.113.0/24</c>. Fingerly never returns the address itself. Null
    /// when absent.
    /// </summary>
    [JsonPropertyName("ip_network")]
    public string? IpNetwork { get; init; }

    /// <summary>The ISO 3166-1 alpha-2 country of that address.</summary>
    [JsonPropertyName("country_code")]
    public string? CountryCode { get; init; }

    /// <summary>The country's name.</summary>
    [JsonPropertyName("country_name")]
    public string? CountryName { get; init; }

    /// <summary>The autonomous system the address belongs to.</summary>
    [JsonPropertyName("asn")]
    public string? Asn { get; init; }

    /// <summary>That autonomous system's name.</summary>
    [JsonPropertyName("asn_name")]
    public string? AsnName { get; init; }

    /// <summary>
    /// <c>tor</c>, <c>relay</c>, <c>vpn</c>, <c>proxy</c> or <c>hosting</c>
    /// (see <see cref="AnonymityNetworks"/>). Absent on an ordinary consumer
    /// connection, which is most of them.
    /// </summary>
    [JsonPropertyName("anonymity_network")]
    public string? AnonymityNetwork { get; init; }

    /// <summary>The browser or application name.</summary>
    [JsonPropertyName("agent")]
    public string? Agent { get; init; }

    /// <summary>Its version.</summary>
    [JsonPropertyName("agent_version")]
    public string? AgentVersion { get; init; }

    /// <summary>The operating system.</summary>
    [JsonPropertyName("os")]
    public string? Os { get; init; }

    /// <summary>The kind of device, such as <c>desktop</c> or <c>mobile</c>. See <see cref="DeviceKinds"/>.</summary>
    [JsonPropertyName("device_kind")]
    public string? DeviceKind { get; init; }

    /// <summary>The kind of visitor, such as <c>human</c> or <c>ai_bot</c>. See <see cref="VisitorKinds"/>.</summary>
    [JsonPropertyName("visitor_kind")]
    public string? VisitorKind { get; init; }

    /// <summary>
    /// The AI agent behind the event, present only when
    /// <see cref="VisitorKind"/> is <see cref="VisitorKinds.AiBot"/> and
    /// <see langword="null"/> otherwise; see <see cref="AiAgent.Verification"/>
    /// for whether its name was confirmed.
    /// </summary>
    [JsonPropertyName("ai")]
    public AiAgent? Ai { get; init; }

    /// <summary>
    /// The suspect score, or <see langword="null"/> when the request was not
    /// scored. Never read <see langword="null"/> as 0; see
    /// <see cref="IsScored"/>.
    /// </summary>
    [JsonPropertyName("suspect_score")]
    public int? SuspectScore { get; init; }

    /// <summary>
    /// <c>low</c>, <c>medium</c> or <c>high</c> (see <see cref="SuspectLevels"/>).
    /// Absent when not scored.
    /// </summary>
    [JsonPropertyName("suspect_level")]
    public string? SuspectLevel { get; init; }

    /// <summary>
    /// The signals behind the score, one per signal. Never null; an event
    /// about which nothing fired carries an empty list.
    /// </summary>
    [JsonPropertyName("triggers")]
    public IReadOnlyList<EventTrigger> Triggers
    {
        get => _triggers ?? Array.Empty<EventTrigger>();
        init => _triggers = Json.WithoutNulls(value);
    }

    /// <summary>
    /// What each signal group concluded on this event, or
    /// <see langword="null"/> when the event was not scored or the server did
    /// not send it.
    /// </summary>
    [JsonPropertyName("checks")]
    public Checks? Checks { get; init; }

    /// <summary>
    /// When this visitor was first and last seen in the project, or
    /// <see langword="null"/> when unknown.
    /// </summary>
    [JsonPropertyName("visitor")]
    public VisitorTimes? Visitor { get; init; }

    /// <summary>
    /// Identification counts for this visitor and this address over three
    /// trailing windows, or <see langword="null"/> when unknown.
    /// </summary>
    [JsonPropertyName("velocity")]
    public Velocity? Velocity { get; init; }

    /// <summary>Whether the full submission was archived.</summary>
    [JsonPropertyName("has_document")]
    public bool HasDocument { get; init; }

    /// <summary>
    /// An allow-listed view of the archived submission: schema, request id,
    /// time, SDK platform and version, IP network, IP classification (network,
    /// city-level location, detections), risk, attestation and velocity. It
    /// carries no raw signals, user agent or address. Present when
    /// <see cref="HasDocument"/> is true and the archive could be read. Its
    /// contents are deliberately opaque, not a public contract.
    /// <see cref="AttestationStates"/>, <see cref="AttestationStatuses"/> and
    /// <see cref="AttestSkippedReasons"/> name the values of
    /// <c>attestation.state</c>, <c>attestation.status</c> and
    /// <c>attestation.attest_skipped</c>.
    /// </summary>
    [JsonPropertyName("document")]
    public JsonElement? Document { get; init; }

    /// <summary>
    /// The response body exactly as it arrived, so a field the API adds after
    /// this SDK was released is reachable without an upgrade.
    /// </summary>
    [JsonIgnore]
    public JsonElement Raw { get; internal set; }

    /// <summary>
    /// Whether the API assigned this event a suspect score.
    /// </summary>
    /// <remarks>
    /// Prefer it to a null check: it states the question being asked.
    /// </remarks>
    [JsonIgnore]
    public bool IsScored => SuspectScore.HasValue;

    /// <summary>
    /// Reads the suspect score, reporting whether the event was scored at all.
    /// </summary>
    /// <param name="score">The score, when there is one.</param>
    /// <returns><see langword="true"/> when the event was scored.</returns>
    public bool TryGetScore(out int score)
    {
        score = SuspectScore.GetValueOrDefault();
        return SuspectScore.HasValue;
    }

    /// <inheritdoc/>
    public override string ToString() =>
        "Event[requestId=" + RequestId + ", visitorId=" + VisitorId + "]";
}

/// <summary>One page of events, newest first.</summary>
public sealed class EventPage
{
    private readonly IReadOnlyList<Event>? _rows;

    /// <summary>The events on this page. Never null; possibly empty.</summary>
    [JsonPropertyName("rows")]
    public IReadOnlyList<Event> Rows
    {
        get => _rows ?? Array.Empty<Event>();
        init => _rows = Json.WithoutNulls(value);
    }

    /// <summary>The one-based page number returned.</summary>
    [JsonPropertyName("page")]
    public int Page { get; init; }

    /// <summary>Rows per page the server applied.</summary>
    [JsonPropertyName("page_size")]
    public int PageSize { get; init; }

    /// <summary>The response body exactly as it arrived.</summary>
    [JsonIgnore]
    public JsonElement Raw { get; internal set; }

    /// <inheritdoc/>
    [SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Diagnostic text, not a formatted value a caller parses.")]
    public override string ToString() =>
        "EventPage[page=" + Page + ", pageSize=" + PageSize + ", rows=" + Rows.Count + "]";
}
