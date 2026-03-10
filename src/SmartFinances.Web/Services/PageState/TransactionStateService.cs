namespace SmartFinances.Web.Services.PageState;

public class TransactionStateService
{
    private static readonly IReadOnlyList<string> DefaultVisibleColumns =
    [
        "date", "description", "account", "type", "amount", "balance", "confidence"
    ];

    private IReadOnlyList<string> _visibleColumns = DefaultVisibleColumns;

    public string ActiveTab
    {
        get;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? "transactions" : value;
            if (field != normalized)
            {
                field = normalized;
                ActiveTabChanged?.Invoke();
            }
        }
    } = "transactions";

    public string SearchQuery
    {
        get;
        set
        {
            var normalized = value ?? string.Empty;
            if (field != normalized)
            {
                field = normalized;
                SearchQueryChanged?.Invoke();
            }
        }
    } = string.Empty;

    public string? SelectedAccountId
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                SelectedAccountChanged?.Invoke();
            }
        }
    }

    public IReadOnlyList<string> VisibleColumns
    {
        get => _visibleColumns;
        private set
        {
            _visibleColumns = value;
            VisibleColumnsChanged?.Invoke();
        }
    }

    public event Action? ActiveTabChanged;
    public event Action? SearchQueryChanged;
    public event Action? SelectedAccountChanged;
    public event Action? VisibleColumnsChanged;

    public void SetVisibleColumns(IReadOnlyList<string> columns)
    {
        var normalized = columns
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalized.Length == 0)
            normalized = DefaultVisibleColumns.ToArray();

        if (_visibleColumns.SequenceEqual(normalized, StringComparer.OrdinalIgnoreCase))
            return;

        VisibleColumns = normalized;
    }

    public void Reset()
    {
        ActiveTab = "transactions";
        SearchQuery = string.Empty;
        SelectedAccountId = null;
        SetVisibleColumns(DefaultVisibleColumns);
    }
}


