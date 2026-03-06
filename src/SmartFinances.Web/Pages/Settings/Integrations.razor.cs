using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SmartFinances.Web.Services;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Pages.Settings;

public partial class Integrations : ComponentBase, IAsyncDisposable
{
    [Inject] private ICurrentUserService CurrentUserService { get; set; } = null!;
    [Inject] private PlaidAccountService PlaidAccountService { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    protected string Provider       { get; set; } = "claude";
    protected string ApiKey         { get; set; } = string.Empty;
    protected string Model          { get; set; } = string.Empty;
    protected bool   AutoEnrichment { get; set; } = true;
    protected bool   ShowApiKey     { get; set; } = false;
    protected string ConnectionStatus { get; set; } = "unconfigured";

    protected string ConnectionDotClass => ConnectionStatus switch
    {
        "valid"   => "bg-green-500",
        "invalid" => "bg-red-500",
        _         => "bg-muted-foreground",
    };

    protected string ConnectionStatusLabel => ConnectionStatus switch
    {
        "valid"   => "Connected",
        "invalid" => "Connection failed",
        _         => "Not configured",
    };

    private IJSObjectReference? _module;
    private DotNetObjectReference<Integrations>? _dotNetRef;
    private int _userId;

    protected bool IsLinked { get; set; }
    protected bool IsConnecting { get; set; }
    protected bool IsPlaidLoading { get; set; }
    protected string? PlaidErrorMessage { get; set; }
    protected List<LinkedAccountView> LinkedAccounts { get; set; } = [];

    protected override async Task OnInitializedAsync()
    {
        _userId = await CurrentUserService.GetCurrentUserIdAsync();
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
        _module = await JS.InvokeAsync<IJSObjectReference>("import", "./Pages/Settings/Integrations.razor.js");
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
}


