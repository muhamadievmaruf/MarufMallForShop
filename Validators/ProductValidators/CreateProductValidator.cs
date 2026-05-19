using FluentValidation;
using MarufMallForShop.Dtos;

namespace MarufMallForShop.Validators.ProductValidators
{
    public class CreateProductValidator : AbstractValidator<CreateProductDto>
    {
        public CreateProductValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Название обязательно")
                .MaximumLength(100).WithMessage("Название не должно быть больше 100 символов");

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Описание обязательно")
                .MaximumLength(1000).WithMessage("Описание не должно быть больше 1000 символов");

            RuleFor(x => x.Price)
                .GreaterThan(0).WithMessage("Цена должна быть больше 0");

            RuleFor(x => x.Photos)
                .NotEmpty().WithMessage("Добавьте хотя бы одно фото");

            RuleForEach(x => x.Photos)
                .NotEmpty().WithMessage("Ссылка на фото не может быть пустой");

            RuleFor(x => x.Sizes)
                .NotEmpty().WithMessage("Добавьте хотя бы один размер");

            RuleForEach(x => x.Sizes)
                .NotEmpty().WithMessage("Размер не может быть пустым");

            RuleFor(x => x.Colors)
                .NotEmpty().WithMessage("Добавьте хотя бы один цвет");

            RuleForEach(x => x.Colors)
                .NotEmpty().WithMessage("Цвет не может быть пустым");
        }
    }
}
