namespace FoodOrdering.DishesService.Dtos;

public record DishDto(int Id, string Name, string Description, decimal Price, int CategoryId, bool IsAvailable);
