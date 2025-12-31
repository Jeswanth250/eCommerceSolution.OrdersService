using eCommerce.OrderMicroservice.BusinessLogicLayer.RabbitMQ;
using Microsoft.Extensions.Hosting;

public class RabbitMQProductDeleteHostedService : BackgroundService
{
    private readonly IRabbitMQProductDeleteConsumer _consumer;

    public RabbitMQProductDeleteHostedService(IRabbitMQProductDeleteConsumer consumer)
    {
        _consumer = consumer;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _consumer.Consume();
        return Task.CompletedTask;
    }
}