namespace FoodOrdering.OrdersService.Dtos;

public record OrderItemDto(int Id, int DishId, string DishName, int Quantity, decimal PriceAtOrder);
