using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.CategoriesService.Models;

public class Category
{
    public int Id { get; set; }

    [MaxLength(50)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string Description { get; set; } = "";
}
