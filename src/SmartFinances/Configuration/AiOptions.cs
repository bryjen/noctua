namespace SmartFinances.Configuration.Options;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedMember.Global

public enum AgentProvider
{
    MicrosoftFoundry,
    Anthropic
}

/// <summary>
/// Which API a Microsoft Foundry model deployment is served through.
/// </summary>
public enum FoundryModelApi
{
    /// <summary>Azure OpenAI route (/openai/deployments/...). Use for OpenAI-family models.</summary>
    OpenAI,

    /// <summary>Anthropic Messages API route ({Endpoint}/anthropic). Use for Claude deployments.</summary>
    Anthropic
}

/// <summary>
/// AI provider configuration options.
/// </summary>
public class AiOptions
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "AiOptions";

    /// <summary>
    /// Microsoft Foundry (Azure OpenAI) settings.
    /// </summary>
    public MicrosoftFoundryOptions MicrosoftFoundry { get; set; } = new();

    /// <summary>
    /// Anthropic (Claude) settings.
    /// </summary>
    public AnthropicOptions Anthropic { get; set; } = new();
}

/// <summary>
/// Microsoft Foundry (Azure OpenAI) configuration settings.
/// </summary>
public class MicrosoftFoundryOptions
{
    /// <summary>
    /// Azure OpenAI resource endpoint URL (e.g. https://your-resource.openai.azure.com/).
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Azure OpenAI resource API key.
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Deployment name for the model (e.g. gpt-4o-mini).
    /// This is the actual deployment name in your Azure OpenAI resource, not the model name.
    /// </summary>
    public string ModelDeploymentName { get; set; } = string.Empty;

    /// <summary>
    /// Wire protocol used to talk to the deployment. Claude deployments in Foundry are only served
    /// through the Anthropic Messages API ({Endpoint}/anthropic), not the Azure OpenAI route.
    /// </summary>
    // TODO: expose this (and the other Foundry settings) on the Integrations settings page (Integrations.razor).
    public FoundryModelApi Api { get; set; } = FoundryModelApi.OpenAI;
}

/// <summary>
/// Anthropic (Claude) API configuration settings.
/// </summary>
public class AnthropicOptions
{
    /// <summary>
    /// Anthropic API key.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Default Claude model to use (e.g. claude-sonnet-4-20250514).
    /// </summary>
    public string DefaultModel { get; set; } = string.Empty;
}
