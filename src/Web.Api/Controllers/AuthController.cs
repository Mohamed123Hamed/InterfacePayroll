using Application.Auth;
using Application.Auth.Commands.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginCommand command, CancellationToken cancellationToken) =>
        Match(await GetCommandHandler<LoginCommand, AuthResponse>().Handle(command, cancellationToken));
}
