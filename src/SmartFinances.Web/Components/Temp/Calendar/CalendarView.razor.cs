using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.Shared;

namespace SmartFinances.Web.Components.Temp.Calendar;

public enum CalendarMode { Single, Range }

internal enum RangeSelectionStep { Idle, SelectingEnd }

public partial class CalendarView : ShadcnComponentBase
{
    [Parameter] public CalendarMode Mode { get; set; } = CalendarMode.Single;

    // Single mode
    [Parameter] public DateOnly? Value { get; set; }
    [Parameter] public EventCallback<DateOnly?> ValueChanged { get; set; }

    // Range mode
    [Parameter] public DateOnly? RangeStart { get; set; }
    [Parameter] public EventCallback<DateOnly?> RangeStartChanged { get; set; }
    [Parameter] public DateOnly? RangeEnd { get; set; }
    [Parameter] public EventCallback<DateOnly?> RangeEndChanged { get; set; }

    // Constraints
    [Parameter] public DateOnly? MinDate { get; set; }
    [Parameter] public DateOnly? MaxDate { get; set; }
    [Parameter] public IEnumerable<DateOnly> DisabledDates { get; set; } = [];
    [Parameter] public bool ShowOutsideDays { get; set; } = true;

    private int _viewYear;
    private int _viewMonth;
    private DateOnly? _hoverDate;
    private RangeSelectionStep _rangeStep = RangeSelectionStep.Idle;

    private static readonly string[] WeekdayLabels = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"];

    protected override void OnInitialized()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        _viewYear = today.Year;
        _viewMonth = today.Month;
    }

    protected override void OnParametersSet()
    {
        // Sync view to selected value on first set
        if (Mode == CalendarMode.Single && Value.HasValue && _viewYear == 0)
        {
            _viewYear = Value.Value.Year;
            _viewMonth = Value.Value.Month;
        }
    }

    private string MonthYearLabel =>
        new DateOnly(_viewYear, _viewMonth, 1).ToString("MMMM yyyy");

    private void PrevMonth()
    {
        if (_viewMonth == 1) { _viewMonth = 12; _viewYear--; }
        else _viewMonth--;
    }

    private void NextMonth()
    {
        if (_viewMonth == 12) { _viewMonth = 1; _viewYear++; }
        else _viewMonth++;
    }

    private IEnumerable<DateOnly?> GetDayCells()
    {
        var firstOfMonth = new DateOnly(_viewYear, _viewMonth, 1);
        var startDayOfWeek = (int)firstOfMonth.DayOfWeek; // 0=Sun
        var daysInMonth = DateTime.DaysInMonth(_viewYear, _viewMonth);

        // Leading days from previous month
        for (int i = startDayOfWeek - 1; i >= 0; i--)
            yield return ShowOutsideDays ? firstOfMonth.AddDays(-i - 1) : (DateOnly?)null;

        // Days of current month
        for (int d = 1; d <= daysInMonth; d++)
            yield return new DateOnly(_viewYear, _viewMonth, d);

        // Trailing days to fill the last row
        var total = startDayOfWeek + daysInMonth;
        var remainder = total % 7 == 0 ? 0 : 7 - (total % 7);
        var lastOfMonth = new DateOnly(_viewYear, _viewMonth, daysInMonth);
        for (int i = 1; i <= remainder; i++)
            yield return ShowOutsideDays ? lastOfMonth.AddDays(i) : (DateOnly?)null;
    }

    internal bool IsDayDisabled(DateOnly d)
    {
        if (MinDate.HasValue && d < MinDate.Value) return true;
        if (MaxDate.HasValue && d > MaxDate.Value) return true;
        if (DisabledDates.Contains(d)) return true;
        return false;
    }

    internal bool IsDaySelected(DateOnly d) =>
        Mode == CalendarMode.Single && Value == d;

    internal bool IsDayToday(DateOnly d) =>
        d == DateOnly.FromDateTime(DateTime.Today);

    internal bool IsRangeStart(DateOnly d) =>
        Mode == CalendarMode.Range && RangeStart == d;

    internal bool IsRangeEnd(DateOnly d) =>
        Mode == CalendarMode.Range && RangeEnd == d;

    internal bool IsDayInRange(DateOnly d)
    {
        if (Mode != CalendarMode.Range) return false;

        var start = RangeStart;
        var end = RangeEnd ?? (_rangeStep == RangeSelectionStep.SelectingEnd ? _hoverDate : null);

        if (!start.HasValue || !end.HasValue) return false;

        var lo = start.Value < end.Value ? start.Value : end.Value;
        var hi = start.Value < end.Value ? end.Value : start.Value;
        return d > lo && d < hi;
    }

    internal void OnDayClick(DateOnly date)
    {
        if (IsDayDisabled(date)) return;

        if (Mode == CalendarMode.Single)
        {
            ValueChanged.InvokeAsync(Value == date ? null : date);
        }
        else
        {
            if (_rangeStep == RangeSelectionStep.Idle)
            {
                RangeStartChanged.InvokeAsync(date);
                RangeEndChanged.InvokeAsync(null);
                _rangeStep = RangeSelectionStep.SelectingEnd;
            }
            else
            {
                if (date < RangeStart)
                {
                    // Clicked before start — make it the new start
                    RangeEndChanged.InvokeAsync(RangeStart);
                    RangeStartChanged.InvokeAsync(date);
                }
                else
                {
                    RangeEndChanged.InvokeAsync(date);
                }
                _rangeStep = RangeSelectionStep.Idle;
            }
        }
    }

    internal void OnDayHover(DateOnly? date) => _hoverDate = date;

    private string ContainerClass => CalendarStyles.BuildContainer(classes => MergeCss(classes));
    private string HeaderClass => CalendarStyles.BuildHeader(classes => MergeCssNoUserClass(classes));
    private string NavButtonClass => CalendarStyles.BuildNavButton(classes => MergeCssNoUserClass(classes));
    private string MonthLabelClass => CalendarStyles.BuildMonthLabel(classes => MergeCssNoUserClass(classes));
    private string WeekdayRowClass => CalendarStyles.BuildWeekdayRow(classes => MergeCssNoUserClass(classes));
    private string WeekdayCellClass => CalendarStyles.BuildWeekdayCell(classes => MergeCssNoUserClass(classes));
    private string DayGridClass => CalendarStyles.BuildDayGrid(classes => MergeCssNoUserClass(classes));
}
