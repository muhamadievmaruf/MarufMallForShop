using FluentValidation;
using MarufMallForShop.Dtos;

namespace MarufMallForShop.Validators
{
    public class CreateClientValidators : AbstractValidator<CreateUserDto>
    {
        public CreateClientValidators()
        {
            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Телефон обязателен");
        }
    }
}
