using System.Text.Json;
using RabbitMQ.Client;

namespace FoodOrdering.CategoriesService.Logging;
public class LogPublisher(IConfiguration config)
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(string level, string url, string correlationId, string message)
    {
        var log = new { timestamp = DateTime.UtcNow, level, url, correlationId, service = "categories-service", message };
        var body = JsonSerializer.SerializeToUtf8Bytes(log);

        // kanal ni varen za hkratno pošiljanje iz več zahtevkov, zato po en naenkrat
        await _lock.WaitAsync();
        try
        {
            if (_channel is not { IsOpen: true })
            {
                await ConnectAsync();
            }
            var properties = new BasicProperties { Persistent = true };
            await _channel!.BasicPublishAsync("logs", "log", false, properties, body);
        }
        catch (Exception ex)
        {
            // RabbitMQ ni dosegljiv: log se izgubi, storitev pa dela naprej
            Console.WriteLine($"Log not sent to RabbitMQ: {ex.Message}");
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task ConnectAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        var factory = new ConnectionFactory { Uri = new Uri(config["RABBITMQ_URL"]!) };
        _connection = await factory.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();
        await _channel.ExchangeDeclareAsync("logs", ExchangeType.Direct, durable: true);
        await _channel.QueueDeclareAsync("logs-queue", durable: true, exclusive: false, autoDelete: false);
        await _channel.QueueBindAsync("logs-queue", "logs", "log");
    }
}