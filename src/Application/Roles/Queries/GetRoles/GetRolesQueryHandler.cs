using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using SharedKernel;

namespace Application.Roles;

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
