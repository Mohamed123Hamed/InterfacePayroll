using Application.Roles;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[Route("api/roles")]
[Authorize(Roles = UserRoles.HR)]
public sealed class RolesController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RoleResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetRolesQuery, IReadOnlyList<RoleResponse>>()
            .Handle(new GetRolesQuery(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RoleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetRoleByIdQuery, RoleResponse>()
            .Handle(new GetRoleByIdQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("permissions")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public IActionResult GetAvailablePermissions() => Ok(Permissions.All);

    [HttpPost]
    [ProducesResponseType(typeof(RoleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] SaveRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<CreateRoleCommand, RoleResponse>()
            .Handle(new CreateRoleCommand(request.Name, request.Description, request.Permissions), cancellationToken);

        return result.IsSuccess ? Created($"/api/roles/{result.Value.Id}", result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RoleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<UpdateRoleCommand, RoleResponse>()
            .Handle(new UpdateRoleCommand(id, request.Name, request.Description, request.Permissions), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<DeleteRoleCommand>()
            .Handle(new DeleteRoleCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : CustomResults.Problem(result, HttpContext);
    }
}
