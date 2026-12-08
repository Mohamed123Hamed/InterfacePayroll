using Application.Auth;
using Application.Auth.Commands.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<LoginCommand, AuthResponse>()
            .Handle(new LoginCommand(request.Email, request.Password), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }
}
