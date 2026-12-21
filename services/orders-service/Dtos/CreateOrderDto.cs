using System.ComponentModel.DataAnnotations;

namespace FoodOrdering.OrdersService.Dtos;

public record CreateOrderDto(
    [Required, MinLength(1), MaxLength(50)] List<CreateOrderItemDto> Items);
