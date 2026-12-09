using Application.Abstractions.Messaging;

namespace Application.Roles;

public sealed record GetRoleByIdQuery(Guid Id) : IQuery<RoleResponse>;
