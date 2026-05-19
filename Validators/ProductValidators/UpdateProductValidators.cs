using FluentValidation;
using MarufMallForShop.Dtos;

namespace MarufMallForShop.Validators.ProductValidators
{
    public class UpdateProductValidators : AbstractValidator<UpdateProductDto>
    {
        public UpdateProductValidators()
        {
            RuleFor(x => x.Id)
                .GreaterThan(0).WithMessage("Id должен быть больше 0");

            RuleFor(x => x.Name)
                .MaximumLength(100).WithMessage("Название максимум 100 символов")
                .When(x => !string.IsNullOrWhiteSpace(x.Name));

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Описание максимум 1000 символов")
                .When(x => !string.IsNullOrWhiteSpace(x.Description));

            RuleFor(x => x.Price)
                .GreaterThanOrEqualTo(0).WithMessage("Цена не может быть отрицательной")
                .When(x => x.Price > 0);

            RuleFor(x => x.Discount)
                .InclusiveBetween(0, 100).WithMessage("Скидка должна быть от 0 до 100")
                .When(x => x.Discount > 0);
        }
    }
}
