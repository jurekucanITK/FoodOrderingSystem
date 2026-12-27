using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FoodOrdering.HeartbeatService.Dtos;

public record CreateHeartbeatDto(
    [property: JsonPropertyName("imeStoritve")]
    [Required, MaxLength(100)]
    string ServiceName,

    [property: JsonPropertyName("status")]
    [Required, RegularExpression("^(UP|DOWN)$")]
    string Status,

    [property: JsonPropertyName("odzivniCasMs")]
    [Required, Range(0, int.MaxValue)]
    int? ResponseTimeMs);
