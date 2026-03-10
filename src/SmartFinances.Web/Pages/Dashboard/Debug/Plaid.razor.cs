using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Pages.Dashboard.Debug;

public partial class Plaid : ComponentBase, IAsyncDisposable
{
    private IJSObjectReference? _module;
    private DotNetObjectReference<Plaid>? _dotNetReference;

    [Inject] private IJSRuntime JS { get; set; } = null!;
    [Inject] private PlaidDebugFlowService PlaidDebugFlowService { get; set; } = null!;
    [Inject] private IWebHostEnvironment Environment { get; set; } = null!;
    [Inject] private IConfiguration Configuration { get; set; } = null!;

    private string? _accessToken;
    private string? _itemId;

    protected bool IsCreatingLinkToken { get; set; }
    protected bool IsFetchingTransactions { get; set; }
    protected string? ErrorMessage { get; set; }
    protected string? StatusMessage { get; set; }
    protected PlaidDebugFlowResult? Result { get; set; }

    protected string CurrentEnvironment => Environment.EnvironmentName;
    protected string PlaidEnvironmentLabel => Configuration.GetValue<string>("Plaid:Environment") ?? "(not configured)";

    protected bool CanConnect => !IsCreatingLinkToken && !IsFetchingTransactions && _module is not null;
    protected bool CanResync => !IsFetchingTransactions && _accessToken is not null;
    protected string ConnectButtonText => IsCreatingLinkToken ? "Preparing Link..." : "Connect Plaid";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        _module = await JS.InvokeAsync<IJSObjectReference>("import", "./Pages/Debug/Plaid.razor.js");
        _dotNetReference = DotNetObjectReference.Create(this);

        await InvokeAsync(StateHasChanged);
    }

    protected async Task ConnectPlaidAsync()
    {
        if (_module is null || _dotNetReference is null || IsCreatingLinkToken || IsFetchingTransactions)
            return;

        ErrorMessage = null;
        StatusMessage = null;
        Result = null;

        IsCreatingLinkToken = true;
        try
        {
            var linkToken = await PlaidDebugFlowService.CreateLinkTokenForDebugAsync();
            await _module.InvokeVoidAsync("openPlaid", linkToken, _dotNetReference);
            StatusMessage = "Plaid Link opened. Complete the flow to fetch transactions.";
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsCreatingLinkToken = false;
        }
    }

    [JSInvokable]
    public async Task OnPlaidSuccess(string publicToken)
    {
        if (IsFetchingTransactions)
            return;

        ErrorMessage = null;
        StatusMessage = "Plaid Link success. Exchanging token and syncing transactions...";
        IsFetchingTransactions = true;

        try
        {
            Result = await PlaidDebugFlowService.ExchangeAndFetchTransactionsAsync(publicToken);
            _accessToken = Result.AccessToken;
            _itemId = Result.ItemId;
            StatusMessage = $"Sync complete. Added {Result.AddedCount}, modified {Result.ModifiedCount}, removed {Result.RemovedCount}.";
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsFetchingTransactions = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task ResyncAsync()
    {
        if (_accessToken is null || _itemId is null || IsFetchingTransactions)
            return;

        ErrorMessage = null;
        StatusMessage = "Re-syncing transactions...";
        IsFetchingTransactions = true;

        try
        {
            Result = await PlaidDebugFlowService.ResyncTransactionsAsync(_accessToken, _itemId, Result?.Cursor);
            StatusMessage = $"Re-sync complete. Added {Result.AddedCount}, modified {Result.ModifiedCount}, removed {Result.RemovedCount}.";
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsFetchingTransactions = false;
        }
    }

    [JSInvokable]
    public Task OnPlaidExit(string? errorCode, string? errorMessage)
    {
        if (!string.IsNullOrWhiteSpace(errorCode) || !string.IsNullOrWhiteSpace(errorMessage))
        {
            ErrorMessage = $"Plaid Link exited with error [{errorCode ?? "unknown"}]: {errorMessage ?? "No message."}";
            StatusMessage = null;
            return InvokeAsync(StateHasChanged);
        }

        StatusMessage = "Plaid Link closed.";
        return InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Ignore when circuit is gone.
            }
        }

        _dotNetReference?.Dispose();
    }
}
