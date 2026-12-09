using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using SharedKernel;

namespace Application.Users;

public sealed class DeleteUserCommandHandler(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<DeleteUserCommand>
{
    public async Task<Result> Handle(DeleteUserCommand command, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure(AuthErrors.Forbidden);
        }

        if (currentUser.UserId == command.Id)
        {
            return Result.Failure(UserErrors.CannotDeleteSelf);
        }

        var user = await userRepository.GetByIdAsync(command.Id, cancellationToken);
        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound(command.Id));
        }

        userRepository.Remove(user);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(User),
                user.Id,
                "Deleted",
                currentUser.Email ?? "system",
                $"Deleted user '{user.FullName}' ({user.Email}).",
                dateTimeProvider.UtcNow),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
