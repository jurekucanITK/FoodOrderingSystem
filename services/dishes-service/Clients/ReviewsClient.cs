using FoodOrdering.DishesService.Dtos;

namespace FoodOrdering.DishesService.Clients;

public class ReviewsClient(HttpClient http)
{
    // null = reviews-service ni dosegljiv ali je vrnil napako
    public async Task<DishRatingDto?> GetDishRatingAsync(int dishId)
    {
        try
        {
            return await http.GetFromJsonAsync<DishRatingDto>($"api/reviews/dish/{dishId}/average");
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }
}
