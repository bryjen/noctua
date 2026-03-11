using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Configuration.App;

public static class PlaidEndpointsConfiguration
{
    public static WebApplication ConfigurePlaidEndpoints(this WebApplication app)
    {
        app.MapPost("/api/plaid/webhook", async (
            PlaidTransactionsWebhook payload,
            PlaidTransactionSyncService plaidSyncService,
            ILoggerFactory loggerFactory,
            CancellationToken ct) =>
        {
            var logger = loggerFactory.CreateLogger("PlaidWebhook");

            if (string.IsNullOrWhiteSpace(payload.ItemId))
            {
                return Results.BadRequest(new { message = "Missing item_id" });
            }

            await plaidSyncService.UpdateWebhookStatusAsync(
                payload.ItemId,
                payload.InitialUpdateComplete,
                payload.HistoricalUpdateComplete,
                ct);

            var isTransactionsSyncUpdate =
                string.Equals(payload.WebhookType, "TRANSACTIONS", StringComparison.OrdinalIgnoreCase)
                && string.Equals(payload.WebhookCode, "SYNC_UPDATES_AVAILABLE", StringComparison.OrdinalIgnoreCase);

            if (!isTransactionsSyncUpdate)
            {
                return Results.Ok(new { handled = false });
            }

            var result = await plaidSyncService.SyncItemByPlaidItemIdAsync(payload.ItemId, ct);
            if (result is null)
            {
                logger.LogWarning("Received Plaid webhook for unknown item_id {ItemId}", payload.ItemId);
                return Results.Ok(new { handled = true, synced = false, reason = "unknown_item" });
            }

            return Results.Ok(new
            {
                handled = true,
                synced = true,
                result.Added,
                result.Modified,
                result.Removed,
                result.TotalFetched,
                result.BatchCount,
                result.HasMore,
                result.Trigger
            });
        }).AllowAnonymous();

        return app;
    }
}
