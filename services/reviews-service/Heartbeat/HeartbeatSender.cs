using System.Diagnostics;
using FoodOrdering.ReviewsService.Data;

namespace FoodOrdering.ReviewsService.Heartbeat;

public class HeartbeatSender(IServiceScopeFactory scopeFactory, IConfiguration config) : BackgroundService
{
    private static readonly string[] UrlKeys =
        ["HEARTBEAT_URL_MEMBER1", "HEARTBEAT_URL_MEMBER2", "HEARTBEAT_URL_MEMBER3", "HEARTBEAT_URL_MEMBER4"];

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            do
            {
                await SendToAllAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            
        }
    }

    private async Task SendToAllAsync(CancellationToken stoppingToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var isUp = await CanConnectToDatabaseAsync(stoppingToken);
        var heartbeat = new
        {
            imeStoritve = "reviews-service",
            status = isUp ? "UP" : "DOWN",
            odzivniCasMs = (int)stopwatch.ElapsedMilliseconds
        };

        var urls = UrlKeys.Select(key => config[key]).Where(url => !string.IsNullOrEmpty(url));
        await Task.WhenAll(urls.Select(url => SendAsync(url!, heartbeat, stoppingToken)));
    }

    private async Task<bool> CanConnectToDatabaseAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ReviewsDbContext>();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            return await db.Database.CanConnectAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            return false;
        }
    }

    private async Task SendAsync(string url, object heartbeat, CancellationToken stoppingToken)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync($"{url}/api/heartbeats", heartbeat, stoppingToken);
            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"Heartbeat to {url} failed with status {(int)response.StatusCode}");
            }
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            Console.WriteLine($"Heartbeat not sent to {url}: {ex.Message}");
        }
    }
}
