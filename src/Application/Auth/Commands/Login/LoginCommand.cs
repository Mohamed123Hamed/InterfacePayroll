using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : ICommand<AuthResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IPasswordHasher passwordHasher,
    ITokenProvider tokenProvider) : ICommandHandler<LoginCommand, AuthResponse>
{
    public async Task<Result<AuthResponse>> Handle(LoginCommand command, CancellationToken cancellationToken = default)
    {
        string normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            return Result.Failure<AuthResponse>(AuthErrors.InvalidCredentials);
        }

        await auditLogRepository.AddAsync(
            AuditLog.Create(
                "Auth",
                user.Id,
                "Login",
                user.Email,
                $"User '{user.FullName}' ({user.Role}) signed in successfully.",
                dateTimeProvider.UtcNow),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        string token = tokenProvider.Create(user);
        return Result.Success(new AuthResponse(
            token,
            tokenProvider.ExpirationMinutes,
            user.Email,
            user.FullName,
            user.Role,
            user.EmployeeId));
    }
}
