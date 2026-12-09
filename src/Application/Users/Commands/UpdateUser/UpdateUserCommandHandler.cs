using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using SharedKernel;

namespace Application.Users;

public sealed class UpdateUserCommandHandler(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<UpdateUserCommand, UserResponse>
{
    public async Task<Result<UserResponse>> Handle(UpdateUserCommand command, CancellationToken cancellationToken = default)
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

        string normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await userRepository.ExistsByEmailAsync(normalizedEmail, command.Id, cancellationToken))
        {
            return Result.Failure<UserResponse>(UserErrors.EmailNotUnique(command.Email.Trim()));
        }

        string? hashedPassword = string.IsNullOrWhiteSpace(command.NewPassword)
            ? null
            : passwordHasher.Hash(command.NewPassword);

        DateTime now = dateTimeProvider.UtcNow;
        user.Update(command.FullName, command.Email, command.Role, command.EmployeeId, hashedPassword, now);
        userRepository.Update(user);

        string passwordNote = hashedPassword is not null ? ", Password=Changed" : string.Empty;
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(User),
                user.Id,
                "Updated",
                currentUser.Email ?? "system",
                $"Updated user '{user.FullName}' ({user.Email}), Role={(string.IsNullOrWhiteSpace(user.Role) ? "None" : user.Role)}{passwordNote}.",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(UserResponse.FromEntity(user));
    }
}
