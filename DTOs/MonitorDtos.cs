using System.ComponentModel.DataAnnotations;

namespace HealthCheckApi.DTOs;

public record CreateMonitorDto(
    [Required, MaxLength(100)] string Name,
    [Required, Url, MaxLength(500)] string Url,
    [Range(15, 3600)] int CheckIntervalSeconds = 60,
    [Range(1, 30)] int TimeoutSeconds = 10
);

public record MonitorResponseDto(
    int Id,
    string Name,
    string Url,
    int CheckIntervalSeconds,
    int TimeoutSeconds,
    bool IsActive,
    DateTime? LastCheckedAt,
    DateTime CreatedAt
);

public record CheckResultDto(
    long Id,
    int? StatusCode,
    long ResponseTimeMs,
    bool IsSuccess,
    string? ErrorMessage,
    DateTime CheckedAt
);

public record MonitorSummaryDto(
    int MonitorId,
    string Name,
    string Url,
    string CurrentStatus,
    int PeriodHours,
    int TotalChecks,
    int SuccessfulChecks,
    int FailedChecks,
    double UptimePercentage,
    double AverageResponseTimeMs,
    DateTime? LastCheckedAt
);