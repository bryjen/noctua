using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ShadcnBlazor.Components.Sheet.Models;
using ShadcnBlazor.Components.Sheet.Services;
using SmartFinances.Web.Components;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.User.Context;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Pages.App;

public partial class Accounts : ComponentBase, IAsyncDisposable
{
    [Inject] private IUserContext UserContext { get; set; } = null!;
    [Inject] private PlaidAccountService PlaidAccountService { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private ISheetService SheetService { get; set; } = null!;

    private IJSObjectReference? _module;
    private DotNetObjectReference<Accounts>? _dotNetRef;
    private Guid _userId;
    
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
    protected int? ConfirmingDisconnectItemFk { get; set; }
    private string _searchQuery = string.Empty;
    private readonly HashSet<AccountSubtype> _filterSubtypes = new();
    private readonly HashSet<NetClassification> _filterClassifications = new();

    private readonly List<CategoryNode> _accountTreeNodes = [];

    private bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_searchQuery) ||
        _filterSubtypes.Count > 0 ||
        _filterClassifications.Count > 0;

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
            RebuildAccountTree();
            IsPlaidLoading = false;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _module = await JS.InvokeAsync<IJSObjectReference>("import", "./Pages/App/Accounts.razor.js");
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
            var linkToken = await PlaidAccountService.CreateLinkTokenAsync(_userId);
            await _module.InvokeVoidAsync("openPlaid", cts.Token, linkToken, _dotNetRef);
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
            var cts = GetNewCts();
            var ct = cts.Token;
            await PlaidAccountService.LinkAccountAsync(publicToken, _userId, institutionName, ct);
            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId, ct);
            RebuildAccountTree();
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

    protected void RequestDisconnect(int plaidItemFk)
    {
        ConfirmingDisconnectItemFk = plaidItemFk;
        PlaidErrorMessage = null;
    }

    protected void CancelDisconnect()
    {
        ConfirmingDisconnectItemFk = null;
    }

    protected async Task ConfirmDisconnectAsync()
    {
        if (ConfirmingDisconnectItemFk is null) return;

        IsDisconnecting = true;
        PlaidErrorMessage = null;
        StateHasChanged();

        try
        {
            var cts = GetNewCts();
            var ct = cts.Token;
            await PlaidAccountService.DetachItemRobustAsync(ConfirmingDisconnectItemFk.Value, _userId, ct);
            LinkedAccounts = await PlaidAccountService.GetLinkedAccountsAsync(_userId, ct);
            RebuildAccountTree();
            IsLinked = LinkedAccounts.Count > 0;
        }
        catch (Exception ex)
        {
            PlaidErrorMessage = ex.Message;
        }
        finally
        {
            ConfirmingDisconnectItemFk = null;
            IsDisconnecting = false;
        }

        StateHasChanged();
    }



    private void OnSearchInput(ChangeEventArgs e)
    {
        _searchQuery = e.Value?.ToString() ?? string.Empty;
    }

    private void ClearFilters()
    {
        _searchQuery = string.Empty;
        _filterSubtypes.Clear();
        _filterClassifications.Clear();
        ClearAccountTreeSelection(_accountTreeNodes);
    }

    private Task OnAccountTreeSelectionChanged(List<string> selectedKeys)
    {
        _filterSubtypes.Clear();
        foreach (var key in selectedKeys)
        {
            if (Enum.TryParse<AccountSubtype>(key, out var subtype))
            {
                _filterSubtypes.Add(subtype);
            }
        }

        StateHasChanged();
        return Task.CompletedTask;
    }

    private void RebuildAccountTree()
    {
        _accountTreeNodes.Clear();

        foreach (var group in LinkedAccounts
                     .GroupBy(a => a.AccountType)
                     .OrderBy(g => g.Key.ToDisplayString()))
        {
            if (group.Key == AccountType.Unknown)
                continue;

            var subtypeNodes = group
                .Select(a => a.AccountSubtype)
                .Distinct()
                .OrderBy(s => s.ToDisplayString())
                .Select(s => new CategoryNode
                {
                    Key = s.ToString(),
                    Title = s == AccountSubtype.Unknown ? "(Unknown)" : s.ToDisplayString(),
                    IsExpanded = false,
                    IsChecked = false
                })
                .ToList();

            _accountTreeNodes.Add(new CategoryNode
            {
                Key = group.Key.ToString(),
                Title = group.Key.ToDisplayString(),
                Children = subtypeNodes,
                IsExpanded = false,
                IsChecked = false
            });
        }

        SyncAccountTreeSelection();
    }

    private void SyncAccountTreeSelection()
    {
        var selected = _filterSubtypes.Select(s => s.ToString()).ToHashSet(StringComparer.Ordinal);
        foreach (var root in _accountTreeNodes)
        {
            SyncNode(root, selected);
        }
    }

    private static void SyncNode(CategoryNode node, HashSet<string> selectedLeafKeys)
    {
        if (node.Children.Count == 0)
        {
            node.IsChecked = selectedLeafKeys.Contains(node.Key);
            return;
        }

        foreach (var child in node.Children)
        {
            SyncNode(child, selectedLeafKeys);
        }

        var childChecked = node.Children.Select(c => c.IsChecked == true).ToList();
        node.IsChecked = childChecked.All(x => x) ? true
                       : childChecked.Any(x => x) ? null
                       : false;
    }

    private static void ClearAccountTreeSelection(IEnumerable<CategoryNode> nodes)
    {
        foreach (var node in nodes)
        {
            node.IsChecked = false;
            if (node.Children.Count > 0)
            {
                ClearAccountTreeSelection(node.Children);
            }
        }
    }

    private IReadOnlyList<LinkedAccountView> GetFilteredAccounts()
    {
        IEnumerable<LinkedAccountView> source = LinkedAccounts;

        var q = _searchQuery.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            source = source.Where(a =>
                ContainsIgnoreCase(a.Name, q) ||
                ContainsIgnoreCase(a.OfficialName, q) ||
                ContainsIgnoreCase(a.InstitutionName, q) ||
                ContainsIgnoreCase(a.Mask, q));
        }

        if (_filterSubtypes.Count > 0)
            source = source.Where(a => _filterSubtypes.Contains(a.AccountSubtype));

        if (_filterClassifications.Count > 0)
            source = source.Where(a => _filterClassifications.Contains(a.Classification));

        return source.ToList();
    }

    private static bool ContainsIgnoreCase(string? haystack, string needle) =>
        !string.IsNullOrEmpty(haystack) && haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);

    private void OnClassificationFilterChanged(NetClassification classification, bool isChecked)
    {
        if (isChecked) _filterClassifications.Add(classification);
        else _filterClassifications.Remove(classification);
    }
    private LinkedAccountView? _selectedAccountForInspection;

    private Task InspectAccountAsync(LinkedAccountView account)
    {
        _selectedAccountForInspection = account;

        var options = new SheetOptions
        {
            Side = SheetSide.Left,
            Size = "35vw"
        };
        var parameters = new SheetParameters
        {
            { nameof(AccountInspectorDialog.Account), account },
            { nameof(SheetOptions), options }
        };

        SheetService.Show<AccountInspectorDialog>(parameters);
        return Task.CompletedTask;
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
}
