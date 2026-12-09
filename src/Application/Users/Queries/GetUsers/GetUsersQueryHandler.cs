using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using SharedKernel;

namespace Application.Users;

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

        var paged = await userRepository.GetPagedAsync(query.Page, query.PageSize, query.Search, query.Role, cancellationToken);
        return Result.Success(paged.Map(UserResponse.FromEntity));
    }
}
