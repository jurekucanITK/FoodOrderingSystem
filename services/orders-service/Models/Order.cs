using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.OrdersService.Models;

public class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Precision(10, 2)]
    public decimal TotalPrice { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "Pending";

    public List<OrderItem> Items { get; set; } = [];
}
