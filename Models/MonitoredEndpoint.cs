namespace HealthCheckApi.Models;

public class MonitoredEndpoint
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int CheckIntervalSeconds { get; set; } = 60;
    public int TimeoutSeconds { get; set; } = 10;
    public bool IsActive { get; set; } = true;
    public DateTime? LastCheckedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign key to the owner (User)
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    // Navigation property for check history
    public ICollection<CheckResult> CheckResults { get; set; } = new List<CheckResult>();
}