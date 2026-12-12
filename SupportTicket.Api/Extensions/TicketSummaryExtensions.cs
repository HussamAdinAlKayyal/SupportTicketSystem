using SupportTicket.Api.Responses;
using SupportTicket.Application.Dtos;

namespace SupportTicket.Api.Extensions;

public static class TicketSummaryExtensions
{
    public static TicketSummaryForAdminResponse ToResponse(this TicketSummaryForAdminDto ticket)
    {
        return new TicketSummaryForAdminResponse(
            ticket.Subject,
            ticket.Status,
            ticket.Priority,
            ticket.CategoryName,
            ticket.OwnerUsername,
            ticket.AgentUsername,
            ticket.CreatedAt,
            ticket.UpdatedAt);
    }

    public static TicketSummaryForAgentResponse ToResponse(this TicketSummaryForAgentDto ticket)
    {
        return new TicketSummaryForAgentResponse(
            ticket.Subject,
            ticket.Status,
            ticket.Priority,
            ticket.CategoryName,
            ticket.OwnerUsername,
            ticket.CreatedAt,
            ticket.UpdatedAt);
    }

    public static TicketSummaryForCustomerResponse ToResponse(this TicketSummaryForCustomerDto ticket)
    {
        return new TicketSummaryForCustomerResponse(
            ticket.Subject,
            ticket.Status,
            ticket.CategoryName,
            ticket.CreatedAt,
            ticket.UpdatedAt);
    }
}
