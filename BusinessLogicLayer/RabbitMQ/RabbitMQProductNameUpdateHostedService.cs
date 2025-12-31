using eCommerce.OrderMicroservice.BusinessLogicLayer.RabbitMQ;
using Microsoft.Extensions.Hosting;

public class RabbitMQProductNameUpdateHostedService : BackgroundService
{
    private readonly IRabbitMQProductNameUpdateConsumer _consumer;

    public RabbitMQProductNameUpdateHostedService(IRabbitMQProductNameUpdateConsumer consumer)
    {
        _consumer = consumer;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _consumer.Consume();
        return Task.CompletedTask;
    }
}