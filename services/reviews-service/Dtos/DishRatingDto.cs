namespace FoodOrdering.ReviewsService.Dtos;

public record DishRatingDto(int DishId, double? AverageRating, int ReviewCount);
