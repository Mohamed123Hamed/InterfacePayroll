using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Users;
using SharedKernel;

namespace Application.Users;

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
