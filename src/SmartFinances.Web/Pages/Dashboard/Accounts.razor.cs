using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.User.Context;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Pages.Dashboard;

public partial class Accounts : ComponentBase, IAsyncDisposable
{
    [Inject] private IUserContext UserContext { get; set; } = null!;
    [Inject] private PlaidAccountService PlaidAccountService { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private IJSObjectReference? _module;
    private DotNetObjectReference<Accounts>? _dotNetRef;
    private Guid _userId;

    protected bool IsLinked { get; set; }
    protected bool IsConnecting { get; set; }
    protected bool IsPlaidLoading { get; set; }
    protected string? PlaidErrorMessage { get; set; }
    protected List<LinkedAccountView> LinkedAccounts { get; set; } = [];

    protected override async Task OnInitializedAsync()
    {
        _userId = await UserContext.GetCurrentUserIdAsync();
        IsLinked = await PlaidAccountService.IsLinkedAsync(_userId);
        if (IsLinked)
        {
            IsPlaidLoading = true;
            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId);
            IsPlaidLoading = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _module = await JS.InvokeAsync<IJSObjectReference>("import", "./Pages/Dashboard/Accounts.razor.js");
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
            var linkToken = await PlaidAccountService.CreateLinkTokenAsync(_userId);
            await _module.InvokeVoidAsync("openPlaid", linkToken, _dotNetRef);
        }
        catch (Exception ex)
        {
            PlaidErrorMessage = ex.Message;
            IsConnecting = false;
            StateHasChanged();
        }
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
            await PlaidAccountService.LinkAccountAsync(publicToken, _userId, institutionName);
            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId);
            IsLinked = true;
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

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
            await _module.DisposeAsync();
        _dotNetRef?.Dispose();
    }

    /// <summary>
    /// Returns an icon emoji for the given account type
    /// </summary>
    private string GetAccountIcon(string? accountType) => accountType?.ToLowerInvariant() switch
    {
        "checking" => "🏦",
        "savings" => "🏦",
        "credit" => "💳",
        "credit_card" => "💳",
        "investment" => "📈",
        "loan" => "📊",
        "mortgage" => "🏠",
        "money_market" => "💰",
        _ => "💼"
    };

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
}


