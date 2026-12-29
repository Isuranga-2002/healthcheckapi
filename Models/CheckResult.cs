namespace HealthCheckApi.Models;

public class CheckResult
{
    public long Id { get; set; }
    public int MonitoredEndpointId { get; set; }
    public MonitoredEndpoint MonitoredEndpoint { get; set; } = null!;

    public int? StatusCode { get; set; }
    public long ResponseTimeMs { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
}