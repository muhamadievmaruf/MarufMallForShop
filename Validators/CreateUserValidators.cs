using FluentValidation;
using MarufMallForShop.Dtos;

namespace MarufMallForShop.Validators
{
    public class CreateUserValidators : AbstractValidator<CreateClientDto>
    {
        public CreateUserValidators()
        {
            RuleFor(x => x.Login)
                .NotEmpty().WithMessage("Логин обязателен")
                .MinimumLength(3).WithMessage("Минимум 3 символа")
                .MaximumLength(50).WithMessage("Максимум 50 символов");

            RuleFor(x => x.PasswordHash)
                .NotEmpty().WithMessage("Пароль обязателен")
                .MinimumLength(6).WithMessage("Минимум 6 символов");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Телефон обязателен");
        }
    }
}
