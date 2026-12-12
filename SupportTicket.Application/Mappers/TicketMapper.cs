using SupportTicket.Application.Dtos;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Application.Mappers;

public static class TicketMapper
{
    public static TicketSummaryForAdminDto ToTicketSummaryForAdminDto(this Ticket ticket, string categoryName, string ownerUsername, string agentUsername)
    {
        return new(
            ticket.Subject,
            ticket.Status,
            ticket.Priority!.Value,
            categoryName,
            ownerUsername,
            agentUsername,
            ticket.CreatedAt,
            ticket.UpdatedAt);
    }

    public static TicketSummaryForAgentDto ToTicketSummaryForAgentDto(this Ticket ticket, string categoryName, string ownerUsername)
    {
        return new(
            ticket.Subject,
            ticket.Status,
            ticket.Priority!.Value,
            categoryName,
            ownerUsername,
            ticket.CreatedAt,
            ticket.UpdatedAt);
    }

    public static TicketSummaryForCustomerDto ToTicketSummaryForCustomerDto(this Ticket ticket, string categoryName)
    {
        return new(
            ticket.Subject,
            ticket.Status,
            categoryName,
            ticket.CreatedAt,
            ticket.UpdatedAt);
    }

    public static DetailedTicketForAdminDto ToDetailedTicketForAdminDto(this Ticket ticket, string categoryName, string ownerUsername, string? agentUsername, IEnumerable<MessageSummaryForAdminDto> dtos)
    {
        return new(
                ticket.Id,
                ticket.Subject,
                ticket.Description,
                ticket.Status,
                ticket.Priority,
                categoryName,
                agentUsername,
                ownerUsername,
                ticket.CreatedAt,
                ticket.UpdatedAt,
                dtos);
    }

    public static DetailedTicketForAgentDto ToDetailedTicketForAgentDto(this Ticket ticket, string categoryName, string ownerUsername, IEnumerable<MessageSummaryForAgentDto> dtos)
    {
        return new(
                ticket.Id,
                ticket.Subject,
                ticket.Description,
                ticket.Status,
                ticket.Priority!.Value,
                categoryName,
                ownerUsername,
                ticket.CreatedAt,
                ticket.UpdatedAt,
                dtos);
    }

    public static DetailedTicketForCustomerDto ToDetailedTicketForCustomerDto(this Ticket ticket, string? agentUsername, string categoryName, IEnumerable<MessageSummaryToCustomerDto> dtos)
    {
        return new(
            ticket.Id,
            ticket.Subject,
            ticket.Description,
            ticket.Status,
            categoryName,
            agentUsername,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            dtos);
    }
}
