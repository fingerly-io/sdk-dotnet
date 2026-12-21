namespace Fingerly;

/// <summary>
/// The signal identifiers Fingerly reports, as the exact strings the API sends.
/// </summary>
/// <remarks>
/// <para>
/// Two kinds of identifier share this vocabulary: signal groups, such as
/// <see cref="Vpn"/>, and the signals scored under them, such as
/// <see cref="VpnPublic"/>. The keys of <see cref="EventSignals"/> are groups,
/// and <see cref="EventFiredSignal.Signal"/> names a signal that counted in
/// one. Many groups have a single signal of the same name, such as
/// <see cref="Tor"/> or <see cref="DeviceFarm"/>.
/// </para>
/// <para>
/// The properties stay plain strings, so a signal the server adds after this
/// SDK was released reads normally. These are <see langword="const"/>, so they
/// work as <see langword="switch"/> labels; keep a default branch for values
/// not listed here.
/// </para>
/// <code>
/// bool relayed = ev.Signals?.Vpn?.Fired.Any(f => f.Signal == Signals.VpnRelay) == true;
/// </code>
/// </remarks>
public static class Signals
{
    /// <summary>Group and signal: a Tor exit node.</summary>
    public const string Tor = "tor";

    /// <summary>Group: a declared datacenter proxy or an unexplained datacenter address.</summary>
    public const string DatacenterProxy = "datacenter_proxy";

    /// <summary>Signal: a datacenter proxy, an address that looks like a proxy and lives where servers do.</summary>
    public const string Proxy = "proxy";

    /// <summary>Signal: an address that lives where servers do, with no proxy or VPN claim attached.</summary>
    public const string DatacenterIp = "datacenter_ip";

    /// <summary>Group and signal: a proxy on a consumer connection.</summary>
    public const string ResidentialProxy = "residential_proxy";

    /// <summary>Signal: a residential proxy at low confidence, in confidence weighting mode.</summary>
    public const string ResidentialProxyLowConfidence = "residential_proxy_low_confidence";

    /// <summary>Signal: a residential proxy at medium confidence, in confidence weighting mode.</summary>
    public const string ResidentialProxyMediumConfidence = "residential_proxy_medium_confidence";

    /// <summary>Signal: a residential proxy at high confidence, in confidence weighting mode.</summary>
    public const string ResidentialProxyHighConfidence = "residential_proxy_high_confidence";

    /// <summary>Group: the traffic arrived over a VPN.</summary>
    public const string Vpn = "vpn";

    /// <summary>Signal: a commercial VPN endpoint.</summary>
    public const string VpnPublic = "vpn_public";

    /// <summary>Signal: Apple's Private Relay and similar relays.</summary>
    public const string VpnRelay = "vpn_relay";

    /// <summary>Signal: a VPN on a mobile carrier network. Native only.</summary>
    public const string VpnMobile = "vpn_mobile";

    /// <summary>Signal: a claimed operating system the connection's own fingerprint disagrees with. Web only.</summary>
    public const string VpnOsMismatch = "vpn_os_mismatch";

    /// <summary>Signal: a VPN at low confidence, in confidence weighting mode.</summary>
    public const string VpnLowConfidence = "vpn_low_confidence";

    /// <summary>Signal: a VPN at medium confidence, in confidence weighting mode.</summary>
    public const string VpnMediumConfidence = "vpn_medium_confidence";

    /// <summary>Signal: a VPN at high confidence, in confidence weighting mode.</summary>
    public const string VpnHighConfidence = "vpn_high_confidence";

    /// <summary>Group: the address is on a public spam or attack-source blocklist.</summary>
    public const string IpBlocklist = "ip_blocklist";

    /// <summary>Signal: an address on a mail-abuse blocklist.</summary>
    public const string IpBlocklistEmailSpam = "ip_blocklist_email_spam";

    /// <summary>Signal: an address on an attack-source blocklist.</summary>
    public const string IpBlocklistAttackSource = "ip_blocklist_attack_source";

    /// <summary>Group: the address has a recent abuse history.</summary>
    public const string IpReputation = "ip_reputation";

    /// <summary>Signal: an address with a history of abuse, broader and weaker than either blocklist.</summary>
    public const string IpAbuser = "ip_abuser";

    /// <summary>Group: a bogon or anycast address. Both signals ship disabled.</summary>
    public const string NetworkAnomaly = "network_anomaly";

    /// <summary>Signal: an address that cannot appear on the public internet.</summary>
    public const string BogonIp = "bogon_ip";

    /// <summary>Signal: an address announced from many places at once.</summary>
    public const string AnycastIp = "anycast_ip";

    /// <summary>Group: the device's own idea of where it is disagrees with its address.</summary>
    public const string LocationSpoofing = "location_spoofing";

    /// <summary>Signal: the device's timezone or locale disagrees with where its address is.</summary>
    public const string GeoMismatch = "geo_mismatch";

    /// <summary>Group: the app runs in the iOS simulator.</summary>
    public const string IosSimulator = "ios_simulator";

    /// <summary>Signal: the iOS simulator.</summary>
    public const string Simulator = "simulator";

    /// <summary>Group: the app runs in an Android emulator.</summary>
    public const string AndroidEmulator = "android_emulator";

    /// <summary>Signal: an Android emulator.</summary>
    public const string Emulator = "emulator";

    /// <summary>Group and signal: a browser running inside a virtual machine.</summary>
    public const string VirtualMachine = "virtual_machine";

    /// <summary>Group: a jailbroken iOS device.</summary>
    public const string JailbrokenDevice = "jailbroken_device";

    /// <summary>Signal: a jailbroken iOS device.</summary>
    public const string Jailbreak = "jailbreak";

    /// <summary>Group: a rooted Android device.</summary>
    public const string RootedDevice = "rooted_device";

    /// <summary>Signal: a rooted Android device.</summary>
    public const string RootApps = "root_apps";

    /// <summary>Group and signal: an Android device with an unlocked bootloader or an operating system its manufacturer did not sign.</summary>
    public const string BootloaderUnlocked = "bootloader_unlocked";

    /// <summary>Signal: Play Integrity says the device meets no device, strong or virtual integrity.</summary>
    public const string PlayDeviceIntegrityFailed = "play_device_integrity_failed";

    /// <summary>Group: the app runs under a cloning framework or is not recognised by Google Play.</summary>
    public const string ClonedApp = "cloned_app";

    /// <summary>Signal: an app running under a cloning framework.</summary>
    public const string AppCloner = "app_cloner";

    /// <summary>Signal: an app Google Play does not recognise, or one the key does not allow.</summary>
    public const string PlayAppUnrecognized = "play_app_unrecognized";

    /// <summary>Group and signal: a device that looks mass-provisioned or reset-fresh.</summary>
    public const string DeviceFarm = "device_farm";

    /// <summary>Signal: an iOS device whose App Attest risk metric shows the app reinstalled or the device reset again and again.</summary>
    public const string RepeatedReinstall = "repeated_reinstall";

    /// <summary>Signal: Play Integrity recent device activity at <c>LEVEL_3</c>.</summary>
    public const string DeviceActivityHigh = "device_activity_high";

    /// <summary>Signal: Play Integrity recent device activity at <c>LEVEL_4</c>.</summary>
    public const string DeviceActivityVeryHigh = "device_activity_very_high";

    /// <summary>Group and signal: a proxy intercepting the app's own TLS.</summary>
    public const string MitmAttack = "mitm_attack";

    /// <summary>Group: an instrumentation toolkit is attached to the app's process.</summary>
    public const string InstrumentationDetected = "instrumentation_detected";

    /// <summary>Signal: an instrumentation toolkit attached to the app's process.</summary>
    public const string Instrumentation = "instrumentation";

    /// <summary>Group: the runtime was edited, claims an identity it does not have, or reused a freshness ticket.</summary>
    public const string BrowserTampering = "browser_tampering";

    /// <summary>Signal: runtime code or natives were patched or contradict what was observed.</summary>
    public const string Tampering = "tampering";

    /// <summary>Signal: a build made to defeat fingerprinting, whose observed identity contradicts its claim.</summary>
    public const string AntidetectBrowser = "antidetect_browser";

    /// <summary>Signal: a browser report whose freshness ticket did not verify: bad signature, another key's or origin's, expired, or already used.</summary>
    public const string WebTicketInvalid = "web_ticket_invalid";

    /// <summary>Group and signal: a report too thin to identify anyone.</summary>
    public const string FingerprintSuppressed = "fingerprint_suppressed";

    /// <summary>Group and signal: a browser in a non-default, opt-in anti-fingerprinting mode that replaces audio, graphics, text metrics and locale readings with synthetic noise or empty answers.</summary>
    public const string IdentityObfuscated = "identity_obfuscated";

    /// <summary>Group and signal: an open inspector or an attached debugger.</summary>
    public const string DeveloperTools = "developer_tools";

    /// <summary>Group and signal: a session driven through remote desktop software.</summary>
    public const string RemoteControl = "remote_control";

    /// <summary>Group: the client is not a person.</summary>
    public const string Bot = "bot";

    /// <summary>Signal: a browser driven by something other than a person.</summary>
    public const string Automation = "automation";

    /// <summary>Signal: a client that says it is not a browser, or a known bad crawler.</summary>
    public const string BadBot = "bad_bot";

    /// <summary>Signal: a client that names a known AI agent whose operator does not stand behind the request.</summary>
    public const string AiSpoofed = "ai_spoofed";

    /// <summary>Signal: a browser report without <c>Sec-Fetch-*</c> headers from a browser that always sends them.</summary>
    public const string FetchMetadataMissing = "fetch_metadata_missing";

    /// <summary>Group and signal: a device seen far more often than an ordinary one.</summary>
    public const string HighActivity = "high_activity";

    /// <summary>Group: a private browsing window.</summary>
    public const string IncognitoMode = "incognito_mode";

    /// <summary>Signal: a private browsing window.</summary>
    public const string Incognito = "incognito";

    /// <summary>Signal: one of many private visits that look alike.</summary>
    public const string PrivateRecurrence = "private_recurrence";

    /// <summary>Group and signal: hardened privacy settings. Ships at weight zero.</summary>
    public const string PrivacySettings = "privacy_settings";

    /// <summary>Group and signal: a page running inside an app's web view. Ships at weight zero.</summary>
    public const string EmbeddedWebView = "embedded_web_view";

    /// <summary>Group and signal: a device on a voice call while the submission was made.</summary>
    public const string ActiveCall = "active_call";

    /// <summary>Group and signal: a native device that could have offered hardware attestation proof and did not.</summary>
    public const string AttestationMissing = "attestation_missing";

    /// <summary>Group and signal: hardware attestation failed cryptographic, chain, replay or ownership verification.</summary>
    public const string AttestationFailed = "attestation_failed";

    /// <summary>Signal: an unproven or rejected native report naming an install an attested key owns.</summary>
    public const string AttestationDowngrade = "attestation_downgrade";

    /// <summary>Group and signal: reported hardware, OS or runtime realms contradict each other.</summary>
    public const string DeviceInconsistent = "device_inconsistent";

    /// <summary>Group and signal: evidence a report always carries is missing.</summary>
    public const string ReportIncomplete = "report_incomplete";

    /// <summary>Signal: a native security source ran but lists probes that threw, were denied or timed out.</summary>
    public const string ProbeErrors = "probe_errors";

    /// <summary>Signal: a browser report that carried no single-use freshness ticket.</summary>
    public const string WebTicketMissing = "web_ticket_missing";

    /// <summary>Group and signal: a TLS chain anchored at a non-system or user-installed root authority.</summary>
    public const string CustomRootCa = "custom_root_ca";

    /// <summary>Group and signal: a managed Android work profile or secondary user profile without cloner indicators.</summary>
    public const string SecondaryUserProfile = "secondary_user_profile";

    /// <summary>Group and signal: an app inside a hidden, separately locked Android profile.</summary>
    public const string PrivateProfile = "private_profile";
}
