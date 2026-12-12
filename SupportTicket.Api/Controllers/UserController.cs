using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Services;

namespace SupportTicket.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UserController(UserService userService) : ControllerBase
{
    private readonly UserService userService = userService;
    
    [HttpPost("add/admin")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> CreateAdminAsync(CreateUserRequest request)
    {
        await userService.CreateAdminAsync(request.ToCommand());
        return NoContent();
    }

    [HttpPost("add/agent")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> CreateAgentAsync(CreateUserRequest request)
    {
        await userService.CreateAgentAsync(request.ToCommand());
        return NoContent();
    }

    [HttpGet]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> GetAllAsync([FromQuery] GetUsersRequest request)
    {
        return Ok(await userService.GetAllAsync(request.ToQuery()));
    }

    [HttpGet("details")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> GetAsync([FromQuery] GetUserRequest request)
    {
        DetailedUserDto? dto = await userService.GetAsync(request.ToQuery());
        if (dto is null) return NotFound();
        DetailedUserResponse response = new(
            dto.Id,
            dto.FullName,
            dto.Username,
            dto.RegisteredAt,
            dto.Email,
            dto.Role,
            dto.IsActive);
        return Ok(response);
    }

    [HttpPut("inactive/{userId:guid}")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> InactiveAsync(string userId)
    {
        await userService.InactiveAsync(userId);
        return NoContent();
    }

    [HttpPut("reactive/{userId:guid}")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> ReactiveAsync(string userId)
    {
        await userService.ReactiveAsync(userId);
        return NoContent();
    }
}
