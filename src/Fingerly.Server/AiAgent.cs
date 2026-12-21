using System.Text.Json.Serialization;

namespace Fingerly;

/// <summary>
/// The AI agent an agent sightings answer names, when its
/// <see cref="AgentAnswer.VisitorKind"/> is <see cref="VisitorKinds.AiBot"/>.
/// An event names its agent in <see cref="EventVisitor.Ai"/> instead.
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
/// <see cref="Name"/> or <see cref="ProviderName"/>.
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
