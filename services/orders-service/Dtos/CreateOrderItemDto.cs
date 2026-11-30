using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.OrdersService.Dtos;

public record CreateOrderItemDto(
    [Range(1, int.MaxValue)] int DishId,
    [Range(1, 50)] int Quantity);
