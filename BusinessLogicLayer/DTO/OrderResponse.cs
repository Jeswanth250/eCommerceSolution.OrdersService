namespace eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;

public record OrderResponse(Guid OrderId,Guid UserId,decimal TotalBill, DateTime OrderDate,List<OrderItemResponse> OrderItems,string? UserPersonName,string? Email)
{
    public OrderResponse() : this(default,default, default, default,default,default,default)
    {
    
    }
}