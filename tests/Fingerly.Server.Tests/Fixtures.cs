using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Fingerly.Tests;

/// <summary>One recorded API response from the contract snapshot.</summary>
internal sealed record ResponseFixture(string Name, string Schema, int Status, JsonElement Body)
{
    internal string Json => Body.GetRawText();
}

/// <summary>One recorded webhook delivery from the contract snapshot.</summary>
internal sealed record WebhookFixture(
    string Name, string Secret, string Payload, string Timestamp, string Signature, bool Valid);

/// <summary>
/// The vendored server contract snapshot.
/// </summary>
/// <remarks>
/// It keeps the test suite independent of sibling repositories. Refresh it
/// with <c>dotnet run --project tools/SyncContract</c>.
/// </remarks>
internal static class Fixtures
{
    /// <summary>Where the snapshot lives, as the build recorded it.</summary>
    internal static readonly string ContractDirectory = Path.GetFullPath(
        typeof(Fixtures).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "Fingerly.ContractDir")
            .Value!);

    private static readonly Lazy<JsonDocument> Document = new(() =>
        JsonDocument.Parse(File.ReadAllBytes(Path.Combine(ContractDirectory, "fixtures.json"))));

    /// <summary>Every recorded response, in the snapshot's order.</summary>
    internal static IReadOnlyList<ResponseFixture> AllResponses() =>
        Document.Value.RootElement.GetProperty("responses").EnumerateArray()
            .Select(item => new ResponseFixture(
                item.GetProperty("name").GetString()!,
                item.GetProperty("schema").GetString()!,
                item.GetProperty("status").GetInt32(),
                item.GetProperty("body").Clone()))
            .ToList();

    internal static IReadOnlyList<ResponseFixture> Responses(string schema) =>
        AllResponses().Where(fixture => fixture.Schema == schema).ToList();

    internal static ResponseFixture Named(string name) =>
        AllResponses().Single(fixture => fixture.Name == name);

    /// <summary>The 36 group names, in the server's catalogue order.</summary>
    internal static IReadOnlyList<string> Groups() =>
        Document.Value.RootElement.GetProperty("groups").EnumerateArray()
            .Select(group => group.GetString()!)
            .ToList();

    /// <summary>
    /// The <c>event_read</c> response, with its event changed by
    /// <paramref name="edit"/> first.
    /// </summary>
    internal static string EventRead(Action<JsonObject>? edit = null) =>
        ReadOf(Named("event_read").Body.GetProperty("event"), edit);

    /// <summary>An event read response around one event object.</summary>
    internal static string ReadOf(JsonElement eventObject, Action<JsonObject>? edit = null)
    {
        JsonObject ev = JsonNode.Parse(eventObject.GetRawText())!.AsObject();
        edit?.Invoke(ev);
        var body = new JsonObject
        {
            ["event"] = ev,
            ["has_document"] = false,
            ["consumed_at"] = null,
            ["document"] = null,
        };
        return body.ToJsonString();
    }

    internal static IReadOnlyList<WebhookFixture> Webhooks() =>
        Document.Value.RootElement.GetProperty("webhooks").EnumerateArray()
            .Select(item => new WebhookFixture(
                item.GetProperty("name").GetString()!,
                item.GetProperty("secret").GetString()!,
                item.GetProperty("payload").GetString()!,
                item.GetProperty("timestamp").GetString()!,
                item.GetProperty("signature").GetString()!,
                item.GetProperty("valid").GetBoolean()))
            .ToList();
}
