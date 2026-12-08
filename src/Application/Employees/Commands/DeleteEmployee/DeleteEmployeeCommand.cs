using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Employees;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Employees.Commands.DeleteEmployee;

public sealed record DeleteEmployeeCommand(Guid Id) : ICommand;

public sealed class DeleteEmployeeCommandValidator : AbstractValidator<DeleteEmployeeCommand>
{
    public DeleteEmployeeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteEmployeeCommandHandler(
    IEmployeeRepository employeeRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<DeleteEmployeeCommand>
{
    public async Task<Result> Handle(DeleteEmployeeCommand command, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdAsync(command.Id, cancellationToken);
        if (employee is null)
        {
            return Result.Failure(EmployeeErrors.NotFound(command.Id));
        }

        employeeRepository.Remove(employee);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(Employee),
                employee.Id,
                "Deleted",
                currentUser.Email ?? "system",
                $"Deleted employee '{employee.FullName}' ({employee.Email}).",
                dateTimeProvider.UtcNow),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
