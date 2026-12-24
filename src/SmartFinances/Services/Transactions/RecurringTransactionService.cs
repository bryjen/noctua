using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartFinances.Data;
using SmartFinances.Models.Transactions;
using SmartFinances.Models.Enums.Transactions;
using Going.Plaid.Transactions;
using Going.Plaid.Entity;

namespace SmartFinances.Services.Transactions;

/// <summary>
/// Manages RecurringTransaction entities: CRUD operations, sync helpers for Plaid integration, and business queries.
/// </summary>
public class RecurringTransactionService(
    IDbContextFactory<AppDbContext> dbFactory,
    ILogger<RecurringTransactionService> logger)
{
    // CRUD Operations

    #region CRUD
    
    /// <summary>
    /// Returns all recurring transactions for a user (both active and inactive).
    /// </summary>
    public async Task<List<RecurringTransaction>> GetAllForUserAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.RecurringTransactions
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.UpdatedAt)
            .ToListAsync(ct);
    }
    
    /// <summary>
    /// Returns only active recurring transactions for a user.
    /// </summary>
    public async Task<List<RecurringTransaction>> GetActiveForUserAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.RecurringTransactions
            .Where(r => r.UserId == userId && r.IsActive)
            .OrderByDescending(r => r.UpdatedAt)
            .ToListAsync(ct);
    }
    
    /// <summary>
    /// Gets a recurring transaction by ID with user authorization check.
    /// </summary>
    public async Task<RecurringTransaction?> GetByIdAsync(int id, Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.RecurringTransactions
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);
    }
    
    /// <summary>
    /// Gets a recurring transaction by Plaid stream ID.
    /// Used by sync service to find existing records.
    /// </summary>
    public async Task<RecurringTransaction?> GetByPlaidStreamIdAsync(string plaidStreamId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.RecurringTransactions
            .FirstOrDefaultAsync(r => r.PlaidStreamId == plaidStreamId, ct);
    }

    public async Task UpdateAsync(RecurringTransaction edited, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.Update(edited);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Creates a new user-defined recurring transaction.
    /// </summary>
    public async Task<RecurringTransaction> CreateAsync(Guid userId, RecurringTransaction recurring, CancellationToken ct = default)
    {
        recurring.UserId = userId;
        recurring.Source = RecurringSource.UserCreated;
        recurring.PlaidStreamId = null;
        recurring.IsPlaidActive = null;
        recurring.CreatedAt = DateTime.UtcNow;
        recurring.UpdatedAt = DateTime.UtcNow;
        
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.RecurringTransactions.Add(recurring);
        await db.SaveChangesAsync(ct);
        
        logger.LogInformation("Created user recurring transaction. id={Id} user={UserId}", recurring.Id, userId);
        return recurring;
    }
    
    /// <summary>
    /// Soft deletes a recurring transaction (sets IsActive = false).
    /// </summary>
    public async Task<bool> DeleteAsync(int id, Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.RecurringTransactions
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);
        
        if (existing is null)
            return false;
        
        existing.IsActive = false;
        existing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        
        logger.LogInformation("Soft deleted recurring transaction. id={Id} user={UserId}", id, userId);
        return true;
    }
    
    #endregion
    
    // sync helpers (called by `PlaidRecurringSyncService`)
    
    /// Marks all Plaid-sourced streams as potentially inactive before sync.
    /// Returns count of records updated.
    internal async Task<int> MarkAllPlaidStreamsInactiveAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var count = await db.RecurringTransactions
            .Where(r => r.UserId == userId && r.PlaidStreamId != null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.IsPlaidActive, false), ct);
        
        logger.LogDebug("Marked {Count} Plaid streams as inactive for user={UserId}", count, userId);
        return count;
    }
    
    /// Gets the count of stale streams (IsPlaidActive = false) for a user.
    internal async Task<int> GetStaleStreamCountAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.RecurringTransactions
            .Where(r => r.UserId == userId && r.IsPlaidActive == false)
            .CountAsync(ct);
    }
    
    /// Gets the most recent LastSyncedFromPlaidAt timestamp for a user's Plaid-sourced transactions.
    internal async Task<DateTime?> GetLastSyncTimeAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.RecurringTransactions
            .Where(r => r.UserId == userId && r.PlaidStreamId != null)
            .MaxAsync(r => r.LastSyncedFromPlaidAt, ct);
    }
    
    /// Upserts a recurring transaction from Plaid API data. Creates new record if PlaidStreamId doesn't exist,
    /// updates existing if found. Preserves user customizations when Source is PlaidUserEdited.
    internal async Task<UpsertResult> UpsertFromPlaidAsync(
        Guid userId,
        int plaidItemId,
        Going.Plaid.Entity.TransactionStream plaidStream,  // keep fully qualified name to rmr that this is plaid entity
        CancellationToken ct = default)
    {
        logger.LogDebug("UpsertFromPlaidAsync started. user_id={UserId} plaid_item_id={PlaidItemId} stream_id={StreamId} merchant={Merchant}",
            userId, plaidItemId, plaidStream.StreamId, plaidStream.MerchantName);
            
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.RecurringTransactions
            .FirstOrDefaultAsync(r => r.PlaidStreamId == plaidStream.StreamId, ct);
        
        if (existing is null)
        {
            logger.LogDebug("Creating new recurring transaction from Plaid stream. stream_id={StreamId}", plaidStream.StreamId);
            
            // CREATE: New stream from Plaid
            var newRecord = new RecurringTransaction
            {
                UserId = userId,
                Source = RecurringSource.PlaidDetected,
                PlaidStreamId = plaidStream.StreamId,
                PlaidAccountId = plaidStream.AccountId,
                Description = plaidStream.Description ?? "",
                MerchantName = plaidStream.MerchantName,
                FirstDate = plaidStream.FirstDate,
                LastDate = plaidStream.LastDate,
                PredictedNextDate = plaidStream.PredictedNextDate,
                Frequency = MapFrequency(plaidStream.Frequency),
                AverageAmount = plaidStream.AverageAmount?.Amount ?? 0m,
                AverageAmountCurrency = plaidStream.AverageAmount?.IsoCurrencyCode ?? plaidStream.AverageAmount?.UnofficialCurrencyCode,
                LastAmount = plaidStream.LastAmount?.Amount ?? 0m,
                LastAmountCurrency = plaidStream.LastAmount?.IsoCurrencyCode ?? plaidStream.LastAmount?.UnofficialCurrencyCode,
                Category = MapCategory(plaidStream.PersonalFinanceCategory),
                Status = MapStatus(plaidStream.Status),
                IsActive = true,
                IsPlaidActive = plaidStream.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                LastSyncedFromPlaidAt = DateTime.UtcNow
            };
            
            db.RecurringTransactions.Add(newRecord);
            
            try
            {
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Created recurring transaction from Plaid. stream_id={StreamId} recurring_tx_id={RecurringTxId} merchant={Merchant} avg_amount={AvgAmount}", 
                    plaidStream.StreamId, newRecord.Id, plaidStream.MerchantName, plaidStream.AverageAmount?.Amount);
                return new UpsertResult(true, newRecord.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to save new recurring transaction. stream_id={StreamId} merchant={Merchant}", 
                    plaidStream.StreamId, plaidStream.MerchantName);
                throw;
            }
        }
        else
        {
            logger.LogDebug("Updating existing recurring transaction from Plaid. stream_id={StreamId} recurring_tx_id={RecurringTxId} source={Source}", 
                plaidStream.StreamId, existing.Id, existing.Source);
            
            // UPDATE: Existing stream
            
            // If user hasn't modified it, update everything
            if (existing.Source == RecurringSource.PlaidDetected)
            {
                logger.LogDebug("Source is PlaidDetected - updating all fields. recurring_tx_id={Id}", existing.Id);
                existing.Description = plaidStream.Description ?? "";
                existing.MerchantName = plaidStream.MerchantName;
                existing.FirstDate = plaidStream.FirstDate;
                existing.LastDate = plaidStream.LastDate;
                existing.PredictedNextDate = plaidStream.PredictedNextDate;
                existing.Frequency = MapFrequency(plaidStream.Frequency);
                existing.AverageAmount = plaidStream.AverageAmount?.Amount ?? 0m;
                existing.AverageAmountCurrency = plaidStream.AverageAmount?.IsoCurrencyCode ?? plaidStream.AverageAmount?.UnofficialCurrencyCode;
                existing.LastAmount = plaidStream.LastAmount?.Amount ?? 0m;
                existing.LastAmountCurrency = plaidStream.LastAmount?.IsoCurrencyCode ?? plaidStream.LastAmount?.UnofficialCurrencyCode;
                existing.Category = MapCategory(plaidStream.PersonalFinanceCategory);
                existing.Status = MapStatus(plaidStream.Status);
                existing.IsActive = plaidStream.IsActive;
            }
            else if (existing.Source == RecurringSource.PlaidUserEdited)
            {
                logger.LogDebug("Source is PlaidUserEdited - updating only amounts/dates/status. recurring_tx_id={Id}", existing.Id);
                // User edited it - only update amounts/dates, preserve Name/Category/Frequency
                existing.FirstDate = plaidStream.FirstDate;
                existing.LastDate = plaidStream.LastDate;
                existing.PredictedNextDate = plaidStream.PredictedNextDate;
                existing.AverageAmount = plaidStream.AverageAmount?.Amount ?? 0m;
                existing.LastAmount = plaidStream.LastAmount?.Amount ?? 0m;
                existing.Status = MapStatus(plaidStream.Status);
                existing.IsActive = plaidStream.IsActive;
                
                // DO NOT update: Description, MerchantName, Frequency, Category
                // User customized these
            }
            else // RecurringSource.UserCreated
            {
                // User created manually - this shouldn't happen (PlaidStreamId collision?)
                logger.LogWarning(
                    "PlaidStreamId collision detected. stream_id={StreamId} existing_id={Id}",
                    plaidStream.StreamId, existing.Id);
                // Don't touch user-created records
                return new UpsertResult(false, existing.Id);
            }
            
            existing.IsPlaidActive = true;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.LastSyncedFromPlaidAt = DateTime.UtcNow;
            
            try
            {
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Updated recurring transaction from Plaid. stream_id={StreamId} recurring_tx_id={Id} merchant={Merchant}", 
                    plaidStream.StreamId, existing.Id, plaidStream.MerchantName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to update recurring transaction. stream_id={StreamId} recurring_tx_id={Id}", 
                    plaidStream.StreamId, existing.Id);
                throw;
            }
            
            return new UpsertResult(false, existing.Id);
        }
    }
    
    // Helper mapping methods
    private static SmartFinances.Models.Enums.Plaid.RecurringFrequency MapFrequency(object? plaidFreq)
    {
        var freqStr = plaidFreq?.ToString() ?? "Unknown";
        return freqStr switch
        {
            "Weekly" => SmartFinances.Models.Enums.Plaid.RecurringFrequency.Weekly,
            "Biweekly" => SmartFinances.Models.Enums.Plaid.RecurringFrequency.Biweekly,
            "SemiMonthly" => SmartFinances.Models.Enums.Plaid.RecurringFrequency.SemiMonthly,
            "Monthly" => SmartFinances.Models.Enums.Plaid.RecurringFrequency.Monthly,
            "Annually" => SmartFinances.Models.Enums.Plaid.RecurringFrequency.Annually,
            _ => SmartFinances.Models.Enums.Plaid.RecurringFrequency.Unknown
        };
    }
    
    private static SmartFinances.Models.Enums.Plaid.RecurringStreamStatus MapStatus(object? plaidStatus)
    {
        var statusStr = plaidStatus?.ToString() ?? "Unknown";
        return statusStr switch
        {
            "Mature" => SmartFinances.Models.Enums.Plaid.RecurringStreamStatus.Mature,
            "EarlyDetection" => SmartFinances.Models.Enums.Plaid.RecurringStreamStatus.EarlyDetection,
            "Tombstoned" => SmartFinances.Models.Enums.Plaid.RecurringStreamStatus.Tombstoned,
            _ => SmartFinances.Models.Enums.Plaid.RecurringStreamStatus.Unknown
        };
    }
    
    private static SmartFinances.Models.Enums.Shared.PersonalFinanceCategory MapCategory(PersonalFinanceCategory? plaidCategory)
    {
        if (plaidCategory is null)
            return SmartFinances.Models.Enums.Shared.PersonalFinanceCategory.Unknown;
        
        return new SmartFinances.Models.Enums.Shared.PersonalFinanceCategory
        {
            Primary = plaidCategory.Primary?.ToString() switch
            {
                not null => ParsePrimaryCategory(plaidCategory.Primary.ToString()),
                _ => SmartFinances.Models.Enums.Plaid.PlaidPrimaryCategory.Unknown
            },
            Detailed = plaidCategory.Detailed?.ToString() switch
            {
                not null => ParseDetailedCategory(plaidCategory.Detailed.ToString()),
                _ => SmartFinances.Models.Enums.Plaid.PlaidDetailedCategory.Unknown
            },
            Confidence = plaidCategory.ConfidenceLevel is null
                ? SmartFinances.Models.Enums.Shared.ConfidenceLevel.Low
                : ParseConfidenceLevel(plaidCategory.ConfidenceLevel.ToString()) ?? SmartFinances.Models.Enums.Shared.ConfidenceLevel.Low
        };
    }
    
    private static SmartFinances.Models.Enums.Plaid.PlaidPrimaryCategory ParsePrimaryCategory(string? primaryStr)
    {
        primaryStr = primaryStr?.Replace("_", "")?.ToLower();
        return Enum.TryParse<SmartFinances.Models.Enums.Plaid.PlaidPrimaryCategory>(primaryStr, ignoreCase: true, out var result)
            ? result
            : SmartFinances.Models.Enums.Plaid.PlaidPrimaryCategory.Unknown;
    }

    private static SmartFinances.Models.Enums.Plaid.PlaidDetailedCategory ParseDetailedCategory(string? detailedStr)
    {
        detailedStr = detailedStr?.Replace("_", "")?.ToLower();
        return Enum.TryParse<SmartFinances.Models.Enums.Plaid.PlaidDetailedCategory>(detailedStr, ignoreCase: true, out var result)
            ? result
            : SmartFinances.Models.Enums.Plaid.PlaidDetailedCategory.Unknown;
    }

    private static SmartFinances.Models.Enums.Shared.ConfidenceLevel? ParseConfidenceLevel(string? confidenceStr)
    {
        return confidenceStr switch
        {
            "VERY_HIGH" => SmartFinances.Models.Enums.Shared.ConfidenceLevel.VeryHigh,
            "HIGH" => SmartFinances.Models.Enums.Shared.ConfidenceLevel.High,
            "MEDIUM" => SmartFinances.Models.Enums.Shared.ConfidenceLevel.Medium,
            "LOW" => SmartFinances.Models.Enums.Shared.ConfidenceLevel.Low,
            _ => null
        };
    }
    
    /// <summary>
    /// Deletes all recurring transactions for a user (DEBUG ONLY).
    /// </summary>
    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var count = await db.RecurringTransactions
            .Where(r => r.UserId == userId)
            .ExecuteDeleteAsync(ct);
        
        logger.LogWarning("DEBUG: Deleted {Count} recurring transactions for user={UserId}", count, userId);
        return count;
    }
    
    // Business Queries
    
    /// <summary>
    /// Returns predicted upcoming charges within the next N days.
    /// </summary>
    public async Task<List<RecurringTransaction>> GetUpcomingChargesAsync(
        Guid userId, 
        int daysAhead = 30, 
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var endDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(daysAhead));
        
        return await db.RecurringTransactions
            .Where(r => r.UserId == userId 
                     && r.IsActive 
                     && r.PredictedNextDate.HasValue
                     && r.PredictedNextDate.Value <= endDate)
            .OrderBy(r => r.PredictedNextDate)
            .ToListAsync(ct);
    }
}

/// <summary>
/// Result of an upsert operation.
/// </summary>
public record UpsertResult(bool WasCreated, int RecordId);
