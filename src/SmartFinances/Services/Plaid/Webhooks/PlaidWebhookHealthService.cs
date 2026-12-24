using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartFinances.Configuration.Options;

namespace SmartFinances.Services.Plaid.Webhooks;

/// <summary>
/// Background service that periodically checks whether the configured Plaid webhook URLs are publicly reachable.
/// Logs LogCritical on transition to unreachable, LogInformation on recovery.
/// A 4xx response counts as reachable (server responded); only network-level failures count as down.
/// </summary>
public class PlaidWebhookHealthService(
    IHttpClientFactory httpClientFactory,
    IOptions<FullPlaidOptions> plaidOptions,
    IHostEnvironment hostEnvironment,
    ILogger<PlaidWebhookHealthService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    // null = unknown (first check not yet done), true/false = last known state
    private bool? _sandboxReachable;
    private bool? _productionReachable;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Check immediately on startup, then on the interval.
        await CheckAllAsync(stoppingToken);

        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await CheckAllAsync(stoppingToken);
    }

    private async Task CheckAllAsync(CancellationToken ct)
    {
        var opts = plaidOptions.Value;
        if (hostEnvironment.IsDevelopment())
            _sandboxReachable    = await CheckUrlAsync("Sandbox",    opts.Sandbox.WebhookUrl,    _sandboxReachable,    ct);
        else
            _productionReachable = await CheckUrlAsync("Production", opts.Production.WebhookUrl, _productionReachable, ct);
    }

    private async Task<bool?> CheckUrlAsync(string env, string? url, bool? lastState, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url))
            return lastState;

        bool reachable;
        try
        {
            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            // POST with empty JSON — any HTTP response (even 4xx) means the server is publicly reachable.
            using var content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
            await client.PostAsync(url, content, ct);
            reachable = true;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            reachable = false;
        }

        if (reachable && lastState is null)
            logger.LogInformation("Plaid {Env} webhook URL is reachable: {Url}.", env, url);
        else if (reachable && lastState is false)
            logger.LogInformation("Plaid {Env} webhook URL is reachable again: {Url}.", env, url);
        else if (!reachable && lastState is not false)
            logger.LogCritical(
                "Plaid {Env} webhook URL is not publicly reachable: {Url}. " +
                "SYNC_UPDATES_AVAILABLE webhooks will not be received — transaction history will be incomplete.",
                env, url);

        return reachable;
    }
}
