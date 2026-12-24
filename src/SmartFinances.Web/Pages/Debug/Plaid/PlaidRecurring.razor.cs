using System.Text.Json;
using Going.Plaid.Entity;
using Going.Plaid.Transactions;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Data;
using SmartFinances.Models.Plaid;
using SmartFinances.Services.Plaid.Infrastructure;

namespace SmartFinances.Web.Pages.Debug.Plaid;

public partial class PlaidRecurring
{
    [Inject] private PlaidClientFactory PlaidClientFactory { get; set; } = null!;
    [Inject] private IDbContextFactory<AppDbContext> DbFactory { get; set; } = null!;

    private List<PlaidItem> _items = [];
    private List<PlaidAccount> _accounts = [];
    private HashSet<string> _selectedAccountIds = [];
    private PlaidItem? _selectedItem;
    private string _selectedItemId = "";
    private bool _loading;
    private string? _error;
    private string? _requestJson;
    private string? _responseJson;
    private TransactionsRecurringGetResponse? _response;
    private string _pfcVersion = "auto";

    private static readonly JsonSerializerOptions _jsonOpts = new() { WriteIndented = true };

    protected override async Task OnInitializedAsync()
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        _items = await db.PlaidItems.OrderBy(i => i.InstitutionName).ToListAsync();
    }

    private async Task OnItemChanged(ChangeEventArgs e)
    {
        _selectedItemId = e.Value?.ToString() ?? "";
        _selectedAccountIds.Clear();
        _accounts = [];
        _response = null;
        _error = null;
        _requestJson = null;
        _responseJson = null;

        if (string.IsNullOrEmpty(_selectedItemId))
        {
            _selectedItem = null;
            return;
        }

        await using var db = await DbFactory.CreateDbContextAsync();
        _selectedItem = await db.PlaidItems.FirstOrDefaultAsync(i => i.PlaidItemId == _selectedItemId);
        if (_selectedItem is null)
        {
            _error = "Selected Plaid item not found in DB.";
            return;
        }

        _accounts = await db.PlaidAccounts
            .Where(a => a.PlaidItemFk == _selectedItem.Id)
            .OrderBy(a => a.Name)
            .ToListAsync();
    }

    private void ToggleAccount(string accountId, ChangeEventArgs e)
    {
        var selected = e.Value is true || string.Equals(e.Value?.ToString(), "true", StringComparison.OrdinalIgnoreCase);
        if (selected)
        {
            _selectedAccountIds.Add(accountId);
        }
        else
        {
            _selectedAccountIds.Remove(accountId);
        }
    }

    private void SelectAllAccounts()
    {
        _selectedAccountIds = _accounts.Select(a => a.PlaidAccountId).ToHashSet();
    }

    private void ClearAccounts()
    {
        _selectedAccountIds.Clear();
    }

    private async Task FetchRecurringAsync()
    {
        if (_selectedItem is null)
        {
            return;
        }

        _loading = true;
        _error = null;
        _response = null;
        _requestJson = null;
        _responseJson = null;
        StateHasChanged();

        try
        {
            var client = PlaidClientFactory.GetClient(_selectedItem.Environment);
            var request = new TransactionsRecurringGetRequest
            {
                AccessToken = _selectedItem.AccessToken,
                AccountIds = _selectedAccountIds.Count > 0 ? _selectedAccountIds.ToList() : null,
                Options = BuildOptions(),
                ShowRawJson = true
            };

            _requestJson = JsonSerializer.Serialize(new
            {
                access_token = MaskToken(_selectedItem.AccessToken),
                account_ids = request.AccountIds,
                options = request.Options is null ? null : new
                {
                    personal_finance_category_version = request.Options.PersonalFinanceCategoryVersion?.ToString()
                }
            }, _jsonOpts);

            var response = await client.TransactionsRecurringGetAsync(request);
            _response = response;

            if (!response.IsSuccessStatusCode || response.Error is not null)
            {
                var errorCode = response.Error?.ErrorCode ?? "unknown_error";
                var message = response.Error?.ErrorMessage ?? "Unknown Plaid error.";
                _error = $"Plaid recurring/get failed [{errorCode}]: {message}";
            }

            _responseJson = !string.IsNullOrWhiteSpace(response.RawJson)
                ? response.RawJson
                : JsonSerializer.Serialize(response, _jsonOpts);
        }
        catch (Exception ex)
        {
            _error = ex.Message;
        }
        finally
        {
            _loading = false;
        }
    }

    private TransactionsRecurringGetRequestOptions? BuildOptions()
    {
        var version = _pfcVersion switch
        {
            "v1" => PersonalFinanceCategoryVersion.V1,
            "v2" => PersonalFinanceCategoryVersion.V2,
            _ => PersonalFinanceCategoryVersion.V2
        };

        return new TransactionsRecurringGetRequestOptions
        {
            PersonalFinanceCategoryVersion = version
        };
    }

    private static string MaskToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return "***";
        }

        if (token.Length <= 8)
        {
            return "***";
        }

        return $"{token[..8]}***";
    }

    public static string AsMasked(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length < 10) return value ?? "";
        return $"{value[..4]}...{value[^4..]}";
    }
}
