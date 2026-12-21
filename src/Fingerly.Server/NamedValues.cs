namespace Fingerly;

// The closed string sets the API sends, as constants. The properties on the
// models stay strings, so a value the server adds after this SDK was released
// still deserializes; these are only names for the values known today. They
// are const rather than a wrapper type, so they work as switch labels and add
// nothing to the source-generated JSON context.

/// <summary>
/// The <see cref="EventRisk.Level"/> bands, as the exact strings the API
/// sends. Also what <see cref="EventListOptions.Level"/> accepts.
/// </summary>
/// <remarks>
/// <code>
/// if (ev.Risk?.Level == SuspectLevels.High) return "review";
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

/// <summary>
/// The <see cref="EventSignalGroup.Confidence"/> and
/// <see cref="EventFiredSignal.Confidence"/> values, as the exact strings the
/// API sends, lowest first.
/// </summary>
public static class Confidences
{
    /// <summary>Low confidence.</summary>
    public const string Low = "low";

    /// <summary>Medium confidence.</summary>
    public const string Medium = "medium";

    /// <summary>High confidence.</summary>
    public const string High = "high";
}

/// <summary>The <see cref="EventSignalGroup.Result"/> values, as the exact strings the API sends.</summary>
/// <remarks>
/// <code>
/// if (ev.Signals?.Vpn?.Result == CheckResults.Found) return "review";
/// </code>
/// </remarks>
public static class CheckResults
{
    /// <summary>The group was checked and found.</summary>
    public const string Found = "found";

    /// <summary>The group was checked and not found. It does not prove the thing absent.</summary>
    public const string NotFound = "not_found";

    /// <summary>The group was not checked on this event; <see cref="EventSignalGroup.Reason"/> says why.</summary>
    public const string NotChecked = "not_checked";
}

/// <summary>
/// The <see cref="EventSignalGroup.Reason"/> values known today, as the exact
/// strings the API sends.
/// </summary>
/// <remarks>
/// The server can add reasons, so <see cref="EventSignalGroup.Reason"/> stays a string:
/// keep a default branch for values not listed here.
/// </remarks>
public static class CheckReasons
{
    /// <summary>The group needs the visitor's request history, and none could be read for this event.</summary>
    public const string NoHistory = "no_history";

    /// <summary>The group needs a learned baseline, and the project's baseline is not active yet.</summary>
    public const string Learning = "learning";

    /// <summary>The evidence the group needs is not in this event's report.</summary>
    public const string NotInReport = "not_in_report";

    /// <summary>Fingerly does not run the group on this platform yet.</summary>
    public const string NotSupported = "not_supported";
}

/// <summary>
/// The server's verdict on a native event's hardware evidence, as the exact
/// strings of <c>attestation.state</c> in <see cref="EventRead.Document"/>.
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
/// <c>attestation.status</c> in <see cref="EventRead.Document"/>.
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
/// <c>attestation.attest_skipped</c> in <see cref="EventRead.Document"/>. The app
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
///         Review(webhook.Event!);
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

/// <summary>The <see cref="EventObject.State"/> values, as the exact strings the API sends.</summary>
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

    /// <summary>The address could not be looked up; <see cref="EventObject.StateReason"/> says why.</summary>
    public const string Unavailable = "unavailable";
}

/// <summary>
/// The <see cref="EventObject.StateReason"/> values, as the exact strings the
/// API sends: why an event is <see cref="EventStates.Unavailable"/>. The API
/// can add values, so keep a default branch.
/// </summary>
public static class StateReasons
{
    /// <summary>The server has no IP database configured.</summary>
    public const string NoIpDatabase = "no-ip-database";

    /// <summary>The request's address could not be used.</summary>
    public const string ClientAddressUnusable = "client-address-unusable";

    /// <summary>The IP database was not loaded when the request arrived.</summary>
    public const string IpDatabaseNotLoaded = "ip-database-not-loaded";

    /// <summary>The IP database's record for the address could not be read.</summary>
    public const string IpDatabaseRecordUnreadable = "ip-database-record-unreadable";

    /// <summary>The server had no address lookup configured.</summary>
    public const string NoEnricherConfigured = "no-enricher-configured";

    /// <summary>Any other reason.</summary>
    public const string Unknown = "unknown";
}

/// <summary>The <see cref="EventObject.Environment"/> values, as the exact strings the API sends.</summary>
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
/// The <see cref="EventDevice.Platform"/> scoring profiles, as the exact
/// strings the API sends. <see cref="EventSdk.Platform"/> is the SDK that sent
/// the report and is not one of these.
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
/// The <see cref="EventNetwork.Anonymity"/> values, as the exact strings the
/// API sends. <see cref="None"/> is an ordinary address.
/// </summary>
public static class AnonymityNetworks
{
    /// <summary>An ordinary address, on no anonymizing network.</summary>
    public const string None = "none";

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

/// <summary>The <see cref="EventDevice.Kind"/> values, as the exact strings the API sends.</summary>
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

/// <summary>
/// The <see cref="EventVisitor.Kind"/> and <see cref="AgentAnswer.VisitorKind"/>
/// values, as the exact strings the API sends.
/// </summary>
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
/// The <see cref="EventAi.Id"/> and <see cref="AiAgent.Id"/> values, as the
/// exact strings the API sends.
/// Also what <see cref="EventListOptions.AiAgent"/> accepts. The API can add
/// values, so keep a default branch.
/// </summary>
/// <remarks>
/// <para>
/// Compare these, never <see cref="EventAi.Name"/>, which is display text and
/// follows the operator's spelling. An identifier never changes once
/// published.
/// </para>
/// <para>
/// An identifier names the agent's claim, not a verified identity, so a
/// decision to let an agent in also checks that
/// <see cref="EventAiVerification.Result"/> is
/// <see cref="AiVerificationResults.Pass"/>:
/// </para>
/// <code>
/// if (ev.Visitor.Ai?.Id == AiAgentIds.ChatgptAgent
///     &amp;&amp; ev.Visitor.Ai.Verification.Result == AiVerificationResults.Pass)
/// {
///     // OpenAI's agent, verified
/// }
/// </code>
/// </remarks>
public static class AiAgentIds
{
    /// <summary>GPTBot, from OpenAI, collecting content to train models.</summary>
    public const string Gptbot = "gptbot";

    /// <summary>OAI-SearchBot, from OpenAI, indexing for an AI answer or search product.</summary>
    public const string OaiSearchbot = "oai-searchbot";

    /// <summary>ChatGPT-User, from OpenAI, reading a page a person asked an assistant to read.</summary>
    public const string ChatgptUser = "chatgpt-user";

    /// <summary>ChatGPT agent, from OpenAI, driving a browser on a person's behalf.</summary>
    public const string ChatgptAgent = "chatgpt-agent";

    /// <summary>Claude-Agent, from Anthropic, driving a browser on a person's behalf.</summary>
    public const string ClaudeAgent = "claude-agent";

    /// <summary>Claude-User, from Anthropic, reading a page a person asked an assistant to read.</summary>
    public const string ClaudeUser = "claude-user";

    /// <summary>Claude-SearchBot, from Anthropic, indexing for an AI answer or search product.</summary>
    public const string ClaudeSearchbot = "claude-searchbot";

    /// <summary>ClaudeBot, from Anthropic, collecting content to train models.</summary>
    public const string Claudebot = "claudebot";

    /// <summary>Claude-Web, from Anthropic, collecting content to train models.</summary>
    public const string ClaudeWeb = "claude-web";

    /// <summary>Anthropic-AI, from Anthropic, collecting content to train models.</summary>
    public const string AnthropicAi = "anthropic-ai";

    /// <summary>Google-Agent, from Google, driving a browser on a person's behalf.</summary>
    public const string GoogleAgent = "google-agent";

    /// <summary>Google-NotebookLM, from Google, reading a page a person asked an assistant to read.</summary>
    public const string GoogleNotebooklm = "google-notebooklm";

    /// <summary>Gemini-Deep-Research, from Google, reading a page a person asked an assistant to read.</summary>
    public const string GeminiDeepResearch = "gemini-deep-research";

    /// <summary>Google-CloudVertexBot, from Google, indexing for an AI answer or search product.</summary>
    public const string GoogleCloudvertexbot = "google-cloudvertexbot";

    /// <summary>Perplexity-User, from Perplexity, reading a page a person asked an assistant to read.</summary>
    public const string PerplexityUser = "perplexity-user";

    /// <summary>PerplexityBot, from Perplexity, indexing for an AI answer or search product.</summary>
    public const string Perplexitybot = "perplexitybot";

    /// <summary>Meta-ExternalFetcher, from Meta, reading a page a person asked an assistant to read.</summary>
    public const string MetaExternalfetcher = "meta-externalfetcher";

    /// <summary>Meta-ExternalAgent, from Meta, collecting content to train models.</summary>
    public const string MetaExternalagent = "meta-externalagent";

    /// <summary>Meta-WebIndexer, from Meta, indexing for an AI answer or search product.</summary>
    public const string MetaWebindexer = "meta-webindexer";

    /// <summary>Amzn-User, from Amazon, reading a page a person asked an assistant to read.</summary>
    public const string AmznUser = "amzn-user";

    /// <summary>Amzn-SearchBot, from Amazon, indexing for an AI answer or search product.</summary>
    public const string AmznSearchbot = "amzn-searchbot";

    /// <summary>Amazonbot, from Amazon, collecting content to train models.</summary>
    public const string Amazonbot = "amazonbot";

    /// <summary>MistralAI-User, from Mistral AI, reading a page a person asked an assistant to read.</summary>
    public const string MistralaiUser = "mistralai-user";

    /// <summary>DuckAssistBot, from DuckDuckGo, indexing for an AI answer or search product.</summary>
    public const string Duckassistbot = "duckassistbot";

    /// <summary>Bytespider, from ByteDance, collecting content to train models.</summary>
    public const string Bytespider = "bytespider";

    /// <summary>CCBot, from Common Crawl, collecting content to train models.</summary>
    public const string Ccbot = "ccbot";

    /// <summary>YouBot, from You.com, indexing for an AI answer or search product.</summary>
    public const string Youbot = "youbot";

    /// <summary>Diffbot, from Diffbot, collecting content to train models.</summary>
    public const string Diffbot = "diffbot";

    /// <summary>Cohere-AI, from Cohere, collecting content to train models.</summary>
    public const string CohereAi = "cohere-ai";

    /// <summary>Timpibot, from Timpi, collecting content to train models.</summary>
    public const string Timpibot = "timpibot";

    /// <summary>Omgili, from Webz.io, collecting content to train models.</summary>
    public const string Omgili = "omgili";

    /// <summary>ImagesiftBot, from ImageSift, collecting content to train models.</summary>
    public const string Imagesiftbot = "imagesiftbot";

    /// <summary>AI2Bot, from the Allen Institute for AI, collecting content to train models.</summary>
    public const string Ai2bot = "ai2bot";

    /// <summary>
    /// Browserbase, a cloud browser platform driving a browser on a person's
    /// behalf. It names the platform, not the agent that drives it.
    /// </summary>
    public const string Browserbase = "browserbase";

    /// <summary>
    /// Anchor Browser, a cloud browser platform driving a browser on a
    /// person's behalf. It names the platform, not the agent that drives it.
    /// </summary>
    public const string AnchorBrowser = "anchor-browser";
}

/// <summary>
/// The <see cref="EventAi.Provider"/> and <see cref="AiAgent.Provider"/> values, the companies that operate the
/// agents in <see cref="AiAgentIds"/>, as the exact strings the API sends.
/// Also what <see cref="EventListOptions.AiProvider"/> accepts. The API can
/// add values, so keep a default branch.
/// </summary>
/// <remarks>
/// Compare these, never <see cref="EventAi.ProviderName"/>, which is display
/// text.
/// <code>
/// bool licensed = ev.Visitor.Ai?.Provider is AiProviders.Openai or AiProviders.Anthropic;
/// </code>
/// </remarks>
public static class AiProviders
{
    /// <summary>OpenAI.</summary>
    public const string Openai = "openai";

    /// <summary>Anthropic.</summary>
    public const string Anthropic = "anthropic";

    /// <summary>Google.</summary>
    public const string Google = "google";

    /// <summary>Perplexity.</summary>
    public const string Perplexity = "perplexity";

    /// <summary>Meta.</summary>
    public const string Meta = "meta";

    /// <summary>Amazon.</summary>
    public const string Amazon = "amazon";

    /// <summary>Mistral AI.</summary>
    public const string MistralAi = "mistral-ai";

    /// <summary>DuckDuckGo.</summary>
    public const string Duckduckgo = "duckduckgo";

    /// <summary>ByteDance.</summary>
    public const string Bytedance = "bytedance";

    /// <summary>Common Crawl.</summary>
    public const string CommonCrawl = "common-crawl";

    /// <summary>You.com.</summary>
    public const string YouCom = "you-com";

    /// <summary>Diffbot.</summary>
    public const string Diffbot = "diffbot";

    /// <summary>Cohere.</summary>
    public const string Cohere = "cohere";

    /// <summary>Timpi.</summary>
    public const string Timpi = "timpi";

    /// <summary>Webz.io.</summary>
    public const string WebzIo = "webz-io";

    /// <summary>ImageSift.</summary>
    public const string Imagesift = "imagesift";

    /// <summary>The Allen Institute for AI.</summary>
    public const string AllenInstituteForAi = "allen-institute-for-ai";

    /// <summary>Browserbase.</summary>
    public const string Browserbase = "browserbase";

    /// <summary>Anchor Browser.</summary>
    public const string AnchorBrowser = "anchor-browser";
}

/// <summary>
/// The <see cref="EventAi.Purpose"/> and <see cref="AiAgent.Purpose"/> values, as the exact strings the API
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
/// The <see cref="EventAi.Runtime"/> and <see cref="AiAgent.Runtime"/> values, as the exact strings the API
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
/// The <see cref="EventAiVerification.Method"/> and <see cref="AiVerification.Method"/> values, as the exact strings the
/// API sends. The API can add values, so keep a default branch.
/// </summary>
public static class AiVerificationMethods
{
    /// <summary>The <c>signature</c> check confirmed it.</summary>
    public const string Signature = "signature";

    /// <summary>The <c>ip_list</c> check confirmed it.</summary>
    public const string IpList = "ip_list";

    /// <summary>The <c>reverse_dns</c> check confirmed it.</summary>
    public const string ReverseDns = "reverse_dns";

    /// <summary>It could not be confirmed.</summary>
    public const string None = "none";
}

/// <summary>
/// The <see cref="EventAiVerification.Result"/> and <see cref="AiVerification.Result"/> values, as the exact strings the
/// API sends. The API can add values, so keep a default branch.
/// </summary>
public static class AiVerificationResults
{
    /// <summary>Confirmed to come from the operator it names.</summary>
    public const string Pass = "pass";

    /// <summary>The name is borrowed: the request did not come from that operator.</summary>
    public const string Fail = "fail";

    /// <summary>It could not be confirmed; the name is only the client's claim.</summary>
    public const string NotAttempted = "not_attempted";
}

/// <summary>
/// The browsers <see cref="EventDeviceAgent.Name"/> can name. That field also names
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
/// The operating systems <see cref="EventDevice.Os"/> can name, without a release.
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
/// The SDKs <see cref="EventSdk.Platform"/> can name. It is finer than the
/// scoring profile in <see cref="EventDevice.Platform"/>: a Flutter app on iOS
/// is scored as iOS.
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
/// Why identify requests were refused: <see cref="Refusal.Reason"/>, the
/// <c>reason</c> of an <c>identification.refused</c> webhook.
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
