namespace FoodOrdering.LogsService.Models;

public class Log
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = "";
    public string Url { get; set; } = "";
    public string CorrelationId { get; set; } = "";
    public string Service { get; set; } = "";
    public string Message { get; set; } = "";
}