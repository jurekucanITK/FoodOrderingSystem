using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.CategoriesService.Dtos;

public record UpdateCategoryDto
{
    [Required, MaxLength(50)]
    public string Name { get; init; } = "";

    [Required, MaxLength(500)]
    public string Description { get; init; } = "";
}
