using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SmartFinances.Services.Plaid.Account;
using SmartFinances.Services.Plaid.Sync;
using SmartFinances.Services.User;
using SmartFinances.Services.User.Context;

namespace SmartFinances.Web.Pages.Onboarding;

public partial class Onboarding : ComponentBase, IAsyncDisposable
{
    [Inject] private IUserContext UserContext          { get; set; } = null!;
    [Inject] private PlaidAccountService PlaidAccount  { get; set; } = null!;
    [Inject] private PlaidTransactionSyncService Sync  { get; set; } = null!;
    [Inject] private OnboardingService OnboardingSvc   { get; set; } = null!;
    [Inject] private NavigationManager Nav             { get; set; } = null!;
    [Inject] private IJSRuntime JS                     { get; set; } = null!;

    // ── State ─────────────────────────────────────────────────────────────
    private Guid   _userId;
    private Step   _currentStep = Step.Link;
    private string _errorMessage = string.Empty;

    // Step: Link
    private bool   _isConnecting;

    // Step: Sync
    private bool   _isSyncing;
    private int    _transactionsSynced;

    // JS module
    private IJSObjectReference?          _module;
    private DotNetObjectReference<Onboarding>? _dotNetRef;

    // ──────────────────────────────────────────────────────────────────────
    protected override async Task OnInitializedAsync()
    {
        _userId = await UserContext.GetCurrentUserIdAsync();

        // Resume from partway through if the user previously linked but never synced.
        var status = await OnboardingSvc.GetStatusAsync(_userId);

        if (status.IsComplete)
        {
            Nav.NavigateTo("/overview");
            return;
        }

        if (status.HasLinkedAccount && !status.HasSyncedTransactions)
            _currentStep = Step.Sync;
        else if (status.HasLinkedAccount && status.HasSyncedTransactions)
            _currentStep = Step.Done;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _module    = await JS.InvokeAsync<IJSObjectReference>("import", "./Pages/Onboarding/Onboarding.razor.js");
        _dotNetRef = DotNetObjectReference.Create(this);

        // Auto-start sync if the user already linked on a previous session.
        if (_currentStep == Step.Sync)
        {
            await StartSyncAsync();
        }
    }

    // ── Step 1: Link ──────────────────────────────────────────────────────
    protected async Task OpenPlaidAsync()
    {
        if (_module is null || _dotNetRef is null) return;
        _errorMessage  = string.Empty;
        _isConnecting  = true;
        StateHasChanged();

        try
        {
            var linkToken = await PlaidAccount.CreateLinkTokenAsync(_userId);
            await _module.InvokeVoidAsync("openPlaid", linkToken, _dotNetRef);
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
            _isConnecting = false;
            StateHasChanged();
        }
    }

    protected async Task LinkSandboxAsync()
    {
        _errorMessage  = string.Empty;
        _isConnecting  = true;
        StateHasChanged();

        try
        {
            await PlaidAccount.LinkSandboxAccountAsync(_userId);
            await OnboardingSvc.SetLinkedAsync(_userId);
            _currentStep = Step.Sync;
            StateHasChanged();
            
            // Give Plaid sandbox a bit of time to provision the test transactions
            await Task.Delay(3000);
            await StartSyncAsync();
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
            _isConnecting = false;
            StateHasChanged();
        }
    }

    [JSInvokable]
    public async Task OnPlaidSuccess(string publicToken, string? institutionName)
    {
        _isConnecting = false;
        _errorMessage = string.Empty;
        StateHasChanged();

        try
        {
            await PlaidAccount.LinkAccountAsync(publicToken, _userId, institutionName);
            await OnboardingSvc.SetLinkedAsync(_userId);
            _currentStep = Step.Sync;
            StateHasChanged();
            await StartSyncAsync();
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
            StateHasChanged();
        }
    }

    [JSInvokable]
    public Task OnPlaidExit(string? errorCode, string? errorMessage)
    {
        _isConnecting = false;
        if (errorCode is not null)
            _errorMessage = errorMessage ?? errorCode;
        StateHasChanged();
        return Task.CompletedTask;
    }

    // ── Step 2: Sync ──────────────────────────────────────────────────────
    protected async Task StartSyncAsync()
    {
        _isSyncing    = true;
        _errorMessage = string.Empty;
        StateHasChanged();

        try
        {
            var result = await Sync.SyncTransactionsAsync(_userId, "Onboarding");
            _transactionsSynced = result.Added;

            await OnboardingSvc.SetSyncedAsync(_userId);
            await OnboardingSvc.CompleteOnboardingAsync(_userId);

            _currentStep = Step.Done;
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _isSyncing = false;
        }

        StateHasChanged();
    }

    // ── Step 3: Done ──────────────────────────────────────────────────────
    protected void GoToDashboard() => Nav.NavigateTo("/overview");

    // ──────────────────────────────────────────────────────────────────────
    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); }
            catch (JSDisconnectedException) { /* ignore */ }
        }
        _dotNetRef?.Dispose();
    }

    protected enum Step { Link, Sync, Done }
}
