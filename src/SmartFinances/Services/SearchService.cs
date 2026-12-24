using System.Text.Json;
using Microsoft.Extensions.Options;
using SmartFinances.Configuration.Options;
using SmartFinances.Models;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Services;

/// <summary>
/// Service for interacting with Jina AI search APIs.
/// </summary>
public class SearchService(IHttpClientFactory httpClientFactory, IOptions<JinaOptions> options)
{
    private readonly JinaOptions _options = options.Value;

    /// <summary>
    /// Fetches the markdown content of a URL using Jina's Read API.
    /// </summary>
    /// <param name="url">The URL to fetch.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The markdown representation of the URL content.</returns>
    public async Task<string> FetchUrl(string url, CancellationToken ct = default)
    {
        var client = httpClientFactory.CreateClient();
        var encodedUrl = Uri.EscapeDataString(url);
        var request = new HttpRequestMessage(HttpMethod.Get, $"https://r.jina.ai/{encodedUrl}");
        request.Headers.Add("Authorization", $"Bearer {_options.ApiKey}");

        var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }

    /// <summary>
    /// Searches the web for URLs matching a query using Jina's Search API.
    /// </summary>
    /// <param name="query">The search query.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The search results.</returns>
    public async Task<WebSearchResponse> GetUrls(string query, CancellationToken ct = default)
    {
        var client = httpClientFactory.CreateClient();
        var escapedQuery = Uri.EscapeDataString(query);
        var request = new HttpRequestMessage(HttpMethod.Get, $"https://s.jina.ai/?q={escapedQuery}");
        request.Headers.Add("Accept", "application/json");
        request.Headers.Add("Authorization", $"Bearer {_options.ApiKey}");
        request.Headers.Add("X-Respond-With", "no-content");
        request.Headers.Add("X-With-Favicons", "true");

        var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(ct);

        var result = JsonSerializer.Deserialize<WebSearchResponse>(content, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return result ?? new WebSearchResponse();
    }

    // ── Public DTOs ──────────────────────────────────────────────────

    /// <summary>
    /// Response from Jina websearch API.
    /// </summary>
    public class WebSearchResponse
    {
        public int Code { get; set; }
        public int Status { get; set; }
        public List<SearchResult> Data { get; set; } = [];
        public SearchMeta Meta { get; set; } = new();
    }

    /// <summary>
    /// Individual search result from websearch.
    /// </summary>
    public class SearchResult
    {
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? Date { get; set; }
        public string? Favicon { get; set; }
        public string Content { get; set; } = string.Empty;
        public UsageInfo Usage { get; set; } = new();
    }

    /// <summary>
    /// Usage metadata for search response.
    /// </summary>
    public class SearchMeta
    {
        public UsageInfo Usage { get; set; } = new();
    }

    /// <summary>
    /// Token usage information.
    /// </summary>
    public class UsageInfo
    {
        public int Tokens { get; set; }
    }
}
