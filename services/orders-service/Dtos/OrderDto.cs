namespace FoodOrdering.OrdersService.Dtos;

public record OrderDto(
    int Id,
    int UserId,
    DateTime CreatedAt,
    decimal TotalPrice,
    string Status,
    List<OrderItemDto> Items);
