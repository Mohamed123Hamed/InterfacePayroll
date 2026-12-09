using Application.Audit;
using Application.Employees;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;

namespace Web.Api.Controllers;

[Route("api/audit-logs")]
[Authorize(Roles = UserRoles.HR)]
public sealed class AuditLogsController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] GetAuditLogsQuery query, CancellationToken cancellationToken = default) =>
        Match(await GetQueryHandler<GetAuditLogsQuery, PagedResult<AuditLogResponse>>().Handle(query, cancellationToken));

    [HttpGet("{entityName}/{entityId:guid}")]
    public async Task<IActionResult> GetByEntity(string entityName, Guid entityId, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetEntityAuditLogsQuery, IReadOnlyList<AuditLogResponse>>()
            .Handle(new GetEntityAuditLogsQuery(entityName, entityId), cancellationToken));
}
