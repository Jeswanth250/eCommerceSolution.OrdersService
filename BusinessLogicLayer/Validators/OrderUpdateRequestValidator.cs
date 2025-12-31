using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using FluentValidation;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.Validators;


public class OrderUpdateRequestValidator:AbstractValidator<OrderUpdateRequest>
{
    public OrderUpdateRequestValidator()
    {
        RuleFor(temp=>temp.UserId).NotEmpty().WithErrorCode("User ID cant't be empty");
        RuleFor(temp=>temp.OrderId).NotEmpty().WithErrorCode("Order ID cant't be empty");
        RuleFor(temp=>temp.OrderDate).NotEmpty().WithErrorCode("OrderDate cant't be empty");
        RuleFor(temp=>temp.OrderItems).NotEmpty().WithErrorCode("Order Items ID cant't be empty");
    }
}