using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using FluentValidation;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.Validators;

public class OrderItemUpdateRequestValidator:AbstractValidator<OrderItemUpdateRequest>
{
    public OrderItemUpdateRequestValidator()
    {
        RuleFor(temp=>temp.ProductId).NotEmpty().WithErrorCode("Product ID cant't be empty");
        RuleFor(temp => temp.UnitPrice).NotEmpty().WithMessage("UnitPrice can't be empty").GreaterThan(0).WithMessage("UnitPrice must be greater than 0");
        RuleFor(temp=>temp.Quantity).NotEmpty().WithErrorCode("Quantity cant't be empty").GreaterThan(0).WithErrorCode("Quantity cant't be less or equal 0");
    }
}