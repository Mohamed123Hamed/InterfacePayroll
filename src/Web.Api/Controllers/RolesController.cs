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
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetRolesQuery, IReadOnlyList<RoleResponse>>().Handle(new GetRolesQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetRoleByIdQuery, RoleResponse>().Handle(new GetRoleByIdQuery(id), cancellationToken));

    [HttpGet("permissions")]
    public IActionResult GetAvailablePermissions() => Ok(Permissions.All);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<CreateRoleCommand, RoleResponse>().Handle(command, cancellationToken);
        return result.IsSuccess ? Created($"/api/roles/{result.Value.Id}", result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveRoleRequest request, CancellationToken cancellationToken) =>
        Match(await GetCommandHandler<UpdateRoleCommand, RoleResponse>()
            .Handle(new UpdateRoleCommand(id, request.Name, request.Description, request.Permissions), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        MatchNoContent(await GetCommandHandler<DeleteRoleCommand>().Handle(new DeleteRoleCommand(id), cancellationToken));
}
