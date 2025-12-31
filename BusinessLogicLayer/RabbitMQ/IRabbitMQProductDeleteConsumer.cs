namespace eCommerce.OrderMicroservice.BusinessLogicLayer.RabbitMQ;

public interface IRabbitMQProductDeleteConsumer
{
    void Consume();
    void Dispose();
}