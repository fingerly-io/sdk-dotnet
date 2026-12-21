using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fingerly;

/// <summary>
/// One webhook delivery: the envelope every type shares, and its data.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Webhooks.Parse"/> reads the data by <see cref="Type"/>: an
/// <see cref="EventObject"/> in <see cref="Event"/> for
/// <see cref="WebhookEventTypes.IdentificationCompleted"/> and
/// <see cref="WebhookEventTypes.VisitorSuspect"/>, a <see cref="Refusal"/> in
/// <see cref="Refusal"/> for <see cref="WebhookEventTypes.IdentificationRefused"/>.
/// Every other type leaves both null; its data is in <see cref="Data"/>, as it
/// arrived, so a new type needs no SDK upgrade.
/// </para>
/// <code>
/// switch (delivery.Type)
/// {
///     case WebhookEventTypes.VisitorSuspect:
///         Review(delivery.Event!.Visitor.Id, delivery.Event.Risk?.Score);
///         break;
///     case WebhookEventTypes.IdentificationRefused:
///         Alert(delivery.Refusal!.Reason);
///         break;
///     default:
///         break; // a type added later
/// }
/// </code>
/// </remarks>
public sealed class WebhookEvent : IJsonOnDeserialized
{
    /// <summary>
    /// Identifies this delivery, the same on every retry of it. Persist it to
    /// deduplicate: a webhook may arrive more than once.
    /// </summary>
    [JsonPropertyName("id")]
    [JsonRequired]
    public string Id { get; init; } = string.Empty;

    /// <summary>The event name, such as <c>identification.completed</c>. See <see cref="WebhookEventTypes"/>.</summary>
    [JsonPropertyName("type")]
    [JsonRequired]
    public string Type { get; init; } = string.Empty;

    /// <summary>The envelope version, 1.</summary>
    [JsonPropertyName("version")]
    [JsonRequired]
    public int Version { get; init; }

    /// <summary>The organization the event belongs to.</summary>
    [JsonPropertyName("organization_id")]
    [JsonRequired]
    public string OrganizationId { get; init; } = string.Empty;

    /// <summary>The deployment the event came from: <c>live</c> or <c>test</c>. See <see cref="WebhookEnvironments"/>.</summary>
    [JsonPropertyName("environment")]
    [JsonRequired]
    public string Environment { get; init; } = string.Empty;

    /// <summary>When the event happened.</summary>
    [JsonPropertyName("created_at")]
    [JsonRequired]
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>The delivery's data exactly as it arrived, whatever the type.</summary>
    [JsonPropertyName("data")]
    [JsonRequired]
    public JsonElement Data { get; init; }

    /// <summary>
    /// The identification, for <see cref="WebhookEventTypes.IdentificationCompleted"/>
    /// and <see cref="WebhookEventTypes.VisitorSuspect"/>; the same object
    /// <see cref="EventsService.GetAsync"/> reads. <see langword="null"/> for
    /// every other type.
    /// </summary>
    [JsonIgnore]
    public EventObject? Event { get; internal set; }

    /// <summary>
    /// Which request was refused and why, for
    /// <see cref="WebhookEventTypes.IdentificationRefused"/>.
    /// <see langword="null"/> for every other type.
    /// </summary>
    [JsonIgnore]
    public Refusal? Refusal { get; internal set; }

    /// <inheritdoc/>
    void IJsonOnDeserialized.OnDeserialized()
    {
        Decode.Present(Id, "id");
        Decode.Present(Type, "type");
        Decode.Present(OrganizationId, "organization_id");
        Decode.Present(Environment, "environment");
    }

    /// <inheritdoc/>
    public override string ToString() => "WebhookEvent[id=" + Id + ", type=" + Type + "]";
}
