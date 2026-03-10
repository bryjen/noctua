namespace SmartFinances.Web.Components.Temp.Calendar;

internal static class CalendarStyles
{
    public static string BuildContainer(Func<string[], string> merge) =>
        merge(["p-3 w-fit select-none rounded-md border border-border bg-popover text-popover-foreground shadow-md"]);

    public static string BuildHeader(Func<string[], string> merge) =>
        merge(["flex items-center justify-between mb-2"]);

    public static string BuildNavButton(Func<string[], string> merge) =>
        merge(["h-7 w-7 rounded-md flex items-center justify-center hover:bg-accent hover:text-accent-foreground cursor-pointer transition-colors border-0 bg-transparent text-current"]);

    public static string BuildMonthLabel(Func<string[], string> merge) =>
        merge(["text-sm font-medium"]);

    public static string BuildWeekdayRow(Func<string[], string> merge) =>
        merge(["grid grid-cols-7 mb-1"]);

    public static string BuildWeekdayCell(Func<string[], string> merge) =>
        merge(["h-8 w-8 flex items-center justify-center text-[0.75rem] font-normal text-muted-foreground"]);

    public static string BuildDayGrid(Func<string[], string> merge) =>
        merge(["grid grid-cols-7"]);

    public static string BuildMonthGrid(Func<string[], string> merge) =>
        merge(["grid grid-cols-4 gap-2"]);

    public static string BuildMonthButton(
        Func<string[], string> merge,
        bool isSelected,
        bool isDisabled)
    {
        var baseClasses = "h-10 px-2 text-sm rounded-md transition-colors border-0 bg-transparent cursor-pointer";

        var stateClasses = isDisabled
            ? "opacity-30 pointer-events-none cursor-default"
            : isSelected
                ? "bg-primary text-primary-foreground hover:bg-primary hover:text-primary-foreground"
                : "hover:bg-accent hover:text-accent-foreground";

        return merge([baseClasses, stateClasses]);
    }

    public static string BuildDay(
        Func<string[], string> merge,
        bool isSelected,
        bool isToday,
        bool isDisabled,
        bool isInRange,
        bool isRangeStart,
        bool isRangeEnd,
        bool isOutsideMonth,
        int dayOfWeek) // 0=Sun, 6=Sat — used for range row-edge rounding
    {
        var baseClasses = "h-8 w-8 p-0 text-sm flex items-center justify-center transition-colors border-0 bg-transparent cursor-pointer";

        string stateClasses;
        if (isDisabled)
        {
            stateClasses = "opacity-30 pointer-events-none cursor-default rounded-md";
        }
        else if (isRangeStart || isRangeEnd)
        {
            // Range endpoints: pill shape, but leave inner edge flat when the range extends further
            stateClasses = "bg-primary text-primary-foreground hover:bg-primary hover:text-primary-foreground rounded-md z-10 relative";
        }
        else if (isSelected)
        {
            stateClasses = "bg-primary text-primary-foreground hover:bg-primary hover:text-primary-foreground rounded-md";
        }
        else if (isInRange)
        {
            // Round the left edge on Sunday (start of row) and right edge on Saturday (end of row)
            var leftRound = dayOfWeek == 0 ? "rounded-l-md" : "";
            var rightRound = dayOfWeek == 6 ? "rounded-r-md" : "";
            stateClasses = $"bg-accent/50 rounded-none hover:bg-accent/70 {leftRound} {rightRound}";
        }
        else if (isToday)
        {
            // Today: subtle dot indicator rather than full background to avoid confusion with selected
            stateClasses = "rounded-md font-semibold underline underline-offset-2 hover:bg-accent hover:text-accent-foreground";
        }
        else
        {
            stateClasses = "rounded-md hover:bg-accent hover:text-accent-foreground";
        }

        var outsideClasses = isOutsideMonth && !isSelected && !isRangeStart && !isRangeEnd ? "text-muted-foreground opacity-50" : "";

        return merge([baseClasses, stateClasses, outsideClasses]);
    }
}
