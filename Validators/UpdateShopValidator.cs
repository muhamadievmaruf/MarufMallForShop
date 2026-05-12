using FluentValidation;
using MarufMallForShop.Dtos;

namespace MarufMallForShop.Validators
{
    public class UpdateShopValidator : AbstractValidator<UpdateShopDto>
    {
        public UpdateShopValidator()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Некорректный Id");

            RuleFor(x => x.Name)
                .MinimumLength(2).WithMessage("Название минимум 2 символа")
                .MaximumLength(100).WithMessage("Название максимум 100 символов")
                .When(x => !string.IsNullOrWhiteSpace(x.Name));

            RuleFor(x => x.Description)
                .MinimumLength(5).WithMessage("Описание минимум 5 символов")
                .MaximumLength(500).WithMessage("Описание максимум 500 символов")
                .When(x => !string.IsNullOrWhiteSpace(x.Description));

            RuleFor(x => x.Address)
                .MinimumLength(5).WithMessage("Адрес минимум 5 символов")
                .MaximumLength(200).WithMessage("Адрес максимум 200 символов")
                .When(x => !string.IsNullOrWhiteSpace(x.Address));
        }
    }
}
