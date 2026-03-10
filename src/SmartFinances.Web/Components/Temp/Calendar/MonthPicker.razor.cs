using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.Shared;

namespace SmartFinances.Web.Components.Temp.Calendar;

public partial class MonthPicker : ShadcnComponentBase
{
    [Parameter] public int Month { get; set; } = DateTime.Today.Month;
    [Parameter] public EventCallback<int> MonthChanged { get; set; }

    [Parameter] public int Year { get; set; } = DateTime.Today.Year;
    [Parameter] public EventCallback<int> YearChanged { get; set; }

    [Parameter] public DatePickerSize Size { get; set; } = DatePickerSize.Md;
    [Parameter] public bool Disabled { get; set; }

    // Optional guardrails for consumers that want a bounded year range.
    [Parameter] public int? MinYear { get; set; }
    [Parameter] public int? MaxYear { get; set; }

    private bool _open;
    private int _viewYear = DateTime.Today.Year;

    private static readonly string[] _monthLabels =
    [
        "Jan", "Feb", "Mar", "Apr",
        "May", "Jun", "Jul", "Aug",
        "Sep", "Oct", "Nov", "Dec"
    ];

    protected override void OnParametersSet()
    {
        var normalizedYear = NormalizeYear(Year);
        _viewYear = normalizedYear;
    }

    private int NormalizeMonth(int month) => Math.Clamp(month, 1, 12);

    private int NormalizeYear(int year)
    {
        var min = MinYear ?? 1;
        var max = MaxYear ?? 9999;
        return Math.Clamp(year, min, max);
    }

    private bool IsMonthDisabled(int month, int year)
    {
        if (MinYear.HasValue && year < MinYear.Value) return true;
        if (MaxYear.HasValue && year > MaxYear.Value) return true;
        return month is < 1 or > 12;
    }

    private async Task SelectMonth(int month)
    {
        var normalizedMonth = NormalizeMonth(month);
        var normalizedYear = NormalizeYear(_viewYear);

        await MonthChanged.InvokeAsync(normalizedMonth);
        await YearChanged.InvokeAsync(normalizedYear);

        _open = false;
    }

    private void PrevYear()
    {
        if (MinYear.HasValue && _viewYear <= MinYear.Value) return;
        _viewYear--;
    }

    private void NextYear()
    {
        if (MaxYear.HasValue && _viewYear >= MaxYear.Value) return;
        _viewYear++;
    }

    private string TriggerText =>
        $"{_monthLabels[NormalizeMonth(Month) - 1]} {NormalizeYear(Year)}";

    private string SizeClasses => Size switch
    {
        DatePickerSize.Sm => "h-6 px-2 py-0.5 text-xs",
        DatePickerSize.Lg => "h-9 px-3 py-2 text-base",
        _                 => "h-7 px-2.5 py-1 text-sm",
    };

    private string TriggerClass => MergeCss(
        $"inline-flex items-center gap-1.5 w-[280px] justify-start text-left font-normal rounded-md border border-input bg-input/30 shadow-xs transition-all duration-200 outline-none cursor-pointer focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 {SizeClasses}");

    private string ContainerClass => CalendarStyles.BuildContainer(classes => MergeCssNoUserClass(classes));
    private string HeaderClass => CalendarStyles.BuildHeader(classes => MergeCssNoUserClass(classes));
    private string NavButtonClass => CalendarStyles.BuildNavButton(classes => MergeCssNoUserClass(classes));
    private string MonthLabelClass => CalendarStyles.BuildMonthLabel(classes => MergeCssNoUserClass(classes));
    private string MonthGridClass => CalendarStyles.BuildMonthGrid(classes => MergeCssNoUserClass(classes));
}
