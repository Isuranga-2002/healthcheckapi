using System.Diagnostics;
using HealthCheckApi.Data;
using HealthCheckApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HealthCheckApi.Services;

public class UptimeCheckWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<UptimeCheckWorker> _logger;

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);

    public UptimeCheckWorker(
        IServiceScopeFactory scopeFactory,
        IHttpClientFactory httpClientFactory,
        ILogger<UptimeCheckWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("UptimeCheckWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckDueEndpointsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Unexpected error while running uptime checks.");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task CheckDueEndpointsAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        var activeEndpoints = await db.MonitoredEndpoints
            .Where(m => m.IsActive)
            .ToListAsync(stoppingToken);

        var dueEndpoints = activeEndpoints
            .Where(m => m.LastCheckedAt is null ||
                        m.LastCheckedAt.Value.AddSeconds(m.CheckIntervalSeconds) <= now)
            .ToList();

        if (dueEndpoints.Count == 0)
            return;

        _logger.LogInformation("Checking {Count} due endpoint(s)...", dueEndpoints.Count);

        var client = _httpClientFactory.CreateClient("UptimeMonitor");

        foreach (var endpoint in dueEndpoints)
        {
            var result = await PingEndpointAsync(client, endpoint, stoppingToken);
            db.CheckResults.Add(result);
            endpoint.LastCheckedAt = result.CheckedAt;
        }

        await db.SaveChangesAsync(stoppingToken);
    }

    private static async Task<CheckResult> PingEndpointAsync(
        HttpClient client,
        MonitoredEndpoint endpoint,
        CancellationToken stoppingToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(endpoint.TimeoutSeconds));

        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var response = await client.GetAsync(endpoint.Url, timeoutCts.Token);
            stopwatch.Stop();

            return new CheckResult
            {
                MonitoredEndpointId = endpoint.Id,
                StatusCode = (int)response.StatusCode,
                ResponseTimeMs = stopwatch.ElapsedMilliseconds,
                IsSuccess = response.IsSuccessStatusCode,
                CheckedAt = DateTime.UtcNow
            };
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            return new CheckResult
            {
                MonitoredEndpointId = endpoint.Id,
                StatusCode = null,
                ResponseTimeMs = stopwatch.ElapsedMilliseconds,
                IsSuccess = false,
                ErrorMessage = $"Request timed out after {endpoint.TimeoutSeconds}s.",
                CheckedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new CheckResult
            {
                MonitoredEndpointId = endpoint.Id,
                StatusCode = null,
                ResponseTimeMs = stopwatch.ElapsedMilliseconds,
                IsSuccess = false,
                ErrorMessage = ex.Message,
                CheckedAt = DateTime.UtcNow
            };
        }
    }
}