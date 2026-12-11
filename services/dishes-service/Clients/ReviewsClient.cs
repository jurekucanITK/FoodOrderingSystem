using FoodOrdering.DishesService.Dtos;

namespace FoodOrdering.DishesService.Clients;

public class ReviewsClient(HttpClient http)
{
    // null = reviews-service ni dosegljiv ali je vrnil napako
public async Task<DishRatingDto?> GetDishRatingAsync(int dishId, string authorization, string correlationId)    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/reviews/dish/{dishId}/average");
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
            var response = await http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content.ReadFromJsonAsync<DishRatingDto>();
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
