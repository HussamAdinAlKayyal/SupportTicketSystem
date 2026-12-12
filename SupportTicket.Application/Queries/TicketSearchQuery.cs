using SupportTicket.Application.Enums;

namespace SupportTicket.Application.Queries;

public record TicketSearchQuery(
    string TicketIdOrSubject,
    SearchForTicketByType SearchBy,
    string? Subject = null,
    string? TicketId = null);
