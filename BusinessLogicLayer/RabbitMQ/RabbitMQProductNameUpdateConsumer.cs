using System.Text;
using System.Text.Json;
using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.RabbitMQ;

public class RabbitMQProductNameUpdateConsumer : IRabbitMQProductNameUpdateConsumer, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMQProductNameUpdateConsumer> _logger;
    private readonly IDistributedCache _distributedCache;

    private IConnection? _connection;
    private IModel? _channel;

    public RabbitMQProductNameUpdateConsumer(
        IConfiguration configuration,
        ILogger<RabbitMQProductNameUpdateConsumer> logger,
        IDistributedCache distributedCache)
    {
        _configuration = configuration;
        _logger = logger;
        _distributedCache = distributedCache;
    }

    public void Consume()
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ_HostName"],
            UserName = _configuration["RabbitMQ_UserName"],
            Password = _configuration["RabbitMQ_Password"],
            Port     = Convert.ToInt32(_configuration["RabbitMQ_Port"])
        };
        _logger.LogInformation(
            $"Connecting to RabbitMQ at {factory.HostName}:{factory.Port}");

        // Retry until RabbitMQ is up
        for (int i = 0; i < 30; i++)
        {
            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _logger.LogInformation("RabbitMQ connection established.");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ not ready yet. Retrying in 3 seconds...");
                Thread.Sleep(3000);
            }
        }

        if (_connection == null || _channel == null)
        {
            _logger.LogError("Could not connect to RabbitMQ.");
            return;
        }

        string routingKey = "product.update.name";
        string queueName = "orders.product.update.name.queue";
        string exchangeName = _configuration["RabbitMQ_Products_Exchange"]!;

        _channel.ExchangeDeclare(exchangeName, ExchangeType.Direct, durable: true);
        _channel.QueueDeclare(queueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(queueName, exchangeName, routingKey);

        var consumer = new EventingBasicConsumer(_channel);

        consumer.Received += async (_, args) =>
        {
            string message = Encoding.UTF8.GetString(args.Body.ToArray());

            var product = JsonSerializer.Deserialize<ProductDTO>(message);

            if (product != null)
                await HandleProductUpdation(product);
        };

        _channel.BasicConsume(queueName, autoAck: true, consumer: consumer);
    }

    private async Task HandleProductUpdation(ProductDTO product)
    {
        _logger.LogInformation($"Product name updated {product.ProductId} -> {product.ProductName}");

        var cacheKey = $"product:{product.ProductId}";
        await _distributedCache.SetStringAsync(
            cacheKey,
            JsonSerializer.Serialize(product),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
