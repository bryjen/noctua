using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages.Core;

public partial class Goals : ComponentBase
{
    // ── Models ────────────────────────────────────────────────────────────────

    public enum GoalStatus { OnTrack, AtRisk, Completed }

    public record SavingsGoal(
        string Name,
        string Category,
        string CategoryColor,
        string Subtitle,
        GoalStatus Status,
        decimal Saved,
        decimal Target,
        decimal MonthlyContribution,
        string TargetLabel,
        bool IsFinished = false);

    // ── Sample data ───────────────────────────────────────────────────────────

    protected List<SavingsGoal> GoalsList { get; } =
    [
        new("Emergency Fund",   "Safety",  "#3b82f6", "PERSONAL FINANCE", GoalStatus.OnTrack,   12500m,  15000m,  500m, "Dec 2024"),
        new("Japan Expedition", "Travel",  "#f59e0b", "LEISURE",          GoalStatus.AtRisk,     3200m,   8500m,  200m, "Apr 2025"),
        new("Home Downpayment", "Housing", "#8b5cf6", "PROPERTY",         GoalStatus.OnTrack,  124000m, 200000m, 1200m, "Oct 2026"),
        new("MacBook Pro M3",   "Tech",    "#06b6d4", "EQUIPMENT",        GoalStatus.Completed,  3499m,   3499m,    0m, "Aug 2024", IsFinished: true),
    ];

    // ── Computed summaries ────────────────────────────────────────────────────

    protected decimal TotalSaved          => GoalsList.Sum(g => g.Saved);
    protected int     ActiveGoals         => GoalsList.Count(g => g.Status != GoalStatus.Completed);
    protected decimal TotalMonthly        => GoalsList.Where(g => g.Status != GoalStatus.Completed).Sum(g => g.MonthlyContribution);

    // ── Helpers ───────────────────────────────────────────────────────────────

    protected static double GoalPercent(SavingsGoal g) =>
        g.Target == 0 ? 100 : Math.Min(100.0, (double)g.Saved / (double)g.Target * 100.0);

    protected static string StatusLabel(GoalStatus s) => s switch
    {
        GoalStatus.OnTrack   => "On Track",
        GoalStatus.AtRisk    => "At Risk",
        GoalStatus.Completed => "Completed",
        _                    => "",
    };

    protected static string StatusBadgeStyle(GoalStatus s) => s switch
    {
        GoalStatus.OnTrack   => "background-color:#10b98122; color:#10b981; border-color:#10b98144;",
        GoalStatus.AtRisk    => "background-color:#f59e0b22; color:#f59e0b; border-color:#f59e0b44;",
        GoalStatus.Completed => "background-color:#6b728022; color:#6b7280; border-color:#6b728044;",
        _                    => "",
    };

    protected static string CategoryBadgeStyle(string color) =>
        $"background-color:{color}22; color:{color}; border-color:{color}44;";

    protected static string ProgressBarColor(GoalStatus s) => s switch
    {
        GoalStatus.OnTrack   => "#3b82f6",
        GoalStatus.AtRisk    => "#f59e0b",
        GoalStatus.Completed => "#10b981",
        _                    => "#6b7280",
    };
}
