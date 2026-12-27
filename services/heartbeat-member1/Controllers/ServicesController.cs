using FoodOrdering.HeartbeatService.Data;
using FoodOrdering.HeartbeatService.Dtos;
using FoodOrdering.HeartbeatService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.HeartbeatService.Controllers;

[ApiController]
[Route("api/services")]
public class ServicesController(HeartbeatDbContext db) : ControllerBase
{
    private const int MaxHeartbeatAgeSeconds = 90;
    private const int HistorySize = 100;

    [HttpGet]
    [ProducesResponseType<List<ServiceStatusDto>>(StatusCodes.Status200OK)]
    public async Task<List<ServiceStatusDto>> GetAll()
    {
        var latest = await db.Heartbeats
            .AsNoTracking()
            .GroupBy(h => h.ServiceName)
            .Select(g => g.OrderByDescending(h => h.ReceivedAt).First())
            .ToListAsync();

        return latest.OrderBy(h => h.ServiceName).Select(ToStatusDto).ToList();
    }

    [HttpGet("{name}")]
    [ProducesResponseType<ServiceStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServiceStatusDto>> GetByName(string name)
    {
        var latest = await db.Heartbeats
            .AsNoTracking()
            .Where(h => h.ServiceName == name)
            .OrderByDescending(h => h.ReceivedAt)
            .FirstOrDefaultAsync();

        if (latest is null)
        {
            return Problem(detail: $"Service {name} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return ToStatusDto(latest);
    }

    [HttpGet("{name}/heartbeats")]
    [ProducesResponseType<List<HeartbeatHistoryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<HeartbeatHistoryDto>>> GetHeartbeats(string name)
    {
        var heartbeats = await db.Heartbeats
            .AsNoTracking()
            .Where(h => h.ServiceName == name)
            .OrderByDescending(h => h.ReceivedAt)
            .Take(HistorySize)
            .Select(h => new HeartbeatHistoryDto(h.Status, h.ResponseTimeMs, h.ReceivedAt))
            .ToListAsync();

        if (heartbeats.Count == 0)
        {
            return Problem(detail: $"Service {name} not found", statusCode: StatusCodes.Status404NotFound);
        }

        return heartbeats;
    }

    private static ServiceStatusDto ToStatusDto(Heartbeat h) => new(
        h.ServiceName, CurrentStatus(h), h.ResponseTimeMs, h.ReceivedAt);

    private static string CurrentStatus(Heartbeat h)
    {
        var isTooOld = DateTime.UtcNow - h.ReceivedAt > TimeSpan.FromSeconds(MaxHeartbeatAgeSeconds);
        return h.Status == "DOWN" || isTooOld ? "DOWN" : "UP";
    }
}
