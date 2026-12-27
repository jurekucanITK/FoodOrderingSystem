using System.Text.Json.Serialization;

namespace FoodOrdering.HeartbeatService.Dtos;

public record HeartbeatHistoryDto(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("odzivniCasMs")] int ResponseTimeMs,
    [property: JsonPropertyName("prejetOb")] DateTime ReceivedAt);
