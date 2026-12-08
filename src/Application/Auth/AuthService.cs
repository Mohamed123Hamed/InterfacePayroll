using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthResponse(
    string AccessToken,
    int ExpiresInMinutes,
    string Email,
    string FullName,
    string Role,
    Guid? EmployeeId);

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public interface IAuthService
{
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITokenProvider tokenProvider,
    IValidator<LoginRequest> validator) : IAuthService
{
    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result.Failure<AuthResponse>(new ValidationError(
                validation.Errors.Select(e => Error.Validation(e.PropertyName, e.ErrorMessage)).ToArray()));
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Result.Failure<AuthResponse>(AuthErrors.InvalidCredentials);
        }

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
