using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using SharedKernel;

namespace Application.Users;

public sealed class CreateUserCommandHandler(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<CreateUserCommand, UserResponse>
{
    public async Task<Result<UserResponse>> Handle(
        CreateUserCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<UserResponse>(AuthErrors.Forbidden);
        }

        string normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await userRepository.ExistsByEmailAsync(normalizedEmail, null, cancellationToken))
        {
            return Result.Failure<UserResponse>(UserErrors.EmailNotUnique(command.Email.Trim()));
        }

        DateTime now = dateTimeProvider.UtcNow;
        var user = User.Create(
            command.Email,
            command.FullName,
            passwordHasher.Hash(command.Password),
            command.Role.Trim(),
            now,
            command.EmployeeId);

        await userRepository.AddAsync(user, cancellationToken);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(User),
                user.Id,
                "Created",
                currentUser.Email ?? "system",
                $"Created user '{user.FullName}' ({user.Email}) with role '{user.Role}'.",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(UserResponse.FromEntity(user));
    }
}
