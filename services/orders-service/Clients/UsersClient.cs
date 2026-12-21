using System.Net;

namespace FoodOrdering.OrdersService.Clients;

public class UsersClient(HttpClient http)
{
    public async Task<bool?> UserExistsAsync(int userId, string authorization, string correlationId)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/users/{userId}");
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
