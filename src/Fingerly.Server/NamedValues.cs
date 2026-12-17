namespace Fingerly;

// The closed string sets the API sends, as constants. The properties on the
// models stay strings, so a value the server adds after this SDK was released
// still deserializes; these are only names for the values known today. They
// are const rather than a wrapper type, so they work as switch labels and add
// nothing to the source-generated JSON context.

/// <summary>
/// The <see cref="Event.SuspectLevel"/> bands, as the exact strings the API
/// sends. Also what <see cref="EventListOptions.Level"/> accepts.
/// </summary>
/// <remarks>
/// <code>
/// if (ev.SuspectLevel == SuspectLevels.High) return "review";
/// </code>
/// </remarks>
public static class SuspectLevels
{
    /// <summary>The lowest band.</summary>
    public const string Low = "low";

    /// <summary>The middle band.</summary>
    public const string Medium = "medium";

    /// <summary>The highest band.</summary>
    public const string High = "high";
}

/// <summary>The <see cref="EventTrigger.Confidence"/> values, as the exact strings the API sends.</summary>
public static class Confidences
{
    /// <summary>Low confidence.</summary>
    public const string Low = "low";

    /// <summary>Medium confidence.</summary>
    public const string Medium = "medium";

    /// <summary>High confidence.</summary>
    public const string High = "high";
}

/// <summary>
/// The server's verdict on a native event's hardware evidence, as the exact
/// strings of <c>attestation.state</c> in <see cref="Event.Document"/>.
/// </summary>
public static class AttestationStates
{
    /// <summary>The hardware evidence verified.</summary>
    public const string Attested = "attested";

    /// <summary>No evidence that could be proven was offered.</summary>
    public const string NotAttested = "not_attested";

    /// <summary>The evidence failed verification.</summary>
    public const string Failed = "failed";
}

/// <summary>
/// The detail behind <see cref="AttestationStates"/>, as the exact strings of
/// <c>attestation.status</c> in <see cref="Event.Document"/>.
/// </summary>
public static class AttestationStatuses
{
    /// <summary>The evidence verified.</summary>
    public const string Verified = "verified";

    /// <summary>The evidence could not be checked either way.</summary>
    public const string Indeterminate = "indeterminate";

    /// <summary>The evidence was rejected.</summary>
    public const string Invalid = "invalid";

    /// <summary>The report carried no evidence.</summary>
    public const string Absent = "absent";

    /// <summary>The key has nothing configured to verify the evidence against.</summary>
    public const string Unconfigured = "unconfigured";
}

/// <summary>
/// Why a native SDK sent no attestation, as the exact strings of
/// <c>attestation.attest_skipped</c> in <see cref="Event.Document"/>. The app
/// reports it about itself; it is diagnostic only and never changes the score.
/// </summary>
public static class AttestSkippedReasons
{
    /// <summary>
    /// The challenge offered no attestation: on iOS the SDK key has no Apple app ID for
    /// App Attest, on Android the app's transport returned no challenge offer.
    /// </summary>
    public const string NotOffered = "not_offered";

    /// <summary>
    /// The device cannot make an attested key: App Attest is not supported on the iOS
    /// device, or Android is older than 7.0 (API 24).
    /// </summary>
    public const string Unsupported = "unsupported";

    /// <summary>
    /// No usable challenge ticket: the challenge request failed, or on Android the ticket
    /// it returned was malformed.
    /// </summary>
    public const string ChallengeUnavailable = "challenge_unavailable";

    /// <summary>
    /// The platform key store failed to create, attest or sign with the key, or on Android
    /// the stored key record could not be read.
    /// </summary>
    public const string KeyError = "key_error";

    /// <summary>
    /// Attestation did not finish in time: a key store call ran past its budget, or another
    /// identification held the attestation step too long.
    /// </summary>
    public const string Timeout = "timeout";

    /// <summary>
    /// The server rejected a new key from this install (on iOS, also when it asked for a
    /// replacement), and the SDK is waiting out a backoff before it registers another.
    /// </summary>
    public const string Backoff = "backoff";

    /// <summary>
    /// The report has no usable install ID, or on iOS the stored key record could not be
    /// read or saved.
    /// </summary>
    public const string InstallUnavailable = "install_unavailable";
}

/// <summary>
/// The <see cref="WebhookEvent.Type"/> values, as the exact strings the API sends.
/// </summary>
/// <remarks>
/// <code>
/// switch (webhook.Type)
/// {
///     case WebhookEventTypes.VisitorSuspect:
///         Review(webhook.Data);
///         break;
///     default:
///         break; // a type added later
/// }
/// </code>
/// </remarks>
public static class WebhookEventTypes
{
    /// <summary>An identification finished.</summary>
    public const string IdentificationCompleted = "identification.completed";

    /// <summary>An identification request was refused.</summary>
    public const string IdentificationRefused = "identification.refused";

    /// <summary>A visitor scored as suspect.</summary>
    public const string VisitorSuspect = "visitor.suspect";

    /// <summary>The organization's billing status changed.</summary>
    public const string BillingStatusChanged = "billing.status_changed";

    /// <summary>A day's usage was settled.</summary>
    public const string UsageDailySettled = "usage.daily_settled";

    /// <summary>A test delivery sent on request to one endpoint. Nobody subscribes to it.</summary>
    public const string WebhookTest = "webhook.test";
}

/// <summary>The <see cref="WebhookEvent.Environment"/> values, as the exact strings the API sends.</summary>
public static class WebhookEnvironments
{
    /// <summary>Sent for production traffic.</summary>
    public const string Live = "live";

    /// <summary>Sent for staging and development traffic.</summary>
    public const string Test = "test";
}

/// <summary>The <see cref="Event.State"/> values, as the exact strings the API sends.</summary>
/// <remarks>
/// A stored event is <see cref="Enriched"/> or <see cref="Unavailable"/>. An
/// event still being recorded is not returned as a row: the read throws a
/// <see cref="FingerlyApiException"/> whose
/// <see cref="FingerlyApiException.IsPending"/> is true.
/// </remarks>
public static class EventStates
{
    /// <summary>Accepted and not yet recorded.</summary>
    public const string Pending = "pending";

    /// <summary>The submission was enriched and stored.</summary>
    public const string Enriched = "enriched";

    /// <summary>Enrichment produced nothing; <see cref="Event.Reason"/> says why.</summary>
    public const string Unavailable = "unavailable";
}

/// <summary>The <see cref="Event.Environment"/> values, as the exact strings the API sends.</summary>
public static class Environments
{
    /// <summary>Production.</summary>
    public const string Production = "production";

    /// <summary>Staging.</summary>
    public const string Staging = "staging";

    /// <summary>Development.</summary>
    public const string Development = "development";
}

/// <summary>
/// The <see cref="Event.Platform"/> scoring profiles, as the exact strings the
/// API sends. <see cref="Event.SdkPlatform"/> is what the SDK called itself and
/// is not one of these.
/// </summary>
public static class Platforms
{
    /// <summary>Browsers.</summary>
    public const string Web = "web";

    /// <summary>Android apps.</summary>
    public const string Android = "android";

    /// <summary>iOS apps.</summary>
    public const string Ios = "ios";
}

/// <summary>
/// The <see cref="Event.AnonymityNetwork"/> values, as the exact strings the
/// API sends. The property is absent on an ordinary connection.
/// </summary>
public static class AnonymityNetworks
{
    /// <summary>A Tor exit node.</summary>
    public const string Tor = "tor";

    /// <summary>A privacy relay such as Apple's Private Relay.</summary>
    public const string Relay = "relay";

    /// <summary>A reported VPN endpoint.</summary>
    public const string Vpn = "vpn";

    /// <summary>A proxy.</summary>
    public const string Proxy = "proxy";

    /// <summary>A hosting or datacenter network.</summary>
    public const string Hosting = "hosting";
}

/// <summary>The <see cref="Event.DeviceKind"/> values, as the exact strings the API sends.</summary>
public static class DeviceKinds
{
    /// <summary>A desktop or laptop.</summary>
    public const string Desktop = "desktop";

    /// <summary>A phone.</summary>
    public const string Mobile = "mobile";

    /// <summary>A tablet.</summary>
    public const string Tablet = "tablet";

    /// <summary>A client with no device at all.</summary>
    public const string Server = "server";
}

/// <summary>The <see cref="Event.VisitorKind"/> values, as the exact strings the API sends.</summary>
public static class VisitorKinds
{
    /// <summary>A browser or an app.</summary>
    public const string Human = "human";

    /// <summary>A named agent collecting or answering on your content.</summary>
    public const string AiBot = "ai_bot";

    /// <summary>A driver, headless browser or scripted client.</summary>
    public const string Automation = "automation";

    /// <summary>A named search engine's crawler.</summary>
    public const string SearchCrawler = "search_crawler";

    /// <summary>
    /// Only in an agent sightings answer: a request the server could not use;
    /// ttl 0, never remembered.
    /// </summary>
    public const string Unknown = "unknown";
}

/// <summary>
/// The <see cref="AiAgent.Purpose"/> values, as the exact strings the API
/// sends. The API can add values, so keep a default branch.
/// </summary>
public static class AiPurposes
{
    /// <summary>Collecting content to train models.</summary>
    public const string Training = "training";

    /// <summary>Indexing for an AI answer or search product.</summary>
    public const string Search = "search";

    /// <summary>Reading a page a person asked an assistant to read.</summary>
    public const string UserFetch = "user_fetch";

    /// <summary>Driving a browser on a person's behalf.</summary>
    public const string Agent = "agent";
}

/// <summary>
/// The <see cref="AiAgent.Runtime"/> values, as the exact strings the API
/// sends. The API can add values, so keep a default branch.
/// </summary>
public static class AiRuntimes
{
    /// <summary>The operator's own infrastructure.</summary>
    public const string ProviderCloud = "provider_cloud";

    /// <summary>A third party's cloud browser.</summary>
    public const string HostedBrowser = "hosted_browser";

    /// <summary>A person's own browser.</summary>
    public const string UserDevice = "user_device";
}

/// <summary>
/// The <see cref="AiVerification.Method"/> values, as the exact strings the
/// API sends. The API can add values, so keep a default branch.
/// </summary>
public static class AiVerificationMethods
{
    /// <summary>A signed request.</summary>
    public const string Signature = "signature";

    /// <summary>The operator's published address ranges.</summary>
    public const string IpList = "ip_list";

    /// <summary>A reverse lookup confirmed forward.</summary>
    public const string ReverseDns = "reverse_dns";

    /// <summary>No check was made.</summary>
    public const string None = "none";
}

/// <summary>
/// The <see cref="AiVerification.Result"/> values, as the exact strings the
/// API sends. The API can add values, so keep a default branch.
/// </summary>
public static class AiVerificationResults
{
    /// <summary>The claim held.</summary>
    public const string Pass = "pass";

    /// <summary>The claim was checked and did not hold.</summary>
    public const string Fail = "fail";

    /// <summary>No check was made.</summary>
    public const string NotAttempted = "not_attempted";
}

/// <summary>
/// The browsers <see cref="Event.Agent"/> can name. That field also names
/// apps, crawlers, AI agents and tools, so it is not a closed set: compare
/// with these and let any other value through.
/// </summary>
public static class Browsers
{
    /// <summary>Brave.</summary>
    public const string Brave = "Brave";

    /// <summary>Chrome, and a browser that names itself nowhere, such as Vivaldi by default.</summary>
    public const string Chrome = "Chrome";

    /// <summary>DuckDuckGo.</summary>
    public const string DuckDuckGo = "DuckDuckGo";

    /// <summary>Edge.</summary>
    public const string Edge = "Edge";

    /// <summary>Firefox, and Tor Browser on Android, which presents itself as Firefox.</summary>
    public const string Firefox = "Firefox";

    /// <summary>Opera.</summary>
    public const string Opera = "Opera";

    /// <summary>Safari.</summary>
    public const string Safari = "Safari";

    /// <summary>Samsung Internet.</summary>
    public const string SamsungInternet = "Samsung Internet";

    /// <summary>Tor Browser. Its version is that of the Firefox it is built on.</summary>
    public const string TorBrowser = "Tor Browser";

    /// <summary>Vivaldi, when its user lets it name itself.</summary>
    public const string Vivaldi = "Vivaldi";

    /// <summary>Yandex Browser.</summary>
    public const string YandexBrowser = "Yandex Browser";
}

/// <summary>
/// The operating systems <see cref="Event.Os"/> can name, without a release.
/// </summary>
public static class OperatingSystems
{
    /// <summary>Android.</summary>
    public const string Android = "Android";

    /// <summary>ChromeOS.</summary>
    public const string ChromeOs = "ChromeOS";

    /// <summary>iOS and iPadOS.</summary>
    public const string Ios = "iOS";

    /// <summary>Linux.</summary>
    public const string Linux = "Linux";

    /// <summary>macOS. An iPad asking for desktop sites also says macOS.</summary>
    public const string MacOs = "macOS";

    /// <summary>Windows.</summary>
    public const string Windows = "Windows";
}

/// <summary>
/// The SDKs <see cref="Event.SdkPlatform"/> can name. It is finer than the
/// scoring profile in <see cref="Event.Platform"/>: a Flutter app on iOS is
/// scored as iOS.
/// </summary>
public static class SdkPlatforms
{
    /// <summary>The browser SDK, and the framework packages built on it.</summary>
    public const string Web = "web";

    /// <summary>The iOS SDK.</summary>
    public const string Ios = "ios";

    /// <summary>The Android SDK.</summary>
    public const string Android = "android";

    /// <summary>React Native on iOS.</summary>
    public const string ReactNativeIos = "react-native-ios";

    /// <summary>React Native on Android.</summary>
    public const string ReactNativeAndroid = "react-native-android";

    /// <summary>Flutter on iOS.</summary>
    public const string FlutterIos = "flutter-ios";

    /// <summary>Flutter on Android.</summary>
    public const string FlutterAndroid = "flutter-android";

    /// <summary>Lynx on iOS.</summary>
    public const string LynxIos = "lynx-ios";

    /// <summary>Lynx on Android.</summary>
    public const string LynxAndroid = "lynx-android";
}

/// <summary>
/// Which risk profile scored an event: the <c>source</c> of an archived
/// document's <c>risk</c>.
/// </summary>
public static class RiskSources
{
    /// <summary>The SDK key's own profile.</summary>
    public const string Key = "key";

    /// <summary>The organization's profile.</summary>
    public const string Organization = "organization";

    /// <summary>The weights the platform ships with.</summary>
    public const string Default = "default";
}

/// <summary>
/// Why identify requests were refused: the <c>reason</c> of an
/// <c>identification.refused</c> webhook.
/// </summary>
public static class RefusalReasons
{
    /// <summary>The key has expired.</summary>
    public const string ExpiredKey = "expired_key";

    /// <summary>The key was revoked.</summary>
    public const string RevokedKey = "revoked_key";

    /// <summary>The site is not among the key's allowed origins.</summary>
    public const string OriginNotAllowed = "origin_not_allowed";

    /// <summary>A secret key was sent from a mobile app.</summary>
    public const string SecretKeyInApp = "secret_key_in_app";

    /// <summary>The production key names no app for the platform.</summary>
    public const string AppNotConfigured = "app_not_configured";

    /// <summary>The app is not among the key's allowed apps.</summary>
    public const string AppNotAllowed = "app_not_allowed";

    /// <summary>The organization is suspended or closed.</summary>
    public const string OrganizationSuspended = "organization_suspended";

    /// <summary>Billing is blocked.</summary>
    public const string BillingBlocked = "billing_blocked";

    /// <summary>The organization is out of credit.</summary>
    public const string NoCredit = "no_credit";

    /// <summary>A rate limit was exceeded; <c>scope</c> says which.</summary>
    public const string RateLimited = "rate_limited";
}

/// <summary>
/// Which limit refused a request: <see
/// cref="FingerlyApiException.RateLimitScope"/>, and the <c>scope</c> of an
/// <c>identification.refused</c> webhook for <c>rate_limited</c>.
/// </summary>
public static class RateLimitScopes
{
    /// <summary>The key's own limit.</summary>
    public const string Key = "key";

    /// <summary>The organization's limit.</summary>
    public const string Organization = "organization";

    /// <summary>The organization's limit on staging and development traffic together.</summary>
    public const string OrganizationNonproduction = "organization_nonproduction";

    /// <summary>The share of the organization's limit that is kept for production.</summary>
    public const string OrganizationReserve = "organization_reserve";

    /// <summary>The project's share of the organization's limit.</summary>
    public const string ProjectShare = "project_share";

    /// <summary>One visitor address sending too fast with a public key.</summary>
    public const string Address = "address";

    /// <summary>The organization's daily allowance, renewed at the next UTC day. Only agent sightings have one.</summary>
    public const string Daily = "daily";
}

/// <summary>
/// An organization's billing status: <c>previous_status</c> and
/// <c>current_status</c> of a <c>billing.status_changed</c> webhook.
/// </summary>
public static class BillingStatuses
{
    /// <summary>No payment method on file. Traffic is paid from credit.</summary>
    public const string Free = "free";

    /// <summary>A payment method is on file.</summary>
    public const string Active = "active";

    /// <summary>A payment failed. Traffic is still accepted.</summary>
    public const string PastDue = "past_due";

    /// <summary>Identify requests are refused.</summary>
    public const string Blocked = "blocked";
}
