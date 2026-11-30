using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.ReviewsService.Dtos;

public record CreateReviewDto
{
    [Range(1, int.MaxValue)]
    public int UserId { get; init; }

    [Range(1, int.MaxValue)]
    public int DishId { get; init; }

    [Range(1, 5)]
    public int Rating { get; init; }

    [MaxLength(1000)]
    public string? Comment { get; init; }
}
