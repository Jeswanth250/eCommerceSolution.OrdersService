using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using FluentValidation;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.Validators;

public class OrderAddRequestValidator:AbstractValidator<OrderAddRequest>
{
    public OrderAddRequestValidator()
    {
        RuleFor(temp=>temp.UserId).NotEmpty().WithErrorCode("User ID cant't be empty");
        RuleFor(temp=>temp.OrderDate).NotEmpty().WithErrorCode("OrderDate cant't be empty");
        RuleFor(temp=>temp.OrderItems).NotEmpty().WithErrorCode("Order Items cant't be empty");
    }
}