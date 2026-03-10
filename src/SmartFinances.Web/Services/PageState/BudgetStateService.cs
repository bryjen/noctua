using SmartFinances.Web.Components.Charts.DoughnutChart;

namespace SmartFinances.Web.Services.PageState;

public class BudgetStateService
{
    private DoughnutChartSelection? _selectedSubcategory;

    public int Month
    {
        get;
        set
        {
            if (field != value)
            {
                field = Math.Clamp(value, 1, 12);
                MonthChanged?.Invoke();
            }
        }
    } = DateTime.Today.Month;

    public int Year
    {
        get;
        set
        {
            if (field != value)
            {
                field = Math.Clamp(value, 1900, 9999);
                YearChanged?.Invoke();
            }
        }
    } = DateTime.Today.Year;

    public string? SelectedCategory
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                _selectedSubcategory = null; // Reset subcategory when category changes
                CategoryChanged?.Invoke();
            }
        }
    }

    public DoughnutChartSelection? SelectedSubcategory
    {
        get => _selectedSubcategory;
        set
        {
            if (_selectedSubcategory != value)
            {
                _selectedSubcategory = value;
                SubcategoryChanged?.Invoke();
            }
        }
    }

    public string ActiveTab
    {
        get;
        set => field = value ?? "all";
    } = "all";

    public string ActiveView
    {
        get;
        set => field = value ?? "card";
    } = "card";

    public event Action? MonthChanged;
    public event Action? YearChanged;
    public event Action? CategoryChanged;
    public event Action? SubcategoryChanged;

    public void SetMonthYear(int month, int year)
    {
        Month = month;
        Year = year;
    }

    public void ClearSelection()
    {
        SelectedCategory = null;
        SelectedSubcategory = null;
    }
}
