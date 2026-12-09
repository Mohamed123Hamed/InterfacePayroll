using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using SharedKernel;

namespace Application.Roles;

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
