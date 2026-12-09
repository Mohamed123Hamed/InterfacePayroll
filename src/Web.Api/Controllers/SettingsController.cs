using Application.Settings;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Api.Controllers;

[Route("api/settings")]
[Authorize]
public sealed class SettingsController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetSystemSettingsQuery, SystemSettingResponse>().Handle(new GetSystemSettingsQuery(), cancellationToken));

    [HttpPut]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> Update([FromBody] UpdateSystemSettingsCommand command, CancellationToken cancellationToken) =>
        Match(await GetCommandHandler<UpdateSystemSettingsCommand, SystemSettingResponse>().Handle(command, cancellationToken));
}
