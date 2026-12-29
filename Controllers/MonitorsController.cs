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