using System.Security.Claims;
using HealthCheckApi.Data;
using HealthCheckApi.DTOs;
using HealthCheckApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthCheckApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MonitorsController : ControllerBase
{
    private readonly AppDbContext _db;

    public MonitorsController(AppDbContext db)
    {
        _db = db;
    }

    private int GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return int.Parse(claim!);
    }

    [HttpPost]
    public async Task<ActionResult<MonitorResponseDto>> Create(CreateMonitorDto dto)
    {
        var userId = GetCurrentUserId();

        var monitor = new MonitoredEndpoint
        {
            Name = dto.Name.Trim(),
            Url = dto.Url.Trim(),
            CheckIntervalSeconds = dto.CheckIntervalSeconds,
            TimeoutSeconds = dto.TimeoutSeconds,
            UserId = userId
        };

        _db.MonitoredEndpoints.Add(monitor);
        await _db.SaveChangesAsync();

        var response = ToDto(monitor);
        return CreatedAtAction(nameof(GetById), new { id = monitor.Id }, response);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MonitorResponseDto>>> GetAll()
    {
        var userId = GetCurrentUserId();

        var monitors = await _db.MonitoredEndpoints
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new MonitorResponseDto(
                m.Id,
                m.Name,
                m.Url,
                m.CheckIntervalSeconds,
                m.TimeoutSeconds,
                m.IsActive,
                m.LastCheckedAt,
                m.CreatedAt
            ))
            .ToListAsync();

        return Ok(monitors);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MonitorResponseDto>> GetById(int id)
    {
        var userId = GetCurrentUserId();

        var monitor = await _db.MonitoredEndpoints
            .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

        if (monitor is null)
            return NotFound(new { message = "Monitor not found." });

        return Ok(ToDto(monitor));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = GetCurrentUserId();

        var monitor = await _db.MonitoredEndpoints
            .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

        if (monitor is null)
            return NotFound(new { message = "Monitor not found." });

        _db.MonitoredEndpoints.Remove(monitor);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id:int}/checks")]
    public async Task<ActionResult<IEnumerable<CheckResultDto>>> GetChecks(
        int id,
        [FromQuery] int limit = 20)
    {
        var userId = GetCurrentUserId();

        // Clamp limit so a client can't ask for 1,000,000 rows at once
        limit = Math.Clamp(limit, 1, 200);

        var exists = await _db.MonitoredEndpoints
            .AnyAsync(m => m.Id == id && m.UserId == userId);

        if (!exists)
            return NotFound(new { message = "Monitor not found." });

        var checks = await _db.CheckResults
            .Where(c => c.MonitoredEndpointId == id)
            .OrderByDescending(c => c.CheckedAt)
            .Take(limit)
            .Select(c => new CheckResultDto(
                c.Id,
                c.StatusCode,
                c.ResponseTimeMs,
                c.IsSuccess,
                c.ErrorMessage,
                c.CheckedAt
            ))
            .ToListAsync();

        return Ok(checks);
    }

    [HttpGet("{id:int}/summary")]
    public async Task<ActionResult<MonitorSummaryDto>> GetSummary(
        int id,
        [FromQuery] int hours = 24)
    {
        var userId = GetCurrentUserId();
        hours = Math.Clamp(hours, 1, 720); // 1 hour to 30 days

        var monitor = await _db.MonitoredEndpoints
            .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

        if (monitor is null)
            return NotFound(new { message = "Monitor not found." });

        var since = DateTime.UtcNow.AddHours(-hours);

        var checks = await _db.CheckResults
            .Where(c => c.MonitoredEndpointId == id && c.CheckedAt >= since)
            .OrderByDescending(c => c.CheckedAt)
            .Select(c => new { c.IsSuccess, c.ResponseTimeMs })
            .ToListAsync();

        var totalChecks = checks.Count;
        var successfulChecks = checks.Count(c => c.IsSuccess);
        var failedChecks = totalChecks - successfulChecks;

        var uptimePercentage = totalChecks == 0
            ? 0
            : Math.Round((double)successfulChecks / totalChecks * 100, 2);

        var avgResponseTimeMs = totalChecks == 0
            ? 0
            : Math.Round(checks.Average(c => c.ResponseTimeMs), 1);

        var currentStatus = totalChecks == 0
            ? "Pending"
            : (checks[0].IsSuccess ? "Up" : "Down");

        return Ok(new MonitorSummaryDto(
            monitor.Id,
            monitor.Name,
            monitor.Url,
            currentStatus,
            hours,
            totalChecks,
            successfulChecks,
            failedChecks,
            uptimePercentage,
            avgResponseTimeMs,
            monitor.LastCheckedAt
        ));
    }

    private static MonitorResponseDto ToDto(MonitoredEndpoint m) => new(
        m.Id,
        m.Name,
        m.Url,
        m.CheckIntervalSeconds,
        m.TimeoutSeconds,
        m.IsActive,
        m.LastCheckedAt,
        m.CreatedAt
    );
}