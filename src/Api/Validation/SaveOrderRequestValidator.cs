namespace Api.Validation;

using CrossApp.Contracts;
using Core.Domain;
using FluentValidation;

public sealed class SaveOrderRequestValidator : AbstractValidator<SaveOrderRequest>
{
    public SaveOrderRequestValidator()
    {
        RuleFor(x => x.EffectiveCustomerId)
            .NotEmpty().WithMessage("Ідентифікатор клієнта обов'язковий.")
            .MaximumLength(50).WithMessage("Ідентифікатор клієнта не повинен перевищувати 50 символів.");

        RuleFor(x => x.Lines)
            .NotNull().WithMessage("Замовлення повинно містити хоча б один рядок товарів.")
            .NotEmpty().WithMessage("Замовлення повинно містити хоча б один рядок товарів.");

        RuleFor(x => x.Status)
            .Must(status => Enum.GetNames<OrderStatus>().Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Статус має бути Draft, Confirmed або Cancelled.");

        RuleForEach(x => x.Lines)
            .NotNull().WithMessage("Рядок замовлення не може бути порожнім.")
            .SetValidator(new SaveOrderLineRequestValidator());
    }
}

public sealed class SaveOrderLineRequestValidator : AbstractValidator<SaveOrderLineRequest>
{
    public SaveOrderLineRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("ID товару обов'язковий.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Назва товару обов'язкова.")
            .MaximumLength(200).WithMessage("Назва товару обов'язкова, до 200 символів.");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Ціна товару не може бути від'ємною.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Кількість має бути більшою за нуль.");
    }
}
