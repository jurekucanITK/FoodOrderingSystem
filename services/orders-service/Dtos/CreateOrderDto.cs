using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.OrdersService.Dtos;

public record CreateOrderDto(
    [Range(1, int.MaxValue)] int UserId,
    [Required, MinLength(1), MaxLength(50)] List<CreateOrderItemDto> Items);
