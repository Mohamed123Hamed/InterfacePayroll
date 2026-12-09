using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using SharedKernel;

namespace Application.Roles;

public sealed class CreateRoleCommandHandler(
    IRoleRepository roleRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<CreateRoleCommand, RoleResponse>
{
    public async Task<Result<RoleResponse>> Handle(
        CreateRoleCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<RoleResponse>(AuthErrors.Forbidden);
        }

        if (await roleRepository.ExistsByNameAsync(command.Name.Trim(), null, cancellationToken))
        {
            return Result.Failure<RoleResponse>(RoleErrors.NameNotUnique(command.Name.Trim()));
        }

        DateTime now = dateTimeProvider.UtcNow;
        var permissions = command.Permissions ?? [];
        var role = Role.Create(command.Name, command.Description, permissions, now);
        await roleRepository.AddAsync(role, cancellationToken);

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(Role),
                role.Id,
                "Created",
                currentUser.Email ?? "system",
                $"Created role '{role.Name}' with {permissions.Count} permission(s).",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(RoleResponse.FromEntity(role));
    }
}
