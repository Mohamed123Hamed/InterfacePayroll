using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Roles;

public sealed record RoleResponse(
    Guid Id,
    string Name,
    string Description,
    IReadOnlyList<string> Permissions,
    DateTime CreatedAtUtc)
{
    public static RoleResponse FromEntity(Role role) => new(
        role.Id,
        role.Name,
        role.Description,
        role.GetPermissions(),
        role.CreatedAtUtc);
}

public sealed record SaveRoleRequest(string Name, string Description, IReadOnlyList<string> Permissions);

public sealed record GetRolesQuery : IQuery<IReadOnlyList<RoleResponse>>;

public sealed class GetRolesQueryHandler(
    IRoleRepository roleRepository,
    ICurrentUser currentUser) : IQueryHandler<GetRolesQuery, IReadOnlyList<RoleResponse>>
{
    public async Task<Result<IReadOnlyList<RoleResponse>>> Handle(
        GetRolesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<IReadOnlyList<RoleResponse>>(AuthErrors.Forbidden);
        }

        var roles = await roleRepository.GetAllAsync(cancellationToken);
        IReadOnlyList<RoleResponse> mapped = roles
            .OrderBy(r => r.Name)
            .Select(RoleResponse.FromEntity)
            .ToList();

        return Result.Success(mapped);
    }
}

public sealed record CreateRoleCommand(
    string Name,
    string Description,
    IReadOnlyList<string> Permissions) : ICommand<RoleResponse>;

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(250);
    }
}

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

public sealed record UpdateRoleCommand(
    Guid Id,
    string Name,
    string Description,
    IReadOnlyList<string> Permissions) : ICommand<RoleResponse>;

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(250);
    }
}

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

public sealed record GetRoleByIdQuery(Guid Id) : IQuery<RoleResponse>;

public sealed class GetRoleByIdQueryHandler(
    IRoleRepository roleRepository,
    ICurrentUser currentUser) : IQueryHandler<GetRoleByIdQuery, RoleResponse>
{
    public async Task<Result<RoleResponse>> Handle(GetRoleByIdQuery query, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<RoleResponse>(AuthErrors.Forbidden);
        }

        var role = await roleRepository.GetByIdAsync(query.Id, cancellationToken);
        return role is null
            ? Result.Failure<RoleResponse>(RoleErrors.NotFound(query.Id))
            : Result.Success(RoleResponse.FromEntity(role));
    }
}

public sealed record DeleteRoleCommand(Guid Id) : ICommand;

public sealed class DeleteRoleCommandValidator : AbstractValidator<DeleteRoleCommand>
{
    public DeleteRoleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Role ID is required.");
    }
}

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
