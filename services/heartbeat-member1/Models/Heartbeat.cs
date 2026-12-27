using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.HeartbeatService.Models;

public class Heartbeat
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string ServiceName { get; set; } = "";

    [MaxLength(10)]
    public string Status { get; set; } = "";

    public int ResponseTimeMs { get; set; }

    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
}
