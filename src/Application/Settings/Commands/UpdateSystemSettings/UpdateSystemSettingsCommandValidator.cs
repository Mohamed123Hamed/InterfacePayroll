using Domain.Settings;
using FluentValidation;

namespace Application.Settings;

public sealed class UpdateSystemSettingsCommandValidator : AbstractValidator<UpdateSystemSettingsCommand>
{
    public UpdateSystemSettingsCommandValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(SystemSetting.CompanyNameMaxLength);
        RuleFor(x => x.EmployeeCodePrefix).NotEmpty().MaximumLength(SystemSetting.PrefixMaxLength);
        RuleFor(x => x.EmployeeCodeNextNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.EmployeeCodePadding).InclusiveBetween(1, 8);
        RuleFor(x => x.DefaultCurrency).NotEmpty().MaximumLength(10);
    }
}
