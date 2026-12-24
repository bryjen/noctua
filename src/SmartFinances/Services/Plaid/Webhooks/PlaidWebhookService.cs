using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartFinances.Data;
using SmartFinances.Services.Correlation;

namespace SmartFinances.Services.Plaid.Webhooks;

public class PlaidWebhookService(
    IDbContextFactory<AppDbContext> dbFactory,
    IOperationContext operationContext,
    ILogger<PlaidWebhookService> logger)
{
    /// <summary>
    /// Persists webhook update flags for an item.
    /// </summary>
    public async Task UpdateWebhookStatusAsync(
        string plaidItemId,
        bool? initialUpdateComplete,
        bool? historicalUpdateComplete,
        CancellationToken ct = default)
    {
        using var op = operationContext.BeginOperation("UpdateWebhookStatus");
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await db.PlaidItems.FirstOrDefaultAsync(i => i.PlaidItemId == plaidItemId, ct);
        if (item is null)
        {
            logger.LogWarning("Webhook status update requested for unknown plaid_item_id={PlaidItemId}", plaidItemId);
            return;
        }

        item.LastWebhookReceivedAt = DateTimeOffset.UtcNow;
        
        var flagsChanged = new List<string>();
        
        if (initialUpdateComplete.HasValue)
        {
            if (item.InitialUpdateComplete != initialUpdateComplete.Value)
            {
                flagsChanged.Add($"initial_update_complete={initialUpdateComplete.Value}");
            }
            item.InitialUpdateComplete = initialUpdateComplete.Value;
        }

        if (historicalUpdateComplete.HasValue)
        {
            if (item.HistoricalUpdateComplete != historicalUpdateComplete.Value)
            {
                flagsChanged.Add($"historical_update_complete={historicalUpdateComplete.Value}");
            }
            item.HistoricalUpdateComplete = historicalUpdateComplete.Value;
        }

        await db.SaveChangesAsync(ct);

        var changesSummary = flagsChanged.Count > 0 ? string.Join(", ", flagsChanged) : "no changes";
        logger.LogInformation("Webhook status updated. plaid_item_id={PlaidItemId} changes={Changes}", plaidItemId, changesSummary);
    }
}