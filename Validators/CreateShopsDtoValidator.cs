using FluentValidation;
using MarufMallForShop.Dtos;

namespace MarufMallForShop.Validators
{
    public class CreateShopsDtoValidator : AbstractValidator<CreateShopsDto>
    {
        public CreateShopsDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Название магазина обязательно")
                .MinimumLength(2).WithMessage("Название минимум 2 символа")
                .MaximumLength(100).WithMessage("Название максимум 100 символов");

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Описание обязательно")
                .MinimumLength(10).WithMessage("Описание минимум 10 символов")
                .MaximumLength(500).WithMessage("Описание максимум 500 символов");

            RuleFor(x => x.PhotoUrl)
                .NotEmpty().WithMessage("Фото обязательно");

            RuleFor(x => x.Address)
                .NotEmpty().WithMessage("Адрес обязателен")
                .MinimumLength(5).WithMessage("Адрес минимум 5 символов")
                .MaximumLength(255).WithMessage("Адрес максимум 255 символов");

            RuleFor(x => x.Login)
                .NotEmpty().WithMessage("Логин обязателен")
                .MinimumLength(4).WithMessage("Логин минимум 4 символа")
                .MaximumLength(50).WithMessage("Логин максимум 50 символов");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Пароль обязателен")
                .MinimumLength(8).WithMessage("Пароль минимум 8 символов")
                .Matches("[0-9]").WithMessage("Пароль должен содержать цифру");
        }
    }
}
