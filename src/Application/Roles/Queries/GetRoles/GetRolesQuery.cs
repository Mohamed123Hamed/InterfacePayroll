using Application.Abstractions.Messaging;

namespace Application.Roles;

public sealed record GetRolesQuery : IQuery<IReadOnlyList<RoleResponse>>;
