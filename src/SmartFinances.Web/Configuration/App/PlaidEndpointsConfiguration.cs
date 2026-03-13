using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Configuration.App;

public static class PlaidEndpointsConfiguration
{
    /* As of 2026/03/12, we're using loophole to allow for webhooks to access our local server instead of ngrok.
     * As for why, it offers persistent URL mappings, the only caveat being that its not completely persistant (needs
     * to have a continuously running process. For dev, we can have code that ensures that the webhook is active before
     * running. Use the following snippet:
     *
     * loophole http 5000 --hostname noctua-dev --https
     */
    
    public static WebApplication ConfigurePlaidEndpoints(this WebApplication app)
    {
        app.MapPost("/api/plaid/webhook", async (
            System.Text.Json.JsonDocument jsonBody,
            PlaidTransactionSyncService plaidSyncService,
            PlaidWebhookTracker webhookTracker,
            ILoggerFactory loggerFactory,
            CancellationToken ct) =>
        {
            var logger = loggerFactory.CreateLogger("PlaidWebhook");
            var rawJson = jsonBody.RootElement.GetRawText();
            var payload = System.Text.Json.JsonSerializer.Deserialize<PlaidTransactionsWebhook>(rawJson);

            if (payload is null || string.IsNullOrWhiteSpace(payload.ItemId))
            {
                return Results.BadRequest(new { message = "Invalid payload or missing item_id" });
            }

            // Record in memory for debug page
            webhookTracker.RecordWebhook(payload, rawJson);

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
