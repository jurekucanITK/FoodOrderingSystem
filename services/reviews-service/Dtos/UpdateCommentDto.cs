using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.ReviewsService.Dtos;

public record UpdateCommentDto
{
    [MaxLength(1000)]
    public string? Comment { get; init; }
}
