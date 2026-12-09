using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Users;

public sealed record UserResponse(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    Guid? EmployeeId,
    DateTime CreatedAtUtc)
{
    public static UserResponse FromEntity(User user) => new(
        user.Id,
        user.FullName,
        user.Email,
        user.Role,
        user.EmployeeId,
        user.CreatedAtUtc);
}

public sealed record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    string Role,
    Guid? EmployeeId = null);

public sealed record UpdateUserRequest(
    string FullName,
    string Email,
    string Role,
    string? NewPassword = null,
    Guid? EmployeeId = null);

public sealed record AssignUserRoleRequest(string? Role);

public sealed record GetUserByIdQuery(Guid Id) : IQuery<UserResponse>;

public sealed class GetUserByIdQueryHandler(
    IUserRepository userRepository,
    ICurrentUser currentUser) : IQueryHandler<GetUserByIdQuery, UserResponse>
{
    public async Task<Result<UserResponse>> Handle(GetUserByIdQuery query, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<UserResponse>(AuthErrors.Forbidden);
        }

        var user = await userRepository.GetByIdAsync(query.Id, cancellationToken);
        return user is null
            ? Result.Failure<UserResponse>(UserErrors.NotFound(query.Id))
            : Result.Success(UserResponse.FromEntity(user));
    }
}

public sealed record GetUsersQuery(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? Role = null) : IQuery<PagedResult<UserResponse>>;

public sealed class GetUsersQueryHandler(
    IUserRepository userRepository,
    ICurrentUser currentUser) : IQueryHandler<GetUsersQuery, PagedResult<UserResponse>>
{
    public async Task<Result<PagedResult<UserResponse>>> Handle(
        GetUsersQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<PagedResult<UserResponse>>(AuthErrors.Forbidden);
        }

        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize < 1 ? 10 : Math.Min(query.PageSize, 100);

        var paged = await userRepository.GetPagedAsync(page, pageSize, query.Search, query.Role, cancellationToken);
        var mapped = paged.Items.Select(UserResponse.FromEntity).ToList();
        return Result.Success(new PagedResult<UserResponse>(mapped, paged.Page, paged.PageSize, paged.TotalCount));
    }
}

public sealed record CreateUserCommand(
    string FullName,
    string Email,
    string Password,
    string Role,
    Guid? EmployeeId = null) : ICommand<UserResponse>;

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).WithMessage("Password must be at least 6 characters.");
        RuleFor(x => x.Role).NotEmpty().MaximumLength(50);
    }
}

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

public sealed record DeleteUserCommand(Guid Id) : ICommand;

public sealed class DeleteUserCommandValidator : AbstractValidator<DeleteUserCommand>
{
    public DeleteUserCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("User ID is required.");
    }
}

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

public sealed record UpdateUserCommand(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string? NewPassword = null,
    Guid? EmployeeId = null) : ICommand<UserResponse>;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Role).MaximumLength(50);
        RuleFor(x => x.NewPassword)
            .MinimumLength(6)
            .When(x => !string.IsNullOrWhiteSpace(x.NewPassword))
            .WithMessage("New password must be at least 6 characters.");
    }
}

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

public sealed record AssignUserRoleCommand(Guid Id, string? Role) : ICommand<UserResponse>;

public sealed class AssignUserRoleCommandValidator : AbstractValidator<AssignUserRoleCommand>
{
    public AssignUserRoleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("User ID is required.");
        RuleFor(x => x.Role).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.Role));
    }
}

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
