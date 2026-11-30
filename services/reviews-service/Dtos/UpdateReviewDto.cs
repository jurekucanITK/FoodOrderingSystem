using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.ReviewsService.Dtos;

public record UpdateReviewDto
{
    [Range(1, 5)]
    public int Rating { get; init; }

    [MaxLength(1000)]
    public string? Comment { get; init; }
}
