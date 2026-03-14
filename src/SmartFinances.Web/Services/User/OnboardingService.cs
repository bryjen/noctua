using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;

namespace SmartFinances.Web.Services.User;

/// <summary>
/// Manages the onboarding state for a user. Persists flags directly to the Users table.
/// </summary>
public sealed class OnboardingService(IDbContextFactory<AppDbContext> dbFactory)
{
    // ──────────────────────────────────────────────
    //  Read
    // ──────────────────────────────────────────────

    /// <summary>
    /// Returns the current onboarding status for the given user.
    /// </summary>
    public async Task<OnboardingStatus> GetStatusAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
            return new OnboardingStatus(false, false, null);

        return new OnboardingStatus(
            user.HasLinkedAccount,
            user.HasSyncedTransactions,
            user.OnboardingCompletedAt);
    }

    // ──────────────────────────────────────────────
    //  Write
    // ──────────────────────────────────────────────

    /// <summary>
    /// Marks the user as having successfully linked a financial institution via Plaid.
    /// Call this right after exchanging the public_token for an access_token.
    /// </summary>
    public async Task SetLinkedAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.HasLinkedAccount, true), ct);
    }

    /// <summary>
    /// Marks the user as having received the first batch of synced transactions.
    /// Call this from the sync service once the initial pull finishes.
    /// </summary>
    public async Task SetSyncedAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.HasSyncedTransactions, true), ct);
    }

    /// <summary>
    /// Marks the user's onboarding as fully complete. After calling this the user
    /// should be redirected to the main dashboard.
    /// </summary>
    public async Task CompleteOnboardingAsync(Guid userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.HasLinkedAccount, true)
                .SetProperty(u => u.HasSyncedTransactions, true)
                .SetProperty(u => u.OnboardingCompletedAt, now), ct);
    }

    /// <summary>
    /// Resets the user's onboarding state, allowing them to go through it again.
    /// Useful for debugging or when fully detaching their only Plaid item.
    /// </summary>
    public async Task ResetOnboardingAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        await db.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.HasLinkedAccount, false)
                .SetProperty(u => u.HasSyncedTransactions, false)
                .SetProperty(u => u.OnboardingCompletedAt, (DateTime?)null), ct);
    }
}

/// <summary>
/// Snapshot of a user's onboarding progress.
/// </summary>
public sealed record OnboardingStatus(
    bool HasLinkedAccount,
    bool HasSyncedTransactions,
    DateTime? OnboardingCompletedAt)
{
    /// <summary>
    /// True when the user has fully completed onboarding.
    /// </summary>
    public bool IsComplete => OnboardingCompletedAt.HasValue;
}
