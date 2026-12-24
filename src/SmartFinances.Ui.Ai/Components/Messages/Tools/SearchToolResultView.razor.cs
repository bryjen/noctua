using System.Text.Json;
using Microsoft.AspNetCore.Components;
using SmartFinances.Models;
using SmartFinances.Services.Ai;
using SmartFinances.Services;

namespace SmartFinances.Ui.Ai.Messages.Tools;

public partial class SearchToolResultView : ComponentBase
{
    [Parameter]
    public required ToolResultMessageComponent Component { get; set; }

    private List<SearchService.SearchResult>? _results;
    private string _query = "";

    private string? _accordionValue;
    private Task OnValueChanged(string? value)
    {
        _accordionValue = value;
        return Task.CompletedTask;
    }

    protected override void OnParametersSet()
    {
        _query = Component.Call.Arguments?.TryGetValue("query", out var q) == true ? q?.ToString() ?? "" : "";

        try
        {
            _results = JsonSerializer.Deserialize<List<SearchService.SearchResult>>(Component.ResultValue, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
        }
        catch
        {
            _results = null;
        }
    }

    private static string GetDomain(string url)
    {
        try { return new Uri(url).Host; }
        catch { return url; }
    }
}