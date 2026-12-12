namespace SupportTicket.Application.Commands;

public record CreateTicketCommand(
    string Subject,
    string Description,
    int CategoryId,
    string OwnerId);