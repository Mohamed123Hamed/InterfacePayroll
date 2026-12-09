using Domain.Employees;
using FluentValidation;
using SharedKernel;

namespace Application.Employees.Commands.UpdateEmployee;

public sealed class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator(IDateTimeProvider dateTimeProvider)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Code)
            .MaximumLength(Employee.CodeMaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Code));

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(Employee.FullNameMaxLength);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email must be a valid email address.")
            .MaximumLength(Employee.EmailMaxLength);

        RuleFor(x => x.JobTitle)
            .NotEmpty().WithMessage("Job title is required.")
            .MaximumLength(Employee.JobTitleMaxLength);

        RuleFor(x => x.Department)
            .NotEmpty().WithMessage("Department is required.")
            .MaximumLength(Employee.DepartmentMaxLength);

        RuleFor(x => x.HireDate)
            .NotEmpty().WithMessage("Hire date is required.")
            .LessThanOrEqualTo(_ => dateTimeProvider.TodayUtc)
            .WithMessage("Hire date cannot be in the future.");

        RuleFor(x => x.BaseMonthlySalary)
            .GreaterThan(0m).WithMessage("Base monthly salary must be greater than 0.");

        RuleFor(x => x.TransportAllowance).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.HousingAllowance).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.OtherDeductions).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Status).IsInEnum();
    }
}
