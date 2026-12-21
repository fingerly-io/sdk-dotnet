using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fingerly;

/// <summary>
/// Every signal group and what it found on one event: one
/// <see cref="EventSignalGroup"/> per group, keyed by the group's name.
/// </summary>
/// <remarks>
/// <para>
/// Every group is always sent. A group is <see langword="null"/> when the
/// event did not record it: a group added after the event, or an event
/// recorded before groups were kept. Each group has a property; a group the
/// server adds after this SDK was released lands in <see cref="Other"/> under
/// its own name, so it is never lost.
/// </para>
/// <code>
/// if (ev.Signals?.Vpn?.Result == CheckResults.Found) return "review";
/// </code>
/// </remarks>
public sealed class EventSignals : IJsonOnDeserialized
{
    private IReadOnlyDictionary<string, EventSignalGroup>? _other;

    /// <summary>
    /// The 36 group names this SDK has a property for, in the order of the
    /// server's catalogue.
    /// </summary>
    public static IReadOnlyList<string> GroupNames { get; } = new[]
    {
        Fingerly.Signals.Tor,
        Fingerly.Signals.IosSimulator,
        Fingerly.Signals.MitmAttack,
        Fingerly.Signals.InstrumentationDetected,
        Fingerly.Signals.VirtualMachine,
        Fingerly.Signals.RemoteControl,
        Fingerly.Signals.DatacenterProxy,
        Fingerly.Signals.IpBlocklist,
        Fingerly.Signals.RootedDevice,
        Fingerly.Signals.BootloaderUnlocked,
        Fingerly.Signals.JailbrokenDevice,
        Fingerly.Signals.AndroidEmulator,
        Fingerly.Signals.ClonedApp,
        Fingerly.Signals.BrowserTampering,
        Fingerly.Signals.FingerprintSuppressed,
        Fingerly.Signals.IdentityObfuscated,
        Fingerly.Signals.DeveloperTools,
        Fingerly.Signals.DeviceFarm,
        Fingerly.Signals.Bot,
        Fingerly.Signals.IpReputation,
        Fingerly.Signals.ResidentialProxy,
        Fingerly.Signals.PrivacySettings,
        Fingerly.Signals.EmbeddedWebView,
        Fingerly.Signals.HighActivity,
        Fingerly.Signals.LocationSpoofing,
        Fingerly.Signals.Vpn,
        Fingerly.Signals.IncognitoMode,
        Fingerly.Signals.ActiveCall,
        Fingerly.Signals.AttestationMissing,
        Fingerly.Signals.AttestationFailed,
        Fingerly.Signals.DeviceInconsistent,
        Fingerly.Signals.ReportIncomplete,
        Fingerly.Signals.CustomRootCa,
        Fingerly.Signals.SecondaryUserProfile,
        Fingerly.Signals.PrivateProfile,
        Fingerly.Signals.NetworkAnomaly,
    };

    /// <summary>The <see cref="Fingerly.Signals.Tor"/> group.</summary>
    [JsonPropertyName("tor")]
    [JsonRequired]
    public EventSignalGroup? Tor { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.IosSimulator"/> group.</summary>
    [JsonPropertyName("ios_simulator")]
    [JsonRequired]
    public EventSignalGroup? IosSimulator { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.MitmAttack"/> group.</summary>
    [JsonPropertyName("mitm_attack")]
    [JsonRequired]
    public EventSignalGroup? MitmAttack { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.InstrumentationDetected"/> group.</summary>
    [JsonPropertyName("instrumentation_detected")]
    [JsonRequired]
    public EventSignalGroup? InstrumentationDetected { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.VirtualMachine"/> group.</summary>
    [JsonPropertyName("virtual_machine")]
    [JsonRequired]
    public EventSignalGroup? VirtualMachine { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.RemoteControl"/> group.</summary>
    [JsonPropertyName("remote_control")]
    [JsonRequired]
    public EventSignalGroup? RemoteControl { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.DatacenterProxy"/> group.</summary>
    [JsonPropertyName("datacenter_proxy")]
    [JsonRequired]
    public EventSignalGroup? DatacenterProxy { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.IpBlocklist"/> group.</summary>
    [JsonPropertyName("ip_blocklist")]
    [JsonRequired]
    public EventSignalGroup? IpBlocklist { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.RootedDevice"/> group.</summary>
    [JsonPropertyName("rooted_device")]
    [JsonRequired]
    public EventSignalGroup? RootedDevice { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.BootloaderUnlocked"/> group.</summary>
    [JsonPropertyName("bootloader_unlocked")]
    [JsonRequired]
    public EventSignalGroup? BootloaderUnlocked { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.JailbrokenDevice"/> group.</summary>
    [JsonPropertyName("jailbroken_device")]
    [JsonRequired]
    public EventSignalGroup? JailbrokenDevice { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.AndroidEmulator"/> group.</summary>
    [JsonPropertyName("android_emulator")]
    [JsonRequired]
    public EventSignalGroup? AndroidEmulator { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.ClonedApp"/> group.</summary>
    [JsonPropertyName("cloned_app")]
    [JsonRequired]
    public EventSignalGroup? ClonedApp { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.BrowserTampering"/> group.</summary>
    [JsonPropertyName("browser_tampering")]
    [JsonRequired]
    public EventSignalGroup? BrowserTampering { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.FingerprintSuppressed"/> group.</summary>
    [JsonPropertyName("fingerprint_suppressed")]
    [JsonRequired]
    public EventSignalGroup? FingerprintSuppressed { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.IdentityObfuscated"/> group.</summary>
    [JsonPropertyName("identity_obfuscated")]
    [JsonRequired]
    public EventSignalGroup? IdentityObfuscated { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.DeveloperTools"/> group.</summary>
    [JsonPropertyName("developer_tools")]
    [JsonRequired]
    public EventSignalGroup? DeveloperTools { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.DeviceFarm"/> group.</summary>
    [JsonPropertyName("device_farm")]
    [JsonRequired]
    public EventSignalGroup? DeviceFarm { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.Bot"/> group.</summary>
    [JsonPropertyName("bot")]
    [JsonRequired]
    public EventSignalGroup? Bot { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.IpReputation"/> group.</summary>
    [JsonPropertyName("ip_reputation")]
    [JsonRequired]
    public EventSignalGroup? IpReputation { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.ResidentialProxy"/> group.</summary>
    [JsonPropertyName("residential_proxy")]
    [JsonRequired]
    public EventSignalGroup? ResidentialProxy { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.PrivacySettings"/> group.</summary>
    [JsonPropertyName("privacy_settings")]
    [JsonRequired]
    public EventSignalGroup? PrivacySettings { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.EmbeddedWebView"/> group.</summary>
    [JsonPropertyName("embedded_web_view")]
    [JsonRequired]
    public EventSignalGroup? EmbeddedWebView { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.HighActivity"/> group.</summary>
    [JsonPropertyName("high_activity")]
    [JsonRequired]
    public EventSignalGroup? HighActivity { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.LocationSpoofing"/> group.</summary>
    [JsonPropertyName("location_spoofing")]
    [JsonRequired]
    public EventSignalGroup? LocationSpoofing { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.Vpn"/> group.</summary>
    [JsonPropertyName("vpn")]
    [JsonRequired]
    public EventSignalGroup? Vpn { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.IncognitoMode"/> group.</summary>
    [JsonPropertyName("incognito_mode")]
    [JsonRequired]
    public EventSignalGroup? IncognitoMode { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.ActiveCall"/> group.</summary>
    [JsonPropertyName("active_call")]
    [JsonRequired]
    public EventSignalGroup? ActiveCall { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.AttestationMissing"/> group.</summary>
    [JsonPropertyName("attestation_missing")]
    [JsonRequired]
    public EventSignalGroup? AttestationMissing { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.AttestationFailed"/> group.</summary>
    [JsonPropertyName("attestation_failed")]
    [JsonRequired]
    public EventSignalGroup? AttestationFailed { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.DeviceInconsistent"/> group.</summary>
    [JsonPropertyName("device_inconsistent")]
    [JsonRequired]
    public EventSignalGroup? DeviceInconsistent { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.ReportIncomplete"/> group.</summary>
    [JsonPropertyName("report_incomplete")]
    [JsonRequired]
    public EventSignalGroup? ReportIncomplete { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.CustomRootCa"/> group.</summary>
    [JsonPropertyName("custom_root_ca")]
    [JsonRequired]
    public EventSignalGroup? CustomRootCa { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.SecondaryUserProfile"/> group.</summary>
    [JsonPropertyName("secondary_user_profile")]
    [JsonRequired]
    public EventSignalGroup? SecondaryUserProfile { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.PrivateProfile"/> group.</summary>
    [JsonPropertyName("private_profile")]
    [JsonRequired]
    public EventSignalGroup? PrivateProfile { get; init; }

    /// <summary>The <see cref="Fingerly.Signals.NetworkAnomaly"/> group.</summary>
    [JsonPropertyName("network_anomaly")]
    [JsonRequired]
    public EventSignalGroup? NetworkAnomaly { get; init; }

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
    /// the SDK is upgraded. A group the event did not record, and an entry
    /// that is not a group object, are left out.
    /// </remarks>
    [JsonIgnore]
    public IReadOnlyDictionary<string, EventSignalGroup> Other => _other ??= ReadOther(Unmapped);

    /// <summary>
    /// One group by name, whether this SDK has a property for it or it is in
    /// <see cref="Other"/>.
    /// </summary>
    /// <param name="group">The group's name, such as <see cref="Fingerly.Signals.Vpn"/>.</param>
    /// <returns>
    /// The group, or <see langword="null"/> when the event did not record it
    /// or the server sent no such group.
    /// </returns>
    public EventSignalGroup? Get(string group) => group switch
    {
        Fingerly.Signals.Tor => Tor,
        Fingerly.Signals.IosSimulator => IosSimulator,
        Fingerly.Signals.MitmAttack => MitmAttack,
        Fingerly.Signals.InstrumentationDetected => InstrumentationDetected,
        Fingerly.Signals.VirtualMachine => VirtualMachine,
        Fingerly.Signals.RemoteControl => RemoteControl,
        Fingerly.Signals.DatacenterProxy => DatacenterProxy,
        Fingerly.Signals.IpBlocklist => IpBlocklist,
        Fingerly.Signals.RootedDevice => RootedDevice,
        Fingerly.Signals.BootloaderUnlocked => BootloaderUnlocked,
        Fingerly.Signals.JailbrokenDevice => JailbrokenDevice,
        Fingerly.Signals.AndroidEmulator => AndroidEmulator,
        Fingerly.Signals.ClonedApp => ClonedApp,
        Fingerly.Signals.BrowserTampering => BrowserTampering,
        Fingerly.Signals.FingerprintSuppressed => FingerprintSuppressed,
        Fingerly.Signals.IdentityObfuscated => IdentityObfuscated,
        Fingerly.Signals.DeveloperTools => DeveloperTools,
        Fingerly.Signals.DeviceFarm => DeviceFarm,
        Fingerly.Signals.Bot => Bot,
        Fingerly.Signals.IpReputation => IpReputation,
        Fingerly.Signals.ResidentialProxy => ResidentialProxy,
        Fingerly.Signals.PrivacySettings => PrivacySettings,
        Fingerly.Signals.EmbeddedWebView => EmbeddedWebView,
        Fingerly.Signals.HighActivity => HighActivity,
        Fingerly.Signals.LocationSpoofing => LocationSpoofing,
        Fingerly.Signals.Vpn => Vpn,
        Fingerly.Signals.IncognitoMode => IncognitoMode,
        Fingerly.Signals.ActiveCall => ActiveCall,
        Fingerly.Signals.AttestationMissing => AttestationMissing,
        Fingerly.Signals.AttestationFailed => AttestationFailed,
        Fingerly.Signals.DeviceInconsistent => DeviceInconsistent,
        Fingerly.Signals.ReportIncomplete => ReportIncomplete,
        Fingerly.Signals.CustomRootCa => CustomRootCa,
        Fingerly.Signals.SecondaryUserProfile => SecondaryUserProfile,
        Fingerly.Signals.PrivateProfile => PrivateProfile,
        Fingerly.Signals.NetworkAnomaly => NetworkAnomaly,
        _ => group is not null && Other.TryGetValue(group, out EventSignalGroup? other) ? other : null,
    };

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        // Read the unknown groups now, so a malformed one never surfaces later
        // from a property getter.
        _other = ReadOther(Unmapped);
    }

    private static IReadOnlyDictionary<string, EventSignalGroup> ReadOther(Dictionary<string, JsonElement>? unmapped)
    {
        var other = new Dictionary<string, EventSignalGroup>(StringComparer.Ordinal);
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
                EventSignalGroup? group = entry.Value.Deserialize(FingerlyJsonContext.Default.EventSignalGroup);
                if (group is not null)
                {
                    other[entry.Key] = group;
                }
            }
            catch (Exception cause) when (cause is JsonException || cause is NotSupportedException
                || cause is InvalidOperationException || cause is FormatException)
            {
                // A group this SDK does not know cannot break the event: a
                // malformed one drops only itself.
            }
        }
        return other;
    }
}

/// <summary>What one signal group found on an event.</summary>
/// <remarks>
/// <see cref="Result"/> is <see cref="CheckResults.Found"/> exactly when
/// <see cref="Fired"/> is not empty. <see cref="CheckResults.NotFound"/> means
/// the group ran and no signal counted; it does not prove the thing absent.
/// The values stay strings, so a value the server adds later still reads.
/// </remarks>
public sealed class EventSignalGroup : IJsonOnDeserialized
{
    /// <summary>
    /// <c>found</c>, <c>not_found</c> or <c>not_checked</c>. See <see cref="CheckResults"/>.
    /// </summary>
    [JsonPropertyName("result")]
    [JsonRequired]
    public string Result { get; init; } = string.Empty;

    /// <summary>
    /// How sure the group's strongest signal is: <c>low</c>, <c>medium</c> or
    /// <c>high</c>. See <see cref="Confidences"/>. <see langword="null"/>
    /// unless <see cref="Result"/> is <see cref="CheckResults.Found"/>.
    /// </summary>
    [JsonPropertyName("confidence")]
    [JsonRequired]
    public string? Confidence { get; init; }

    /// <summary>
    /// True when <see cref="Result"/> is <see cref="CheckResults.NotFound"/>
    /// and the group was answered with part of what it reads.
    /// </summary>
    [JsonPropertyName("partial")]
    [JsonRequired]
    public bool Partial { get; init; }

    /// <summary>
    /// Why the group was not checked: <c>no_history</c>, <c>learning</c>,
    /// <c>not_in_report</c> or <c>not_supported</c>. See
    /// <see cref="CheckReasons"/>; the server can add reasons, so keep a
    /// default branch. <see langword="null"/> unless <see cref="Result"/> is
    /// <see cref="CheckResults.NotChecked"/>.
    /// </summary>
    [JsonPropertyName("reason")]
    [JsonRequired]
    public string? Reason { get; init; }

    /// <summary>
    /// The signals that counted in this group, each with its weight. Never
    /// null; empty unless <see cref="Result"/> is <see cref="CheckResults.Found"/>.
    /// </summary>
    [JsonPropertyName("fired")]
    [JsonRequired]
    public IReadOnlyList<EventFiredSignal> Fired { get; init; } = Array.Empty<EventFiredSignal>();

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(Result, "result");
        Decode.Entries(Fired, "fired");
    }

    /// <inheritdoc/>
    public override string ToString() =>
        "EventSignalGroup[" + Result + (Reason is null ? string.Empty : ":" + Reason) + "]";
}

/// <summary>One signal that counted in a group.</summary>
public sealed class EventFiredSignal : IJsonOnDeserialized
{
    /// <summary>The signal, such as <c>vpn_public</c>. See <see cref="Signals"/>.</summary>
    [JsonPropertyName("signal")]
    [JsonRequired]
    public string Signal { get; init; } = string.Empty;

    /// <summary>What this signal added to the score, as weighted when the event was scored.</summary>
    [JsonPropertyName("weight")]
    [JsonRequired]
    public int Weight { get; init; }

    /// <summary>
    /// How sure the signal is: <c>low</c>, <c>medium</c> or <c>high</c>. See
    /// <see cref="Confidences"/>. <see langword="null"/> when it carries none.
    /// </summary>
    [JsonPropertyName("confidence")]
    [JsonRequired]
    public string? Confidence { get; init; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized() => Decode.Present(Signal, "signal");

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Globalization",
        "CA1305:Specify IFormatProvider",
        Justification = "Diagnostic text, not a formatted value a caller parses.")]
    public override string ToString() => "EventFiredSignal[" + Signal + "=" + Weight + "]";
}
