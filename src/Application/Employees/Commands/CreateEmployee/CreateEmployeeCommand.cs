using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Employees;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Employees.Commands.CreateEmployee;

public sealed record CreateEmployeeCommand(
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status = EmployeeStatus.Active,
    decimal TransportAllowance = 0m,
    decimal HousingAllowance = 0m,
    decimal OtherDeductions = 0m,
    string? Code = null) : ICommand<EmployeeResponse>;

public sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator(IDateTimeProvider dateTimeProvider)
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(Employee.FullNameMaxLength)
            .WithMessage($"Full name cannot exceed {Employee.FullNameMaxLength} characters.");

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

        RuleFor(x => x.TransportAllowance)
            .GreaterThanOrEqualTo(0m).WithMessage("Transport allowance cannot be negative.");

        RuleFor(x => x.HousingAllowance)
            .GreaterThanOrEqualTo(0m).WithMessage("Housing allowance cannot be negative.");

        RuleFor(x => x.OtherDeductions)
            .GreaterThanOrEqualTo(0m).WithMessage("Other deductions cannot be negative.");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status must be Active or Inactive.");
    }
}

public sealed class CreateEmployeeCommandHandler(
    IEmployeeRepository employeeRepository,
    IAuditLogRepository auditLogRepository,
    ISystemSettingRepository settingRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<CreateEmployeeCommand, EmployeeResponse>
{
    public async Task<Result<EmployeeResponse>> Handle(
        CreateEmployeeCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<EmployeeResponse>(AuthErrors.Forbidden);
        }

        string normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await employeeRepository.ExistsByEmailAsync(normalizedEmail, null, cancellationToken))
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.EmailNotUnique(command.Email.Trim()));
        }

        DateTime now = dateTimeProvider.UtcNow;
        var settings = await settingRepository.GetOrCreateAsync(cancellationToken);

        string resolvedCode;
        if (!string.IsNullOrWhiteSpace(command.Code))
        {
            resolvedCode = command.Code.Trim().ToUpperInvariant();
            if (await employeeRepository.ExistsByCodeAsync(resolvedCode, null, cancellationToken))
            {
                return Result.Failure<EmployeeResponse>(EmployeeErrors.CodeNotUnique(resolvedCode));
            }
        }
        else if (settings.AutoGenerateEmployeeCode)
        {
            resolvedCode = settings.ConsumeNextEmployeeCode(now);
            while (await employeeRepository.ExistsByCodeAsync(resolvedCode, null, cancellationToken))
            {
                resolvedCode = settings.ConsumeNextEmployeeCode(now);
            }
            settingRepository.Update(settings);
        }
        else
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.CodeRequired);
        }

        var employee = Employee.Create(
            command.FullName,
            command.Email,
            command.JobTitle,
            command.Department,
            command.HireDate,
            command.BaseMonthlySalary,
            command.Status,
            command.TransportAllowance,
            command.HousingAllowance,
            command.OtherDeductions,
            now,
            code: resolvedCode);

        await employeeRepository.AddAsync(employee, cancellationToken);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(Employee),
                employee.Id,
                "Created",
                currentUser.Email ?? "system",
                $"Created employee [{employee.Code}] '{employee.FullName}' ({employee.JobTitle}, {employee.Department}) with base salary {employee.BaseMonthlySalary:F2}.",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(EmployeeResponse.FromEntity(employee));
    }
}
