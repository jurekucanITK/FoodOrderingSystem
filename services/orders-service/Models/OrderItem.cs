using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.OrdersService.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public int DishId { get; set; }

    [MaxLength(150)]
    public string DishName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    [Precision(10, 2)]
    public decimal PriceAtOrder { get; set; }
}
