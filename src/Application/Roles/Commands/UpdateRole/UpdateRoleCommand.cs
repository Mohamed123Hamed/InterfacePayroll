using Application.Abstractions.Messaging;

namespace Application.Roles;

public sealed record UpdateRoleCommand(
    Guid Id,
    string Name,
    string Description,
    IReadOnlyList<string> Permissions) : ICommand<RoleResponse>;
