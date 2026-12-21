using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text;

public sealed class WebhookDispatcherService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<WebhookDispatcherService> _logger;

    private const int MaxAttempts = 5;

    public WebhookDispatcherService(
        IServiceScopeFactory scopeFactory,
        IHttpClientFactory httpClientFactory,
        ILogger<WebhookDispatcherService> logger)
    {
        _scopeFactory = scopeFactory;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Webhook dispatcher started.");

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(10));

        try
        {
            // Process immediately on startup
            await ProcessPendingEventsAsync(stoppingToken);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await ProcessPendingEventsAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown
        }

        _logger.LogInformation(
            "Webhook dispatcher stopped.");
    }

    private async Task ProcessPendingEventsAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            var now = DateTime.UtcNow;

            var events = await db.WebhookOutboxes
                .Include(x => x.Corporation)
                .Where(x =>
                    (x.Status == "Pending" ||
                     x.Status == "Failed") &&
                    x.AttemptCount < MaxAttempts &&
                    (x.NextAttemptAtUtc == null ||
                     x.NextAttemptAtUtc <= now))
                .OrderBy(x => x.CreatedAtUtc)
                .Take(20)
                .ToListAsync(cancellationToken);

            foreach (var webhook in events)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await SendWebhookAsync(
                    db,
                    webhook,
                    cancellationToken);
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing webhook outbox.");
        }
    }

    private async Task SendWebhookAsync(
        AppDbContext db,
        WebhookOutbox webhook,
        CancellationToken cancellationToken)
    {
        var url = webhook.Corporation.WebhookUrl;

        if (string.IsNullOrWhiteSpace(url))
        {
            _logger.LogWarning(
                "Webhook URL missing for corporation {CorporationId}",
                webhook.CorporationId);

            // Keep pending until URL is configured
            return;
        }

        // Only configured, approved HTTPS destinations
        // should be used in production.
        if (!Uri.TryCreate(
                url,
                UriKind.Absolute,
                out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            webhook.Status = "Blocked";
            webhook.LastError = "Invalid webhook destination.";

            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        webhook.AttemptCount++;

        try
        {
            var client = _httpClientFactory
                .CreateClient("WebhookClient");

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                uri);

            request.Content = new StringContent(
                webhook.Payload,
                Encoding.UTF8,
                "application/json");

            request.Headers.Add(
                "X-Webhook-Event-Id",
                webhook.EventId.ToString());

            request.Headers.Add(
                "X-Webhook-Event-Type",
                webhook.EventType);

            using var response = await client.SendAsync(
                request,
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                webhook.Status = "Sent";
                webhook.SentAtUtc = DateTime.UtcNow;
                webhook.NextAttemptAtUtc = null;
                webhook.LastError = null;

                _logger.LogInformation(
                    "Webhook {EventId} delivered successfully.",
                    webhook.EventId);
            }
            else
            {
                ScheduleRetry(
                    webhook,
                    $"HTTP {(int)response.StatusCode}");
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            ScheduleRetry(
                webhook,
                ex.Message);
        }
        catch (TaskCanceledException)
        {
            ScheduleRetry(
                webhook,
                "HTTP request timeout.");
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static void ScheduleRetry(
        WebhookOutbox webhook,
        string error)
    {
        webhook.LastError = error.Length > 500
            ? error[..500]
            : error;

        if (webhook.AttemptCount >= MaxAttempts)
        {
            webhook.Status = "Dead";
            webhook.NextAttemptAtUtc = null;
            return;
        }

        webhook.Status = "Failed";

        // Exponential backoff: 10, 20, 40, 80 seconds
        var delaySeconds = 10 * Math.Pow(
            2,
            webhook.AttemptCount - 1);

        webhook.NextAttemptAtUtc =
            DateTime.UtcNow.AddSeconds(delaySeconds);
    }
}
