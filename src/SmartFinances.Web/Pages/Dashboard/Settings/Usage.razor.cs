using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages.Dashboard.Settings;

public class UsageBase : ComponentBase
{
    protected bool ConfirmClear { get; set; } = false;
    protected bool ConfirmReset { get; set; } = false;

    protected List<ImportRecord> ImportRecords { get; } =
    [
        new("chequing-2026-02.csv",  "2026-02-15", 87,  82,  5,  "ok"),
        new("chequing-2026-01.csv",  "2026-01-12", 94,  90,  4,  "ok"),
        new("visa-2025-12.csv",      "2025-12-30", 112, 100, 12, "ok"),
        new("visa-2025-11.csv",      "2025-11-28", 98,  0,   98, "error"),
    ];

    protected void ClearAllTransactions()
    {
        ConfirmClear = false;
        // stub — wire to service later
    }

    protected void ResetDatabase()
    {
        ConfirmReset = false;
        // stub — wire to service later
    }

    protected record ImportRecord(string Filename, string Date, int Rows, int Inserted, int Skipped, string Status);
}
