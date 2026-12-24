using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.AI;
using ShadcnBlazor.Components.Shared;
using SmartFinances.Services.Ai.Debug;

namespace SmartFinances.Ui.Ai.Debug;

public partial class DiagnosticView : ShadcnComponentBase
{
    [Parameter] public Diagnostic Diagnostic { get; set; } = null!;

    private static Dictionary<string, bool> _expandedStates = new();

    private string GetDiagKey() => $"{Diagnostic.Timestamp}_{Diagnostic.GetHashCode()}";

    private void ToggleExpand()
    {
        var key = GetDiagKey();
        if (_expandedStates.ContainsKey(key))
            _expandedStates[key] = !_expandedStates[key];
        else
            _expandedStates[key] = false;
        StateHasChanged();
    }

    private string SerializeArguments(AIFunctionArguments args)
    {
        return System.Text.Json.JsonSerializer.Serialize(
            args as object,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }
}