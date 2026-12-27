using System.Text.Json.Serialization;

namespace FoodOrdering.HeartbeatService.Dtos;

public record ServiceStatusDto(
    [property: JsonPropertyName("imeStoritve")] string ServiceName,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("odzivniCasMs")] int ResponseTimeMs,
    [property: JsonPropertyName("zadnjiHeartbeat")] DateTime LastHeartbeat);
