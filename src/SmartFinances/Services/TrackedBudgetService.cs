using Microsoft.EntityFrameworkCore;
using SmartFinances.Data;
using SmartFinances.Models;
using SmartFinances.Models.Budget;


namespace SmartFinances.Services;

public class TrackedBudgetService(AppDbContext db, BudgetService budgetService)
{
    // ── View model returned to the UI ──────────────────────────────────────────

    public sealed record TrackedBudgetViewModel(
        TrackedBudget Budget,
        decimal Spent,
        int TransactionCount,
        decimal DailyAllow,
        decimal Projected,
        decimal LastMonthSpent);

    // ── Queries ────────────────────────────────────────────────────────────────

    public async Task<List<TrackedBudget>> GetAsync(Guid userId, int month, int year,
        CancellationToken ct = default)
    {
        return await db.TrackedBudgets
            .Where(b => b.UserId == userId && b.Month == month && b.Year == year)
            .OrderBy(b => b.Category)
            .ToListAsync(ct);
    }

    // ── View-model builder (merges budget limits with live spend data) ─────────

    public async Task<List<TrackedBudgetViewModel>> GetViewModelsAsync(
        Guid userId, int month, int year,
        List<BudgetService.CategorySpend> categorySpend,
        CancellationToken ct = default)
    {
        var budgets = await GetAsync(userId, month, year, ct);
        if (budgets.Count == 0)
            return [];

        // Last-month parameters
        int lastMonth = month == 1 ? 12 : month - 1;
        int lastYear  = month == 1 ? year - 1 : year;
        var lastMonthSpend = await budgetService.GetCategorySpendAsync(userId, lastMonth, lastYear,
            accountId: null, ct: ct);

        // Days-in-month and days-elapsed for projections
        int daysInMonth = DateTime.DaysInMonth(year, month);
        var today       = DateTime.Today;
        int daysElapsed = (today.Year == year && today.Month == month)
            ? Math.Max(today.Day, 1)
            : daysInMonth;

        var spendByCategory = categorySpend
            .ToDictionary(c => c.Category, c => c, StringComparer.OrdinalIgnoreCase);
        var lastSpendByCategory = lastMonthSpend
            .ToDictionary(c => c.Category, c => c, StringComparer.OrdinalIgnoreCase);

        return budgets.Select(budget =>
        {
            spendByCategory.TryGetValue(budget.Category, out var spend);
            lastSpendByCategory.TryGetValue(budget.Category, out var lastSpend);

            var spent             = spend?.Spent ?? 0m;
            var txCount           = spend?.TransactionCount ?? 0;
            var dailyAllow        = budget.LimitAmount / daysInMonth;
            var projected         = daysElapsed > 0
                ? (spent / daysElapsed) * daysInMonth
                : 0m;
            var lastMonthSpentAmt = lastSpend?.Spent ?? 0m;

            return new TrackedBudgetViewModel(budget, spent, txCount,
                dailyAllow, projected, lastMonthSpentAmt);
        }).ToList();
    }

    // ── Mutations ──────────────────────────────────────────────────────────────

    public async Task<TrackedBudget> AddAsync(Guid userId, string category,
        int month, int year, decimal limitAmount, CancellationToken ct = default)
    {
        // Upsert: if one already exists for this user+category+month+year, update the limit
        var existing = await db.TrackedBudgets.FirstOrDefaultAsync(
            b => b.UserId == userId &&
                 b.Category == category &&
                 b.Month == month &&
                 b.Year == year, ct);

        if (existing is not null)
        {
            existing.LimitAmount = limitAmount;
            await db.SaveChangesAsync(ct);
            return existing;
        }

        var budget = new TrackedBudget
        {
            Id          = Guid.NewGuid(),
            UserId      = userId,
            Category    = category,
            Month       = month,
            Year        = year,
            LimitAmount = limitAmount,
            CreatedAt   = DateTime.UtcNow
        };

        db.TrackedBudgets.Add(budget);
        await db.SaveChangesAsync(ct);
        return budget;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var budget = await db.TrackedBudgets.FindAsync([id], ct);
        if (budget is null) return;

        db.TrackedBudgets.Remove(budget);
        await db.SaveChangesAsync(ct);
    }
}

