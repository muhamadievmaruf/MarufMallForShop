using FluentValidation;
using MarufMallForShop.Dtos;

namespace MarufMallForShop.Validators
{
    public class UpdateUserShopPasswordValidator : AbstractValidator<UpdateUserShopPasswordDto>
    {
        public UpdateUserShopPasswordValidator()
        {

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Номер телефона обязателен")
                .MinimumLength(9).WithMessage("Номер телефона минимум 9 символов");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Пароль обязателен")
                .MinimumLength(8).WithMessage("Пароль минимум 8 символов");
        }
    }
}
