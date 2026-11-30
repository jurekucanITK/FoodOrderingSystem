using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.DishesService.Dtos;

public record UpdateDishDto
{
    [Required, MaxLength(50)]
    public string Name { get; init; } = "";

    [Required, MaxLength(500)]
    public string Description { get; init; } = "";

    [Range(typeof(decimal), "0.01", "1000")]
    public decimal Price { get; init; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }

    public bool IsAvailable { get; init; } = true;
}
