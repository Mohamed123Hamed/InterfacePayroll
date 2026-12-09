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
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? role = null,
        CancellationToken cancellationToken = default)
    {
        var result = await GetQueryHandler<GetUsersQuery, PagedResult<UserResponse>>()
            .Handle(new GetUsersQuery(page, pageSize, search, role), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetUserByIdQuery, UserResponse>()
            .Handle(new GetUserByIdQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<CreateUserCommand, UserResponse>()
            .Handle(
                new CreateUserCommand(request.FullName, request.Email, request.Password, request.Role, request.EmployeeId),
                cancellationToken);

        return result.IsSuccess ? Created($"/api/users/{result.Value.Id}", result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<UpdateUserCommand, UserResponse>()
            .Handle(
                new UpdateUserCommand(id, request.FullName, request.Email, request.Role, request.NewPassword, request.EmployeeId),
                cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPatch("{id:guid}/role")]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] AssignUserRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<AssignUserRoleCommand, UserResponse>()
            .Handle(new AssignUserRoleCommand(id, request.Role), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<DeleteUserCommand>()
            .Handle(new DeleteUserCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : CustomResults.Problem(result, HttpContext);
    }
}
