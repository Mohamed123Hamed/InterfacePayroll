using Application.Users;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[Route("api/users")]
[Authorize(Roles = UserRoles.HR)]
public sealed class UsersController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GetUsersQuery query, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetUsersQuery, PagedResult<UserResponse>>().Handle(query, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetUserByIdQuery, UserResponse>().Handle(new GetUserByIdQuery(id), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserCommand command, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<CreateUserCommand, UserResponse>().Handle(command, cancellationToken);
        return result.IsSuccess ? Created($"/api/users/{result.Value.Id}", result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken) =>
        Match(await GetCommandHandler<UpdateUserCommand, UserResponse>()
            .Handle(new UpdateUserCommand(id, request.FullName, request.Email, request.Role, request.NewPassword, request.EmployeeId), cancellationToken));

    [HttpPatch("{id:guid}/role")]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] AssignUserRoleRequest request, CancellationToken cancellationToken) =>
        Match(await GetCommandHandler<AssignUserRoleCommand, UserResponse>()
            .Handle(new AssignUserRoleCommand(id, request.Role), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        MatchNoContent(await GetCommandHandler<DeleteUserCommand>().Handle(new DeleteUserCommand(id), cancellationToken));
}
