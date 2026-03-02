using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SmartFinances.Web.Components.Layout;

public partial class Header : ComponentBase, IAsyncDisposable
{
    [Inject] private IJSRuntime JS { get; set; } = null!;

    [Parameter] public bool Collapsed { get; set; }
    [Parameter] public EventCallback ToggleNav { get; set; }

    [Parameter] public bool RightCollapsed { get; set; } = true;
    [Parameter] public EventCallback OnToggleRight { get; set; }

    private IJSObjectReference? _module;
    private bool _isDark = true;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        _module = await JS.InvokeAsync<IJSObjectReference>(
            "import", "./Components/Layout/Header.razor.js");

        var theme = await _module.InvokeAsync<string>("initialize");
        _isDark = theme == "dark";
        StateHasChanged();
    }

    protected async Task ToggleTheme()
    {
        _isDark = !_isDark;
        if (_module is not null)
            await _module.InvokeVoidAsync("applyTheme", _isDark);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;
        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException) { /* circuit already gone, safe to ignore */ }
    }
}
