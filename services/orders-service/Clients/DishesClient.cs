using System.Net;

namespace FoodOrdering.OrdersService.Clients;

public record DishInfo(int Id, string Name, decimal Price, bool IsAvailable);

public record DishLookupResult(bool ServiceAvailable, DishInfo? Dish);

public class DishesClient(HttpClient http)
{
    public async Task<DishLookupResult> GetDishAsync(int dishId, string authorization, string correlationId)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/dishes/{dishId}");
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
            var response = await http.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                var dish = await response.Content.ReadFromJsonAsync<DishInfo>();
                return dish is null ? new DishLookupResult(false, null) : new DishLookupResult(true, dish);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new DishLookupResult(true, null);
            }

            return new DishLookupResult(false, null);
        }
        catch (HttpRequestException)
        {
            return new DishLookupResult(false, null);
        }
        catch (TaskCanceledException)
        {
            return new DishLookupResult(false, null);
        }
    }
}
