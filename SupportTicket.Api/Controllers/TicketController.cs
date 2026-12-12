using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportTicket.Api.Defaults;
using SupportTicket.Api.Extensions;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Enums;
using SupportTicket.Application.Services;

namespace SupportTicket.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class TicketController(TicketService ticketService) : ControllerBase
{
    private readonly TicketService ticketService = ticketService;

    private string UserId => User.GetId();

    [HttpPost]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateTicketRequest request)
    {
        await ticketService.CreateAsync(new CreateTicketCommand(
            request.Subject,
            request.Description,
            request.CategoryId,
            UserId));

        return Created();
    }

    [HttpPut("{ticketId:guid}")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> UpdateAsync(
        string ticketId,
        [FromBody] UpdateTicketRequest request)
    {
        await ticketService.UpdateAsync(new UpdateTicketCommand(
            ticketId,
            UserId,
            request.Subject,
            request.Description,
            request.CategoryId));

        return NoContent();
    }

    [HttpPut("{ticketId:guid}/assignment")]
    [Authorize(Policies.CanAssignTickets)]
    public async Task<IActionResult> AssignAsync(
        string ticketId,
        [FromBody] AssignTicketRequest request)
    {
        try
        {
            await ticketService.AssignOrTakeTicketAsync(new AssignOrTakeTicketCommand(
                ticketId,
                UserId,
                request.Priority,
                OwneringType.Assign));
        }
        catch (Exception ex)
        {
            return Problem(ex.Message);
        }
        return NoContent();
    }

    [HttpPut("{ticketId:guid}/taking")]
    [Authorize(Policies.CanTakeTickets)]
    public async Task<IActionResult> TakeAsync(
        string ticketId,
        [FromBody] TakeTicketRequest request)
    {
        await ticketService.AssignOrTakeTicketAsync(new AssignOrTakeTicketCommand(
            ticketId,
            UserId,
            request.Priority,
            OwneringType.Take));

        return NoContent();
    }

    [HttpPut("admin/{ticketId:guid}/priority")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> ChangePriorityByAdminAsync(
        string ticketId,
        [FromBody] ChangePriorityRequest request)
    {
        await ticketService.ChangePriorityByAdminAsync(new ChangePriorityForAdminCommand(
            ticketId,
            request.Priority));

        return NoContent();
    }

    [HttpPut("agent/{ticketId:guid}/priority")]
    [Authorize(Roles = Roles.SupportAgent)]
    public async Task<IActionResult> ChangePriorityByAgentAsync(
        string ticketId,
        [FromBody] ChangePriorityRequest request)
    {
        await ticketService.ChangePriorityByAgentAsync(new ChangePriorityForAgentCommand(
            ticketId,
            UserId,
            request.Priority));

        return NoContent();
    }

    [HttpGet("admin/details")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<ActionResult<TicketDetailsForAdminResponse>> GetDetailsForAdminAsync(
        [FromQuery] TicketSearchRequest request)
    {
        var result = await ticketService.GetDetailsForAdminAsync(request.ToQuery());
        return result is null ? NotFound() : Ok(result.ToResponse());
    }

    [HttpGet("agent/details")]
    [Authorize(Roles = Roles.SupportAgent)]
    public async Task<ActionResult<TicketDetailsForAgentResponse>> GetDetailsForAgentAsync(
        [FromQuery] TicketSearchRequest request)
    {
        var result = await ticketService.GetAsyncGetDetailsForAgentAsync(request.ToQuery(), UserId);
        return result is null ? NotFound() : Ok(result.ToResponse());
    }

    [HttpGet("customer/details")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<ActionResult<TicketDetailsForCustomerResponse>> GetDetailsForCustomerAsync(
        [FromQuery] TicketSearchRequest request)
    {
        var result = await ticketService.GetDetailsForCustomerAsync(request.ToQuery(), UserId);
        return result is null ? NotFound() : Ok(result.ToResponse());
    }

    [HttpGet("admin")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<ActionResult<IEnumerable<TicketSummaryForAdminResponse>>> GetAllForAdminAsync(
        [FromQuery] TicketListingRequest request)
    {
        var results = await ticketService.GetAllForAdminAsync(request.ToQuery());
        return Ok(results.Select(r => r.ToResponse()));
    }

    [HttpGet("agent")]
    [Authorize(Roles = Roles.SupportAgent)]
    public async Task<ActionResult<IEnumerable<TicketSummaryForAgentResponse>>> GetAllForAgentAsync(
        [FromQuery] TicketListingRequest request)
    {
        var results = await ticketService.GetAllForAgentAsync(UserId, request.ToQuery());
        return Ok(results.Select(r => r.ToResponse()));
    }

    [HttpGet("customer")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<ActionResult<IEnumerable<TicketSummaryForCustomerResponse>>> GetAllForCustomerAsync(
        [FromQuery] TicketListingRequest request)
    {
        var results = await ticketService.GetAllForCustomerAsync(UserId, request.ToQuery());
        return Ok(results.Select(r => r.ToResponse()));
    }

    [HttpDelete("admin/{ticketId:guid}/unassign")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> UnassignAsync(string ticketId)
    {
        await ticketService.UnassignAsync(ticketId);
        return NoContent();
    }

    [HttpPost("customer/{ticketId:guid}/reopen")]
    [Authorize(Roles = Roles.Customer)]
    public async Task<IActionResult> ReopenAsync(
        string ticketId,
        [FromBody] ReopenTicketRequest request)
    {
        await ticketService.ReopenAsync(new ReopenTicketCommand(ticketId, UserId, request.Reason));
        return NoContent();
    }

    [HttpPost("agent/{ticketId:guid}/resolve")]
    [Authorize(Roles = Roles.SupportAgent)]
    public async Task<IActionResult> ResolveAsync(
        string ticketId,
        [FromBody] ResolveTicketRequest request)
    {
        await ticketService.ResolveAsync(new ResolveTicketCommand(ticketId, UserId, request.Message));
        return NoContent();
    }

    [HttpPost("agent/{ticketId:guid}/comments")]
    [Authorize(Policies.CanAddComments)]
    public async Task<IActionResult> AddAgentCommentAsync(
        string ticketId,
        [FromBody] AddCommentRequest request)
    {
        return await AddCommentAsync(ticketId, request, OwnerType.Agent);
    }

    [HttpPost("customer/{ticketId:guid}/comments")]
    [Authorize(Policies.CanAddComments)]
    public async Task<IActionResult> AddCustomerCommentAsync(
        string ticketId,
        [FromBody] AddCommentRequest request)
    {
        return await AddCommentAsync(ticketId, request, OwnerType.Customer);
    }

    private async Task<IActionResult> AddCommentAsync(
        string ticketId,
        AddCommentRequest request,
        OwnerType type)
    {
        await ticketService.SendCommentAsync(new AddCommentCommand(
            ticketId,
            UserId,
            request.Text,
            type));

        return NoContent();
    }

    [HttpPost("{ticketId:guid}/internal-notes")]
    [Authorize(Policies.CanAddInternalNotes)]
    public async Task<IActionResult> AddInternalNoteAsync(
        string ticketId,
        [FromBody] AddCommentRequest request)
    {
        await ticketService.SendInternalNoteAsync(ticketId, UserId, request.Text);
        return NoContent();
    }
}
