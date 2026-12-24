using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ShadcnBlazor.Components.Button;
using ShadcnBlazor.Components.DataTable;
using ShadcnBlazor.Components.Sonner.Services;
using SmartFinances.Web.Components;
using SmartFinances.Web.Components.Sheets;
using SmartFinances.Web.Components.Temp.AlertDialog;
using SmartFinances.Models.Plaid;
using SmartFinances.Services.User.Context;
using SmartFinances.Services.Plaid.Account;
using SmartFinances.Services.Plaid.Parsing;
using SmartFinances.Web.Components.ErrorHandling;

namespace SmartFinances.Web.Pages.Finances;

using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Enums.Shared;

public partial class Accounts : ComponentBase, IAsyncDisposable
{
    [Inject]
    private IUserContext UserContext { get; set; } = null!;
    [Inject]
    private PlaidAccountService PlaidAccountService { get; set; } = null!;
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;
    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;
    [Inject]
    private NoctuaSonnerService Sonnner { get; set; } = null!;

    private IJSObjectReference? _module;
    private DotNetObjectReference<Accounts>? _dotNetRef;
    private Guid _userId;
    private AccountInspectorSheet _accountInspectorSheet = null!;
    private DataTable<LinkedAccountView>? _accountsTableRef;

    private CancellationTokenSource? _cts;
    private CancellationToken CancellationToken => _cts?.Token ?? default;

    private CancellationTokenSource GetNewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        return _cts;
    }

    protected bool IsLinked { get; set; }
    protected bool IsConnecting { get; set; }
    protected bool IsPlaidLoading { get; set; }
    protected bool IsDisconnecting { get; set; }
    protected string? PlaidErrorMessage { get; set; }
    protected List<LinkedAccountView> LinkedAccounts { get; set; } = [];

    private LinkedAccountView? _selectedAccountForInspection;

    protected override async Task OnInitializedAsync()
    {
        var cts = GetNewCts();
        var ct = cts.Token;

        _userId = await UserContext.GetCurrentUserIdAsync();
        IsLinked = await PlaidAccountService.IsLinkedAsync(_userId, ct);
        if (IsLinked)
        {
            IsPlaidLoading = true;
            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId, ct);
            IsPlaidLoading = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _module = await JsRuntime.InvokeAsync<IJSObjectReference>("import", "./Pages/Finances/Accounts.razor.js");
        _dotNetRef = DotNetObjectReference.Create(this);
        StateHasChanged();
    }

    protected async Task ConnectBankAsync()
    {
        if (_module is null || _dotNetRef is null) return;
        PlaidErrorMessage = null;
        IsConnecting = true;
        try
        {
            var cts = GetNewCts();
            var ct = cts.Token;
            await Sonnner.Show("Connecting accounts", cancellationToken: ct);
            var linkToken = await PlaidAccountService.CreateLinkTokenAsync(_userId);
            await _module.InvokeVoidAsync("openPlaid", ct, linkToken, _dotNetRef);
        }
        catch (Exception ex)
        {
            PlaidErrorMessage = ex.Message;
            IsConnecting = false;
            StateHasChanged();
        }
    }

    protected async Task ConnectSandboxAsync()
    {
        PlaidErrorMessage = null;
        IsConnecting = true;
        IsPlaidLoading = true;
        StateHasChanged();

        try
        {
            var cts = GetNewCts();
            var ct = cts.Token;
            await Sonnner.Show("Connecting sandbox accounts", cancellationToken: ct);
            await PlaidAccountService.LinkSandboxAccountAsync(_userId, ct);
            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId, ct);
            IsLinked = true;
            await Sonnner.Show($"Sandbox account{Plural(LinkedAccounts.Count)} connected", cancellationToken: ct);
        }
        catch (Exception ex)
        {
            PlaidErrorMessage = ex.Message;
        }
        finally
        {
            IsConnecting = false;
            IsPlaidLoading = false;
        }

        StateHasChanged();
    }

    [JSInvokable]
    public async Task OnPlaidSuccess(string publicToken, string? institutionName)
    {
        IsConnecting = false;
        IsPlaidLoading = true;
        PlaidErrorMessage = null;
        StateHasChanged();

        try
        {
            var cts = GetNewCts();
            var ct = cts.Token;
            await PlaidAccountService.LinkAccountAsync(publicToken, _userId, institutionName, ct);
            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId, ct);
            IsLinked = true;
            await Sonnner.Show($"Account{Plural(LinkedAccounts.Count)} connected", cancellationToken: ct);
        }
        catch (Exception ex)
        {
            PlaidErrorMessage = ex.Message;
        }
        finally
        {
            IsPlaidLoading = false;
        }

        StateHasChanged();
    }

    [JSInvokable]
    public Task OnPlaidExit(string? errorCode, string? errorMessage)
    {
        IsConnecting = false;
        if (errorCode is not null)
            PlaidErrorMessage = errorMessage ?? errorCode;
        StateHasChanged();
        return Task.CompletedTask;
    }

    protected async Task ConfirmDisconnectAsync()
    {
        if (LinkedAccounts.Count == 0) return;

        IsDisconnecting = true;
        PlaidErrorMessage = null;
        StateHasChanged();

        try
        {
            var cts = GetNewCts();
            var ct = cts.Token;
            await Sonnner.Show($"Disconnecting all account{Plural(LinkedAccounts.Count)}", cancellationToken: ct);

            // Disconnect all items
            foreach (var item in LinkedAccounts.DistinctBy(a => a.PlaidItemFk))
            {
                await PlaidAccountService.DetachItemRobustAsync(item.PlaidItemFk, _userId, ct);
            }

            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId, ct);
            IsLinked = LinkedAccounts.Count > 0;
            await Sonnner.Show("All accounts disconnected", cancellationToken: ct);
        }
        catch (Exception ex)
        {
            PlaidErrorMessage = ex.Message;
        }
        finally
        {
            IsDisconnecting = false;
        }

        StateHasChanged();
    }

    private Task InspectAccountAsync(LinkedAccountView account)
    {
        _selectedAccountForInspection = account;
        return _accountInspectorSheet.OpenAsync(account);
    }
    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();

        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Ignore disposal during circuit disconnect.
            }
        }

        _dotNetRef?.Dispose();
    }

    /// <summary>
    /// Returns an icon emoji for the given account type
    /// </summary>
    private static string GetAccountIconKey(string? type, string? subtype)
    {
        var raw = (subtype ?? type ?? string.Empty).Trim().ToLowerInvariant();
        raw = raw.Replace(" ", "_").Replace("-", "_");
        return raw;
    }

    /// <summary>
    /// Formats account type and subtype for display
    /// </summary>
    private string FormatAccountType(string? type, string? subtype)
    {
        var formatted = type?.Replace("_", " ") ?? "Unknown";
        if (!string.IsNullOrEmpty(subtype))
            formatted += $" • {subtype.Replace("_", " ")}";
        return formatted;
    }

    private static string Plural(int count) => count == 0 ? "" : "s";
}


