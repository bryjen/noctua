using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using ShadcnBlazor.Components.Select;
using ShadcnBlazor.Components.Select.Base;
using SmartFinances.Models.Transactions;
using SmartFinances.Web.Pages.Finances.Transactions.Components.Filter.Models;
using SmartFinances.Web.Pages.Finances.Transactions.Components.Filter.Services;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components.Filter;

public partial class FilterInput : SelectBase<Option>
{
#region Fields & Properties
    private string _rawText = string.Empty;
    private bool _preventNavigation = false;
    /// <summary>Maps display text to actual option ID for resolving filter values.</summary>
    private Dictionary<string, string> _selectedOptions = [];

    [Parameter]
    public List<Transaction> Transactions { get; set; } = [];

    [Parameter]
    public Dictionary<string, string> AccountLookup { get; set; } = [];

    [Parameter]
    public EventCallback<Expression<Func<Transaction, bool>>?> FilterChanged { get; set; }

    public string RawText => _rawText.Trim();
    public async Task ClearRawText()
    {
        _rawText = string.Empty;
        await EmitFilterAsync();
    }

    private bool QueryMode => TextUtils.HasTrailingColon(_rawText);
#endregion

#region Lifecycle
    private void HandleFocus()
    {
        _open = true;
    }

    private void HandleBlur()
    {
        _open = false;
        // Logic for when focus is lost
    }
#endregion

#region Node Rendering
    protected override List<SelectDeclarativeNode> GetRenderNodes()
    {
        // we don't consult the registry

        List<SelectDeclarativeNode> nodes;
        if (QueryMode)
        {
            var currentTokenTokens = TextUtils.GetCurrentToken(_rawText).Split(':');
            string filterToken = currentTokenTokens[0]; string queryToken = currentTokenTokens[1];
            var filterKey = new FilterOption(filterToken.Trim());

            if (!FilterOptions.TryGetValue(filterKey, out var lazyQueryValues))
            {
                nodes = [];
            }
            else
            {
                var queryValues = lazyQueryValues.Value;
                var asRenderableNodes = queryValues
                    .Select(n => n.ToNode())
                    .AsQueryable();
                if (queryToken != string.Empty)
                    asRenderableNodes = asRenderableNodes.Where(n =>
                        n.Kind == SelectNodeKind.Item
                        && n.Text.Contains(queryToken, StringComparison.OrdinalIgnoreCase));
                nodes = asRenderableNodes.ToList();
            }
        }
        else
        {
            var optionsRaw = FilterOptions.Select(o => o.Key).ToList();
            var asRenderableNodes = optionsRaw
                .Select(n => n.ToNode())
                .AsQueryable();
            var filterStr = TextUtils.GetCurrentToken(_rawText);
            if (filterStr != string.Empty)
                asRenderableNodes = asRenderableNodes.Where(n =>
                    n.Kind == SelectNodeKind.Item
                    && n.Text.Contains(filterStr, StringComparison.OrdinalIgnoreCase));
            nodes = asRenderableNodes.ToList();
        }

        return nodes;
    }
#endregion

#region Configuration
    private Dictionary<FilterOption, Lazy<List<QueryOption>>> FilterOptions =>
        FilterConfig.Registry.ToDictionary(
            kvp => new FilterOption(kvp.Key),
            kvp => new Lazy<List<QueryOption>>(() => kvp.Value.BuildOptions(Transactions, AccountLookup))
        );
#endregion

#region Styling
    private string GetOptionClass(bool isSelected, bool isActive, bool isDisabled)
    {
        var selectedClasses = isSelected ? "bg-primary/20 ring-1 ring-inset ring-primary" : string.Empty;
        var activeClasses = isActive ? "duration-0 bg-primary/10" : string.Empty;
        var disabledClasses = isDisabled ? "cursor-not-allowed opacity-50" : string.Empty;
        var baseClasses = string.Join(" ", [
            "relative flex w-full items-center gap-2 rounded-sm pr-8 pl-2 py-1.5 text-sm",
            "outline-hidden select-none focus:bg-primary/20 focus:ring-1 focus:ring-primary transition-colors",
        ]);
        var interactiveClasses = isDisabled ? string.Empty : "cursor-default";
        return MergeCss(activeClasses, selectedClasses, disabledClasses, interactiveClasses, baseClasses);
    }
#endregion

#region Search & Selection
    protected override bool IsSelected(SelectDeclarativeNode node)
    {
        return false;
    }

    /// <summary>Updates the filter text and reopens the list when typing.</summary>
    private async Task HandleSearchInput(ChangeEventArgs e)
    {
        _rawText = e.Value?.ToString() ?? string.Empty;

        if (!_open)
        {
            _open = true;
        }

        // After filtering, always point active to the first visible match.
        EnsureActiveOnOpen();
        await EmitFilterAsync();
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Routes keyboard events from the input. Printable characters are left to the browser
    /// so they appear in the input; only navigation keys are forwarded to the base handler.
    /// </summary>
    private async Task HandleComboboxKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "ArrowUp" || e.Key == "ArrowDown")
            _preventNavigation = true;
        else
            _preventNavigation = false;

        // Single printable character → let @oninput handle it, don't interfere.
        if (e.Key.Length == 1 && !char.IsControl(e.Key[0]))
            return;

        // Prevent form submission on Enter when combobox is focused
        if (e.Key == "Enter")
        {
            await JsRuntime.InvokeVoidAsync("eval", "event.preventDefault()");
        }

        await HandleTriggerKeyDown(e);
    }

    /// <inheritdoc />
    protected override async Task OnItemSelectAsync(int idx, Option? opt)
    {
        if (opt is null)
            return;

        _rawText = QueryMode
            ? $"{TextUtils.RemoveCurrentToken(_rawText)}{opt.Text} "
            : $"{TextUtils.RemoveCurrentToken(_rawText)} {opt.Text}:";

        // Store mapping of display text to actual ID for later resolution
        if (opt is QueryOption queryOpt)
            _selectedOptions[queryOpt.Text] = queryOpt.OptionId;

        SetActiveIndex(0);
        await EmitFilterAsync();
    }

    private async Task EmitFilterAsync()
    {
        var tokens = _rawText
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Contains(':'))
            .ToList();

        Expression<Func<Transaction, bool>>? combined = null;
        foreach (var token in tokens)
        {
            var parts = token.Split(':', 2);
            var key = parts[0].Trim();
            var displayValue = parts[1].Trim();

            if (string.IsNullOrEmpty(displayValue))
                continue;

            if (!FilterConfig.Registry.TryGetValue(key, out var entry))
                continue;

            // Resolve display text to actual ID. For account filter, lookup selected options.
            // Falls back to display value if not found (for manually typed filters).
            var actualValue = key == "account" && _selectedOptions.TryGetValue(displayValue, out var id)
                ? id
                : displayValue;

            var predicate = entry.BuildPredicate(actualValue);
            combined = combined is null ? predicate : combined.AndAlso(predicate);
        }

        await FilterChanged.InvokeAsync(combined);
    }
#endregion
}

static class ExpressionExtensions
{
    public static Expression<Func<T, bool>> AndAlso<T>(
        this Expression<Func<T, bool>> left,
        Expression<Func<T, bool>> right)
    {
        var param = left.Parameters[0];
        var body = Expression.AndAlso(
            left.Body,
            Expression.Invoke(right, param)
        );
        return Expression.Lambda<Func<T, bool>>(body, param);
    }
}
