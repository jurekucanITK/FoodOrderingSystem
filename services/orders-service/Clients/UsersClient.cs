using System.Net;

namespace FoodOrdering.OrdersService.Clients;

public class UsersClient(HttpClient http)
{
    public async Task<bool?> UserExistsAsync(int userId)
    {
        try
        {
            var response = await http.GetAsync($"api/users/{userId}");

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
