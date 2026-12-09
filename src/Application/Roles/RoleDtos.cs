using Domain.Users;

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
