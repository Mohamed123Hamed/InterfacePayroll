using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Employees;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Employees.Commands.UpdateEmployee;

public sealed record UpdateEmployeeCommand(
    Guid Id,
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status,
    decimal TransportAllowance = 0m,
    decimal HousingAllowance = 0m,
    decimal OtherDeductions = 0m,
    string? Code = null) : ICommand<EmployeeResponse>;

public sealed class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator(IDateTimeProvider dateTimeProvider)
    {
        RuleFor(x => x.Id).NotEmpty();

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

public sealed class UpdateEmployeeCommandHandler(
    IEmployeeRepository employeeRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<UpdateEmployeeCommand, EmployeeResponse>
{
    public async Task<Result<EmployeeResponse>> Handle(
        UpdateEmployeeCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<EmployeeResponse>(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdAsync(command.Id, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.NotFound(command.Id));
        }

        string normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await employeeRepository.ExistsByEmailAsync(normalizedEmail, command.Id, cancellationToken))
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.EmailNotUnique(command.Email.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(command.Code))
        {
            string normalizedCode = command.Code.Trim().ToUpperInvariant();
            if (await employeeRepository.ExistsByCodeAsync(normalizedCode, command.Id, cancellationToken))
            {
                return Result.Failure<EmployeeResponse>(EmployeeErrors.CodeNotUnique(normalizedCode));
            }
        }

        string diffSummary = BuildDiffSummary(employee, command);
        DateTime now = dateTimeProvider.UtcNow;

        employee.Update(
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
            command.Code);

        employeeRepository.Update(employee);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(Employee),
                employee.Id,
                "Updated",
                currentUser.Email ?? "system",
                diffSummary,
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(EmployeeResponse.FromEntity(employee));
    }

    private static string BuildDiffSummary(Employee existing, UpdateEmployeeCommand updated)
    {
        var changes = new List<string>();
        if (!string.Equals(existing.FullName, updated.FullName.Trim(), StringComparison.Ordinal))
            changes.Add($"Name: '{existing.FullName}' -> '{updated.FullName.Trim()}'");
        if (!string.Equals(existing.Email, updated.Email.Trim().ToLowerInvariant(), StringComparison.Ordinal))
            changes.Add($"Email: '{existing.Email}' -> '{updated.Email.Trim().ToLowerInvariant()}'");
        if (!string.Equals(existing.JobTitle, updated.JobTitle.Trim(), StringComparison.Ordinal))
            changes.Add($"Job Title: '{existing.JobTitle}' -> '{updated.JobTitle.Trim()}'");
        if (!string.Equals(existing.Department, updated.Department.Trim(), StringComparison.Ordinal))
            changes.Add($"Department: '{existing.Department}' -> '{updated.Department.Trim()}'");
        if (existing.Status != updated.Status)
            changes.Add($"Status: {existing.Status} -> {updated.Status}");
        if (existing.BaseMonthlySalary != updated.BaseMonthlySalary)
            changes.Add($"Base Salary: {existing.BaseMonthlySalary:F2} -> {updated.BaseMonthlySalary:F2}");
        if (existing.TransportAllowance != updated.TransportAllowance)
            changes.Add($"Transport Allowance: {existing.TransportAllowance:F2} -> {updated.TransportAllowance:F2}");
        if (existing.HousingAllowance != updated.HousingAllowance)
            changes.Add($"Housing Allowance: {existing.HousingAllowance:F2} -> {updated.HousingAllowance:F2}");
        if (existing.OtherDeductions != updated.OtherDeductions)
            changes.Add($"Other Deductions: {existing.OtherDeductions:F2} -> {updated.OtherDeductions:F2}");
        if (existing.HireDate != updated.HireDate)
            changes.Add($"Hire Date: {existing.HireDate:yyyy-MM-dd} -> {updated.HireDate:yyyy-MM-dd}");

        return changes.Count > 0 ? string.Join("; ", changes) : "Updated employee record (no field values changed).";
    }
}
