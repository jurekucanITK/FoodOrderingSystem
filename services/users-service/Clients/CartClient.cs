using System.Net;

namespace FoodOrdering.UsersService.Clients;

public class CartClient(HttpClient http)
{
    public async Task<bool> ClearCartAsync(int userId)
    {
        try
        {
            var response = await http.DeleteAsync($"api/cart/{userId}");

            return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }
}
