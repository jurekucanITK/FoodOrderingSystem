using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FoodOrdering.DishesService.Models;

public class Dish
{
    public int Id { get; set; }

    [MaxLength(50)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string Description { get; set; } = "";

    [Column(TypeName = "numeric(10,2)")]
    public decimal Price { get; set; }

    public int CategoryId { get; set; }

    public bool IsAvailable { get; set; } = true;
}
