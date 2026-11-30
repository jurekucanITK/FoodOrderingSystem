namespace FoodOrdering.ReviewsService.Dtos;

public record ReviewDto(
    int Id,
    int UserId,
    int DishId,
    int Rating,
    string? Comment,
    int HelpfulCount,
    DateTime CreatedAt);
