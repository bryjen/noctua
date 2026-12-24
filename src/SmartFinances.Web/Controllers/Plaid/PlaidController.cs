using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartFinances.Services.Plaid.Sync;
using SmartFinances.Services.Plaid.Webhooks;

namespace SmartFinances.Web.Controllers.Plaid;

[ApiController]
[Route("api/plaid")]
public class PlaidController(
    PlaidTransactionSyncService plaidSyncService,
    PlaidWebhookService plaidWebhookService,
    PlaidWebhookTracker webhookTracker,
    ILoggerFactory loggerFactory) : ControllerBase
{
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook([FromBody] System.Text.Json.JsonDocument jsonBody, CancellationToken ct)
    {
        var logger = loggerFactory.CreateLogger("PlaidWebhook");
        var rawJson = jsonBody.RootElement.GetRawText();
        var payload = System.Text.Json.JsonSerializer.Deserialize<PlaidTransactionsWebhook>(rawJson);

        if (payload is null || string.IsNullOrWhiteSpace(payload.ItemId))
        {
            return BadRequest(new { message = "Invalid payload or missing item_id" });
        }

        webhookTracker.RecordWebhook(payload, rawJson);

        await plaidWebhookService.UpdateWebhookStatusAsync(
            payload.ItemId,
            payload.InitialUpdateComplete,
            payload.HistoricalUpdateComplete,
            ct);

        var isTransactionsSyncUpdate =
            string.Equals(payload.WebhookType, "TRANSACTIONS", StringComparison.OrdinalIgnoreCase)
            && string.Equals(payload.WebhookCode, "SYNC_UPDATES_AVAILABLE", StringComparison.OrdinalIgnoreCase);

        if (!isTransactionsSyncUpdate)
        {
            return Ok(new { handled = false });
        }

        var result = await plaidSyncService.SyncItemByPlaidItemIdAsync(payload.ItemId, ct);
        if (result is null)
        {
            logger.LogWarning("Received Plaid webhook for unknown item_id {ItemId}", payload.ItemId);
            return Ok(new { handled = true, synced = false, reason = "unknown_item" });
        }

        return Ok(new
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
    }
}
