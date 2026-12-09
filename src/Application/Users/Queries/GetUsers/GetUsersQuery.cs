using Application.Abstractions.Messaging;
using SharedKernel;

namespace Application.Users;

public sealed record GetUsersQuery(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? Role = null) : IQuery<PagedResult<UserResponse>>;
