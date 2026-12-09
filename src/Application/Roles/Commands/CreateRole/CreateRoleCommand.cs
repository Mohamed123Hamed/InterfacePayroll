using Application.Abstractions.Messaging;

namespace Application.Roles;

public sealed record CreateRoleCommand(
    string Name,
    string Description,
    IReadOnlyList<string> Permissions) : ICommand<RoleResponse>;
