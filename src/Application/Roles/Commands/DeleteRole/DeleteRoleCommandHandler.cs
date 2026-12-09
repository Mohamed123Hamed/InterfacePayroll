using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using SharedKernel;

namespace Application.Roles;

public sealed class DeleteRoleCommandHandler(
    IRoleRepository roleRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<DeleteRoleCommand>
{
    public async Task<Result> Handle(DeleteRoleCommand command, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure(AuthErrors.Forbidden);
        }

        var role = await roleRepository.GetByIdAsync(command.Id, cancellationToken);
        if (role is null)
        {
            return Result.Failure(RoleErrors.NotFound(command.Id));
        }

        if (string.Equals(role.Name, UserRoles.HR, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role.Name, UserRoles.Employee, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(RoleErrors.SystemRoleProtected(role.Name));
        }

        roleRepository.Remove(role);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(Role),
                role.Id,
                "Deleted",
                currentUser.Email ?? "system",
                $"Deleted role '{role.Name}'.",
                dateTimeProvider.UtcNow),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
