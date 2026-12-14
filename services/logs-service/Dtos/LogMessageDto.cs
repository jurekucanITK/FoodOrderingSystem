namespace FoodOrdering.LogsService.Dtos;

public record LogMessageDto(
    DateTimeOffset Timestamp, string Level, string Url, string CorrelationId, string Service, string Message);