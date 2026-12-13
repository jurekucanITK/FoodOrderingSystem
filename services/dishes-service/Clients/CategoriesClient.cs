using System.Net;

namespace FoodOrdering.DishesService.Clients;

public class CategoriesClient(HttpClient http)
{
    // true = obstaja, false = ne obstaja, null = categories-service ni dosegljiv
    public async Task<bool?> CategoryExistsAsync(int categoryId, string authorization, string correlationId)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/categories/{categoryId}");
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
            var response = await http.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            return null;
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
