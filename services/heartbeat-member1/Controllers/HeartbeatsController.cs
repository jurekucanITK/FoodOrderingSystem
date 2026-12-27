using FoodOrdering.HeartbeatService.Data;
using FoodOrdering.HeartbeatService.Dtos;
using FoodOrdering.HeartbeatService.Models;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrdering.HeartbeatService.Controllers;

[ApiController]
[Route("api/heartbeats")]
public class HeartbeatsController(HeartbeatDbContext db) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<HeartbeatDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<HeartbeatDto>> Create(CreateHeartbeatDto dto)
    {
        var heartbeat = new Heartbeat
        {
            ServiceName = dto.ServiceName,
            Status = dto.Status,
            ResponseTimeMs = dto.ResponseTimeMs!.Value
        };
        db.Heartbeats.Add(heartbeat);
        await db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new HeartbeatDto(
            heartbeat.ServiceName, heartbeat.Status, heartbeat.ResponseTimeMs, heartbeat.ReceivedAt));
    }
}
