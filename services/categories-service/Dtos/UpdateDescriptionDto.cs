using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.CategoriesService.Dtos;

public record UpdateDescriptionDto
{
    [Required, MaxLength(500)]
    public string Description { get; init; } = "";
}
