using System.Globalization;
using System.Text.Json;
using FoodOrdering.LogsService.Data;
using FoodOrdering.LogsService.Dtos;
using FoodOrdering.LogsService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace FoodOrdering.LogsService.Controllers;

[ApiController]
[Route("logs")]
[Authorize]
public class LogsController(LogsDbContext db, IConfiguration config) : ControllerBase
{
    // sporočilo z manjkajočim ali praznim (null) poljem je neveljavno
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    [HttpPost]
    [ProducesResponseType<ImportResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ImportResultDto>> Import()
    {
        try
        {
            var factory = new ConnectionFactory { Uri = new Uri(config["RABBITMQ_URL"]!) };
            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();
            await channel.ExchangeDeclareAsync("logs", ExchangeType.Direct, durable: true);
            await channel.QueueDeclareAsync("logs-queue", durable: true, exclusive: false, autoDelete: false);
            await channel.QueueBindAsync("logs-queue", "logs", "log");

            var savedCount = 0;
            ulong lastTag = 0;
            while (await channel.BasicGetAsync("logs-queue", autoAck: false) is { } result)
            {
                lastTag = result.DeliveryTag;
                try
                {
                    var message = JsonSerializer.Deserialize<LogMessageDto>(result.Body.Span, JsonOptions)!;
                    db.Logs.Add(new Log
                    {
                        Timestamp = message.Timestamp.UtcDateTime,
                        Level = message.Level,
                        Url = message.Url,
                        CorrelationId = message.CorrelationId,
                        Service = message.Service,
                        Message = message.Message
                    });
                    savedCount++;
                }
                catch (JsonException ex)
                {
                    // eno pokvarjeno sporočilo ne sme ustaviti prenosa ostalih
                    Console.WriteLine($"Invalid log message skipped: {ex.Message}");
                }
            }

            await db.SaveChangesAsync();

            // sporočila potrdimo šele po shranjevanju, da se ob napaki baze ne izgubijo
            if (lastTag > 0)
            {
                await channel.BasicAckAsync(lastTag, multiple: true);
            }

            return new ImportResultDto(savedCount);
        }
        catch (BrokerUnreachableException)
        {
            return Problem(detail: "RabbitMQ is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    [HttpGet("{dateFrom}/{dateTo}")]
    [ProducesResponseType<List<string>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<string>>> GetBetween(DateOnly dateFrom, DateOnly dateTo)
    {
        if (dateFrom > dateTo)
        {
            return Problem(detail: "dateFrom must not be after dateTo", statusCode: StatusCodes.Status400BadRequest);
        }

        // oba dneva sta vključena v celoti
        var from = dateFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var to = dateTo.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var logs = await db.Logs
            .AsNoTracking()
            .Where(l => l.Timestamp >= from && l.Timestamp <= to)
            .OrderBy(l => l.Timestamp)
            .ToListAsync();

        return logs.Select(FormatLog).ToList();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAll()
    {
        await db.Logs.ExecuteDeleteAsync();
        return NoContent();
    }

    private static string FormatLog(Log log)
    {
        var timestamp = log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss,fff", CultureInfo.InvariantCulture);
        return $"{timestamp} {log.Level.ToUpperInvariant()} {log.Url} Correlation: {log.CorrelationId} [{log.Service}] - {log.Message}";
    }
}