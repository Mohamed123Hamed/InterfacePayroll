using Application.Settings;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[Route("api/settings")]
[Authorize]
public sealed class SettingsController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetSystemSettingsQuery, SystemSettingResponse>()
            .Handle(new GetSystemSettingsQuery(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPut]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> Update([FromBody] UpdateSystemSettingsRequest request, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<UpdateSystemSettingsCommand, SystemSettingResponse>()
            .Handle(
                new UpdateSystemSettingsCommand(
                    request.CompanyName,
                    request.AutoGenerateEmployeeCode,
                    request.EmployeeCodePrefix,
                    request.EmployeeCodeNextNumber,
                    request.EmployeeCodePadding,
                    request.DefaultCurrency),
                cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }
}
