using eCommerce.OrderMicroservice.DataAccessLayer.Entities;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;

public record OrderAddRequest(Guid UserId, DateTime OrderDate,List<OrderItemAddRequest> OrderItems)
{
public OrderAddRequest() : this(default, default, default)
{
    
}
}