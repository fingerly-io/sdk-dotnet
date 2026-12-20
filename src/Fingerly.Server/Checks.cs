using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fingerly;

/// <summary>
/// What each signal group concluded on one event: one <see cref="Check"/> per
/// group, keyed by the group's name.
/// </summary>
/// <remarks>
/// <para>
/// A group the server did not report is null, and so is every group on an
/// event the server sent no checks for. Each group has a property; a group the
/// server adds after this SDK was released lands in <see cref="Other"/> under
/// its own name, so it is never lost.
/// </para>
/// <code>
/// if (ev.Checks?.Vpn?.Result == CheckResults.Found) return "review";
/// </code>
/// </remarks>
public sealed class Checks
{
    private IReadOnlyDictionary<string, Check>? _other;

    /// <summary>The <see cref="Signals.Tor"/> group.</summary>
    [JsonPropertyName("tor")]
    public Check? Tor { get; init; }

    /// <summary>The <see cref="Signals.IosSimulator"/> group.</summary>
    [JsonPropertyName("ios_simulator")]
    public Check? IosSimulator { get; init; }

    /// <summary>The <see cref="Signals.MitmAttack"/> group.</summary>
    [JsonPropertyName("mitm_attack")]
    public Check? MitmAttack { get; init; }

    /// <summary>The <see cref="Signals.FridaDetected"/> group.</summary>
    [JsonPropertyName("frida_detected")]
    public Check? FridaDetected { get; init; }

    /// <summary>The <see cref="Signals.VirtualMachine"/> group.</summary>
    [JsonPropertyName("virtual_machine")]
    public Check? VirtualMachine { get; init; }

    /// <summary>The <see cref="Signals.RemoteControl"/> group.</summary>
    [JsonPropertyName("remote_control")]
    public Check? RemoteControl { get; init; }

    /// <summary>The <see cref="Signals.DatacenterProxy"/> group.</summary>
    [JsonPropertyName("datacenter_proxy")]
    public Check? DatacenterProxy { get; init; }

    /// <summary>The <see cref="Signals.IpBlocklist"/> group.</summary>
    [JsonPropertyName("ip_blocklist")]
    public Check? IpBlocklist { get; init; }

    /// <summary>The <see cref="Signals.RootedDevice"/> group.</summary>
    [JsonPropertyName("rooted_device")]
    public Check? RootedDevice { get; init; }

    /// <summary>The <see cref="Signals.BootloaderUnlocked"/> group.</summary>
    [JsonPropertyName("bootloader_unlocked")]
    public Check? BootloaderUnlocked { get; init; }

    /// <summary>The <see cref="Signals.JailbrokenDevice"/> group.</summary>
    [JsonPropertyName("jailbroken_device")]
    public Check? JailbrokenDevice { get; init; }

    /// <summary>The <see cref="Signals.AndroidEmulator"/> group.</summary>
    [JsonPropertyName("android_emulator")]
    public Check? AndroidEmulator { get; init; }

    /// <summary>The <see cref="Signals.ClonedApp"/> group.</summary>
    [JsonPropertyName("cloned_app")]
    public Check? ClonedApp { get; init; }

    /// <summary>The <see cref="Signals.BrowserTampering"/> group.</summary>
    [JsonPropertyName("browser_tampering")]
    public Check? BrowserTampering { get; init; }

    /// <summary>The <see cref="Signals.FingerprintSuppressed"/> group.</summary>
    [JsonPropertyName("fingerprint_suppressed")]
    public Check? FingerprintSuppressed { get; init; }

    /// <summary>The <see cref="Signals.IdentityObfuscated"/> group.</summary>
    [JsonPropertyName("identity_obfuscated")]
    public Check? IdentityObfuscated { get; init; }

    /// <summary>The <see cref="Signals.DeveloperTools"/> group.</summary>
    [JsonPropertyName("developer_tools")]
    public Check? DeveloperTools { get; init; }

    /// <summary>The <see cref="Signals.DeviceFarm"/> group.</summary>
    [JsonPropertyName("device_farm")]
    public Check? DeviceFarm { get; init; }

    /// <summary>The <see cref="Signals.Bot"/> group.</summary>
    [JsonPropertyName("bot")]
    public Check? Bot { get; init; }

    /// <summary>The <see cref="Signals.IpReputation"/> group.</summary>
    [JsonPropertyName("ip_reputation")]
    public Check? IpReputation { get; init; }

    /// <summary>The <see cref="Signals.ResidentialProxy"/> group.</summary>
    [JsonPropertyName("residential_proxy")]
    public Check? ResidentialProxy { get; init; }

    /// <summary>The <see cref="Signals.PrivacySettings"/> group.</summary>
    [JsonPropertyName("privacy_settings")]
    public Check? PrivacySettings { get; init; }

    /// <summary>The <see cref="Signals.EmbeddedWebView"/> group.</summary>
    [JsonPropertyName("embedded_web_view")]
    public Check? EmbeddedWebView { get; init; }

    /// <summary>The <see cref="Signals.HighActivity"/> group.</summary>
    [JsonPropertyName("high_activity")]
    public Check? HighActivity { get; init; }

    /// <summary>The <see cref="Signals.LocationSpoofing"/> group.</summary>
    [JsonPropertyName("location_spoofing")]
    public Check? LocationSpoofing { get; init; }

    /// <summary>The <see cref="Signals.Vpn"/> group.</summary>
    [JsonPropertyName("vpn")]
    public Check? Vpn { get; init; }

    /// <summary>The <see cref="Signals.IncognitoMode"/> group.</summary>
    [JsonPropertyName("incognito_mode")]
    public Check? IncognitoMode { get; init; }

    /// <summary>The <see cref="Signals.ActiveCall"/> group.</summary>
    [JsonPropertyName("active_call")]
    public Check? ActiveCall { get; init; }

    /// <summary>The <see cref="Signals.AttestationMissing"/> group.</summary>
    [JsonPropertyName("attestation_missing")]
    public Check? AttestationMissing { get; init; }

    /// <summary>The <see cref="Signals.AttestationFailed"/> group.</summary>
    [JsonPropertyName("attestation_failed")]
    public Check? AttestationFailed { get; init; }

    /// <summary>The <see cref="Signals.DeviceInconsistent"/> group.</summary>
    [JsonPropertyName("device_inconsistent")]
    public Check? DeviceInconsistent { get; init; }

    /// <summary>The <see cref="Signals.ReportIncomplete"/> group.</summary>
    [JsonPropertyName("report_incomplete")]
    public Check? ReportIncomplete { get; init; }

    /// <summary>The <see cref="Signals.CustomRootCa"/> group.</summary>
    [JsonPropertyName("custom_root_ca")]
    public Check? CustomRootCa { get; init; }

    /// <summary>The <see cref="Signals.SecondaryUserProfile"/> group.</summary>
    [JsonPropertyName("secondary_user_profile")]
    public Check? SecondaryUserProfile { get; init; }

    /// <summary>The <see cref="Signals.PrivateProfile"/> group.</summary>
    [JsonPropertyName("private_profile")]
    public Check? PrivateProfile { get; init; }

    /// <summary>The <see cref="Signals.NetworkAnomaly"/> group.</summary>
    [JsonPropertyName("network_anomaly")]
    public Check? NetworkAnomaly { get; init; }

    /// <summary>
    /// Every group key this SDK has no property for, as it arrived. The
    /// binder fills it; <see cref="Other"/> is the typed view of it.
    /// </summary>
    [JsonExtensionData]
    [JsonInclude]
    internal Dictionary<string, JsonElement>? Unmapped { get; set; }

    /// <summary>
    /// The groups this SDK has no property for, keyed by the group's name.
    /// Never null; empty when every group the server sent is a property.
    /// </summary>
    /// <remarks>
    /// A group the server adds after this SDK was released is read here until
    /// the SDK is upgraded. An entry that is not a check object is left out.
    /// </remarks>
    [JsonIgnore]
    public IReadOnlyDictionary<string, Check> Other => _other ??= ReadOther(Unmapped);

    private static IReadOnlyDictionary<string, Check> ReadOther(Dictionary<string, JsonElement>? unmapped)
    {
        var other = new Dictionary<string, Check>(StringComparer.Ordinal);
        if (unmapped is null)
        {
            return other;
        }
        foreach (KeyValuePair<string, JsonElement> entry in unmapped)
        {
            if (entry.Value.ValueKind != JsonValueKind.Object)
            {
                continue;
            }
            try
            {
                Check? check = entry.Value.Deserialize(FingerlyJsonContext.Default.Check);
                if (check is not null)
                {
                    other[entry.Key] = check;
                }
            }
            catch (Exception cause) when (cause is JsonException || cause is NotSupportedException
                || cause is InvalidOperationException || cause is FormatException)
            {
                // One malformed entry drops only itself.
            }
        }
        return other;
    }
}

/// <summary>What one signal group concluded on an event.</summary>
/// <remarks>
/// <see cref="Result"/> is <see cref="CheckResults.Found"/>,
/// <see cref="CheckResults.NotFound"/> or <see cref="CheckResults.NotChecked"/>.
/// Not found means checked and not found; it does not prove the thing absent.
/// The properties stay strings, so a value the server adds later still reads.
/// </remarks>
public sealed class Check
{
    /// <summary>
    /// <c>found</c>, <c>not_found</c> or <c>not_checked</c>. See <see cref="CheckResults"/>.
    /// </summary>
    [JsonPropertyName("result")]
    public string? Result { get; init; }

    /// <summary>
    /// Why the group was not checked, present only when <see cref="Result"/>
    /// is <see cref="CheckResults.NotChecked"/>: <c>no_history</c>,
    /// <c>learning</c>, <c>not_in_report</c> or <c>not_supported</c>. See
    /// <see cref="CheckReasons"/>; the server can add reasons, so keep a
    /// default branch.
    /// </summary>
    [JsonPropertyName("reason")]
    public string? Reason { get; init; }

    /// <summary>
    /// <c>low</c>, <c>medium</c> or <c>high</c>, the strongest among the
    /// group's triggers, present only when <see cref="Result"/> is
    /// <see cref="CheckResults.Found"/>. See <see cref="Confidences"/>.
    /// </summary>
    [JsonPropertyName("confidence")]
    public string? Confidence { get; init; }

    /// <summary>
    /// True when <see cref="Result"/> is <see cref="CheckResults.NotFound"/>
    /// and some of the group's checks could not run on this event.
    /// </summary>
    [JsonPropertyName("partial")]
    public bool Partial { get; init; }

    /// <inheritdoc/>
    public override string ToString() => "Check[" + Result + (Reason is null ? string.Empty : ":" + Reason) + "]";
}

/// <summary>When the event's visitor was first and last seen in the project.</summary>
public sealed class VisitorTimes
{
    /// <summary>When this visitor ID was created in the project.</summary>
    [JsonPropertyName("first_seen_at")]
    public DateTimeOffset FirstSeenAt { get; init; }

    /// <summary>
    /// The last time this visitor was identified before this request, or
    /// <see langword="null"/> for a new visitor. Exact within the last 25
    /// hours, otherwise to within a day. Visitors are per project, so a visit
    /// in another environment counts.
    /// </summary>
    [JsonPropertyName("last_seen_at")]
    public DateTimeOffset? LastSeenAt { get; init; }
}

/// <summary>How many identifications came before this one, over three trailing windows.</summary>
public sealed class Velocity
{
    /// <summary>
    /// Identifications of this visitor (an install, in an app) in this
    /// project, environment and platform. <see langword="null"/> when absent.
    /// </summary>
    [JsonPropertyName("events")]
    public VelocityWindow? Events { get; init; }

    /// <summary>
    /// Identifications from this request's address, by any visitor, in this
    /// project, environment and platform. <see langword="null"/> when absent.
    /// </summary>
    [JsonPropertyName("ip_events")]
    public VelocityWindow? IpEvents { get; init; }

    /// <summary>
    /// Distinct networks (an IPv4 /24 or an IPv6 /40) this visitor (an
    /// install, in an app) came from in this project, environment and
    /// platform, including this request's. Exact to the minute. At most 48,
    /// meaning 48 or more; can rarely be one low. <see langword="null"/> when
    /// absent.
    /// </summary>
    [JsonPropertyName("distinct_networks")]
    public VelocityWindow? DistinctNetworks { get; init; }

    /// <summary>
    /// Distinct countries this visitor (an install, in an app) came from in
    /// this project, environment and platform, including this request's.
    /// Exact to the minute. At most 16, meaning 16 or more.
    /// <see langword="null"/> when absent.
    /// </summary>
    [JsonPropertyName("distinct_countries")]
    public VelocityWindow? DistinctCountries { get; init; }
}

/// <summary>Identification counts over the last five minutes, hour and day.</summary>
public sealed class VelocityWindow
{
    /// <summary>The count over the last five minutes.</summary>
    [JsonPropertyName("minutes_5")]
    public long Minutes5 { get; init; }

    /// <summary>The count over the last hour.</summary>
    [JsonPropertyName("hours_1")]
    public long Hours1 { get; init; }

    /// <summary>The count over the last 24 hours.</summary>
    [JsonPropertyName("hours_24")]
    public long Hours24 { get; init; }
}
