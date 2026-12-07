using System.Net;

namespace FoodOrdering.ReviewsService.Clients;

public class DishesClient(HttpClient http)
{
    public async Task<bool?> DishExistsAsync(int dishId, string authorization)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/dishes/{dishId}");
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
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
