using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Services;

namespace SupportTicket.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(AuthService authService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> LoginAsync([FromBody] LoginRequest request)
    {
        var result = await authService.LoginAsync(new LoginCommand(request.Email, request.Password));
        return Ok(new AuthResponse(result.AccessToken));
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> RegisterAsync([FromBody] RegisterRequest request)
    {
        var result = await authService.RegisterAsync(new RegisterUserCommand(
            request.FirstName,
            request.LastName,
            request.Username,
            request.Email,
            request.Password));

        return StatusCode(StatusCodes.Status201Created, new AuthResponse(result.AccessToken));
    }
}
