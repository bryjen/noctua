using System.ComponentModel;
using Microsoft.Extensions.AI;
using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Services;

namespace SmartFinances.Services.Ai.Plugins;

/// <summary>
/// AI plugin for web search and URL content fetching via Jina APIs.
/// </summary>
public class SearchPlugin(SearchService searchService)
{
    [Description("Fetch the markdown content of one or more URLs in parallel")]
    public async Task<IEnumerable<string>> FetchUrls([Description("The URLs to fetch as markdown")] IEnumerable<string> urls)
    {
        return await Task.WhenAll(urls.Select(url => searchService.FetchUrl(url)));
    }

    [Description("Search the web for a query and return the top result with its full markdown content")]
    public async Task<IEnumerable<SearchService.SearchResult>> Search([Description("The search query string")] string query)
    {
        var results = await searchService.GetUrls(query);
        var top = results.Data.Take(5).ToList();  // can use 'take n' to limit how many we use
        var contents = await Task.WhenAll(top.Select(r => searchService.FetchUrl(r.Url)));
        for (var i = 0; i < top.Count; i++)
            top[i].Content = contents[i];
        return top;
    }

    /// <summary>
    /// Returns the functions provided by this plugin.
    /// </summary>
    public IEnumerable<AITool> AsAiTools()
    {
        yield return AIFunctionFactory.Create(Search);
        yield return AIFunctionFactory.Create(FetchUrls);
    }
}
