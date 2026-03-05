using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.Shared;

namespace SmartFinances.Web.Components.Temp.Calendar;

public enum DatePickerSize { Sm, Md, Lg }

public partial class DatePicker : ShadcnComponentBase
{
    [Parameter] public DateOnly? Value { get; set; }
    [Parameter] public EventCallback<DateOnly?> ValueChanged { get; set; }
    [Parameter] public string Placeholder { get; set; } = "Pick a date";
    [Parameter] public DatePickerSize Size { get; set; } = DatePickerSize.Md;
    [Parameter] public bool Clearable { get; set; }
    [Parameter] public DateOnly? MinDate { get; set; }
    [Parameter] public DateOnly? MaxDate { get; set; }
    [Parameter] public IEnumerable<DateOnly> DisabledDates { get; set; } = [];
    [Parameter] public bool ShowOutsideDays { get; set; } = true;
    [Parameter] public bool Disabled { get; set; }

    private bool _open;

    private async Task OnValueChanged(DateOnly? date)
    {
        await ValueChanged.InvokeAsync(date);
        _open = false;
    }

    private Task ClearValue() => ValueChanged.InvokeAsync(null);

    private string SizeClasses => Size switch
    {
        DatePickerSize.Sm => "h-6 px-2 py-0.5 text-xs",
        DatePickerSize.Lg => "h-9 px-3 py-2 text-base",
        _                 => "h-7 px-2.5 py-1 text-sm",
    };

    private string TriggerClass => MergeCss(
        $"inline-flex items-center gap-1.5 w-[280px] justify-start text-left font-normal rounded-md border border-input bg-input/30 shadow-xs transition-all duration-200 outline-none cursor-pointer focus-visible:border-ring focus-visible:ring-ring/50 focus-visible:ring-[3px] disabled:pointer-events-none disabled:cursor-not-allowed disabled:opacity-50 {SizeClasses}");
}
