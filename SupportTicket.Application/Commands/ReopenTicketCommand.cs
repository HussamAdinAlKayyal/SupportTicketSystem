namespace SupportTicket.Application.Commands;

public record ReopenTicketCommand(
    string TicketId,
    string CustomerId,
    string Reason);
