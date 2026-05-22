using FluentValidation;
using MarufMallForShop.Dtos.Catedory;

namespace MarufMallForShop.Validators.CategoriesValidator
{
    public class CreatedCategoriValidator :AbstractValidator<CreatedCategoryDto>
    {
        public CreatedCategoriValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Название обязательно")
                .MaximumLength(100).WithMessage("Название слишком длинное");

            RuleFor(x => x.ParentId)
                .GreaterThanOrEqualTo(0)
                .WithMessage("ParentId не может быть отрицательным");

            RuleFor(x => x.ImageUrl)
                .NotEmpty().WithMessage("Фото обязательно");
        }
    }
}
