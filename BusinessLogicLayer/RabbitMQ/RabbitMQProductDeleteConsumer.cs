using System.Text;
using System.Text.Json;
using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.RabbitMQ;

public class RabbitMQProductDeleteConsumer : IRabbitMQProductDeleteConsumer, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMQProductDeleteConsumer> _logger;
    private readonly IDistributedCache _distributedCache;

    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMQProductDeleteConsumer(
        IConfiguration configuration,
        ILogger<RabbitMQProductDeleteConsumer> logger,
        IDistributedCache distributedCache)
    {
        _configuration = configuration;
        _logger = logger;
        _distributedCache = distributedCache;
    }

    public void Consume()
    {
        EnsureConnection();

        if (_connection == null || _channel == null)
        {
            _logger.LogError("RabbitMQ connection could not be established (Delete consumer).");
            return;
        }

        string routingKey = "product.delete";
        string queueName = "orders.product.delete.queue";
        string exchangeName = _configuration["RabbitMQ_Products_Exchange"]!;

        _channel.ExchangeDeclare(exchangeName, ExchangeType.Direct, durable: true);
        _channel.QueueDeclare(queueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(queueName, exchangeName, routingKey);

        var consumer = new EventingBasicConsumer(_channel);

        consumer.Received += async (_, args) =>
        {
            try
            {
                string message = Encoding.UTF8.GetString(args.Body.ToArray());
                var payload = JsonSerializer.Deserialize<ProductDeleteMessage>(message);

                if (payload == null)
                {
                    _logger.LogWarning("Failed to deserialize product delete message: {Message}", message);
                    return;
                }

                await HandleProductDeletion(payload.ProductId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing product delete message");
            }
        };

        _channel.BasicConsume(queueName, autoAck: true, consumer: consumer);

        _logger.LogInformation("RabbitMQProductDeleteConsumer is now listening...");
    }

    private void EnsureConnection()
    {
        if (_connection is not null && _channel is not null)
            return;

        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ_HostName"],
            UserName = _configuration["RabbitMQ_UserName"],
            Password = _configuration["RabbitMQ_Password"],
            Port     = Convert.ToInt32(_configuration["RabbitMQ_Port"])
        };

        for (int attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _logger.LogInformation("Connected to RabbitMQ (delete consumer) on attempt {Attempt}", attempt);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "RabbitMQ not ready for delete consumer (attempt {Attempt}/10). Retrying in 3 seconds...",
                    attempt);

                Thread.Sleep(3000);
            }
        }
    }

    private async Task HandleProductDeletion(Guid productId)
    {
        _logger.LogInformation("Product deleted: {ProductId}", productId);

        string cacheKey = $"product:{productId}";
        await _distributedCache.RemoveAsync(cacheKey);
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
