using System.Net;

namespace FoodOrdering.UsersService.Clients;

public class CartClient(HttpClient http)
{
    public async Task<bool> ClearCartAsync(int userId, string authorization)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/cart/{userId}");
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
            var response = await http.SendAsync(request);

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
