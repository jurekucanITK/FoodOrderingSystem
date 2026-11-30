using System.Net;

namespace FoodOrdering.ReviewsService.Clients;

public class DishesClient(HttpClient http)
{
    public async Task<bool?> DishExistsAsync(int dishId)
    {
        try
        {
            var response = await http.GetAsync($"api/dishes/{dishId}");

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
