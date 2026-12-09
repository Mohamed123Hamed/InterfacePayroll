using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using SharedKernel;

namespace Application.Users;

public sealed class AssignUserRoleCommandHandler(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<AssignUserRoleCommand, UserResponse>
{
    public async Task<Result<UserResponse>> Handle(AssignUserRoleCommand command, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<UserResponse>(AuthErrors.Forbidden);
        }

        var user = await userRepository.GetByIdAsync(command.Id, cancellationToken);
        if (user is null)
        {
            return Result.Failure<UserResponse>(UserErrors.NotFound(command.Id));
        }

        string previousRole = string.IsNullOrWhiteSpace(user.Role) ? "None" : user.Role;
        DateTime now = dateTimeProvider.UtcNow;
        user.AssignRole(command.Role, now);
        userRepository.Update(user);

        bool removed = string.IsNullOrWhiteSpace(command.Role);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(User),
                user.Id,
                removed ? "RoleRemoved" : "RoleAssigned",
                currentUser.Email ?? "system",
                removed
                    ? $"Removed role '{previousRole}' from user '{user.FullName}' ({user.Email})."
                    : $"Assigned role '{user.Role}' to user '{user.FullName}' ({user.Email}) (previous: '{previousRole}').",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(UserResponse.FromEntity(user));
    }
}
