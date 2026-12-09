using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Employees;
using Domain.Users;
using SharedKernel;

namespace Application.Employees.Commands.CreateEmployee;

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
