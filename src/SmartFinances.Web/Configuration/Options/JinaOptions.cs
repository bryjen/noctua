namespace SmartFinances.Web.Configuration.Options;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
// ReSharper disable ClassNeverInstantiated.Global

/// <summary>
/// Jina AI API configuration options.
/// </summary>
public class JinaOptions
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "JinaOptions";

    /// <summary>
    /// Jina API key for authentication.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
}
