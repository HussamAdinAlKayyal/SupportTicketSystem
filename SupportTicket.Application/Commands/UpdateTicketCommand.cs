namespace SupportTicket.Application.Commands;

public record UpdateTicketCommand(
    string TicketId,
    string OwnerId,
    string? Subject,
    string? Description,
    int? CategoryId);