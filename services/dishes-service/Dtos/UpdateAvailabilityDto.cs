using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.DishesService.Dtos;

public record UpdateAvailabilityDto
{
    [Required]
    public bool? IsAvailable { get; init; }
}
