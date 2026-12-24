using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using SmartFinances.Models.Enums.Transactions;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Transactions;
using SmartFinances.Services.User.Context;
using SmartFinances.Web.Components.ErrorHandling;
using SmartFinances.Web.Components.Sheets;
using SmartFinances.Web.Components.Sheets.Forms;

namespace SmartFinances.Web.Pages.Finances.Subscriptions.Views;

public partial class RecurringTransactionView : ComponentBase
{
    [Inject]
    public required NavigationManager NavigationManager { get; set; }
    [Inject]
    public required RecurringTransactionService RecurringTransactionService { get; set; }
    [Inject]
    public required TransactionService TransactionService { get; set; }
    [Inject]
    public required IUserContext UserContext { get; set; }

    [Inject]
    public required NoctuaSonnerService Sonner { get; set; }

    [Parameter]
    public string? StreamId { get; set; }

    private Transaction? _selectedTransactionForInspection;
    private TransactionInspectorSheet _transactionInspector = null!;

    private RecurringTransaction? _recurringTransaction;
    private List<Transaction> _transactions = new();
    private DataTable<Transaction>? _tableRef;

    private RecurringTransactionSheetForm _drawer = null!;

    private async Task ShowForm()
    {
        if (_recurringTransaction is null)
            return;

        var modified = await _drawer.ShowEditorAsync(_recurringTransaction);
        if (modified)
        {
            await Sonner.InHousePromiseAsync(Task.Run(async () =>
            {
                if (_recurringTransaction.Source is RecurringSource.PlaidDetected)
                    _recurringTransaction.Source = RecurringSource.PlaidUserEdited;
                
                await RecurringTransactionService.UpdateAsync(_recurringTransaction);
            }), "Saving changes", "Changes saved");

        }
    }

    private Task InspectTransactionAsync(Transaction transaction)
    {
        _selectedTransactionForInspection = transaction;
        return _transactionInspector.OpenAsync(transaction);
    }

    protected override async Task OnInitializedAsync()
    {
        if (string.IsNullOrEmpty(StreamId))
            return;

        var userId = await UserContext.GetCurrentUserIdAsync();
        if (userId == Guid.Empty)
            return;

        // Fetch recurring transaction by Plaid Stream ID
        _recurringTransaction = await RecurringTransactionService.GetByPlaidStreamIdAsync(StreamId);
        if (_recurringTransaction == null)
            return;

        // Fetch all transactions for this user
        var allTransactions = await TransactionService.GetAllOrderedAsync(userId);
        if (allTransactions.Count > 0)
        {
            // Filter transactions by:
            // 1. Same Plaid account
            // 2. Description contains merchant name OR matches description pattern
            // 3. Amount is within reasonable range of recurring amount (±50%)
            var minAmount = _recurringTransaction.AverageAmount * 0.5m;
            var maxAmount = _recurringTransaction.AverageAmount * 1.5m;

            _transactions = allTransactions
                .Where(t => t.PlaidAccountId == _recurringTransaction.PlaidAccountId &&
                            (t.Description?.Contains(_recurringTransaction.MerchantName ?? "", StringComparison.OrdinalIgnoreCase) ?? false ||
                                Math.Abs(t.Amount) >= minAmount && Math.Abs(t.Amount) <= maxAmount))
                .ToList();
        }

        StateHasChanged();
    }

    private async Task DeleteRecurringTransaction()
    {
        var delteTask = Task.Run(async () =>
        {
            var userId = await UserContext.GetCurrentUserIdAsync();
            if (userId == Guid.Empty || _recurringTransaction == null)
                throw new InvalidOperationException("Authentication failed");
            var deleted = await RecurringTransactionService.DeleteAsync(_recurringTransaction.Id, userId);
            if (!deleted)
                throw new Exception("Failed to delete recurring transaction");
        });
        await Sonner.InHousePromiseAsync(
            delteTask,
            loadingMsg: "Deleting recurring transaction",
            successMsg: "Successfully deleted, you will be redirected soon");

        // ui magic
        _recurringTransaction = null;
        await InvokeAsync(StateHasChanged);
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        await Sonner.Dismiss();
        NavigationManager.NavigateTo("subscriptions");
    }

    private bool _starButtonDisabled = false;
    private async Task StarButtonPressed()
    {
        if (_recurringTransaction is null)
            return;

        if (_starButtonDisabled)
            return;

        _starButtonDisabled = true;
        await InvokeAsync(StateHasChanged);

        var txt = !_recurringTransaction.Starred ? "starred" : "unstarred";  // invert for next state
        await Sonner.InHousePromiseAsync(Task.Run(async () =>
        {
            _recurringTransaction.Starred = !_recurringTransaction.Starred;
            await RecurringTransactionService.UpdateAsync(_recurringTransaction);
        }), "Saving changes", $"Subscription {txt}");
        
        _starButtonDisabled = false;
        await InvokeAsync(StateHasChanged);
    }
}