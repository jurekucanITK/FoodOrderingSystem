using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.OrdersService.Dtos;

public record UpdateOrderItemDto([Range(1, 50)] int Quantity);
