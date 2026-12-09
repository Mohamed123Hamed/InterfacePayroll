using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using SharedKernel;

namespace Application.Roles;

public sealed class UpdateRoleCommandHandler(
    IRoleRepository roleRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<UpdateRoleCommand, RoleResponse>
{
    public async Task<Result<RoleResponse>> Handle(
        UpdateRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<RoleResponse>(AuthErrors.Forbidden);
        }

        var role = await roleRepository.GetByIdAsync(command.Id, cancellationToken);
        if (role is null)
        {
            return Result.Failure<RoleResponse>(RoleErrors.NotFound(command.Id));
        }

        if (await roleRepository.ExistsByNameAsync(command.Name.Trim(), command.Id, cancellationToken))
        {
            return Result.Failure<RoleResponse>(RoleErrors.NameNotUnique(command.Name.Trim()));
        }

        DateTime now = dateTimeProvider.UtcNow;
        var permissions = command.Permissions ?? [];
        role.Update(command.Name, command.Description, permissions, now);
        roleRepository.Update(role);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(Role),
                role.Id,
                "Updated",
                currentUser.Email ?? "system",
                $"Updated role '{role.Name}' with {permissions.Count} permission(s).",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(RoleResponse.FromEntity(role));
    }
}
