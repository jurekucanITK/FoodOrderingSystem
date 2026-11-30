using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.ReviewsService.Models;

public class Review
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int DishId { get; set; }

    public int Rating { get; set; }

    [MaxLength(1000)]
    public string? Comment { get; set; }

    public int HelpfulCount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
