using System.Net;

namespace FoodOrdering.DishesService.Clients;

public class CategoriesClient(HttpClient http)
{
    // true = obstaja, false = ne obstaja, null = categories-service ni dosegljiv
    public async Task<bool?> CategoryExistsAsync(int categoryId)
    {
        try
        {
            var response = await http.GetAsync($"api/categories/{categoryId}");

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
