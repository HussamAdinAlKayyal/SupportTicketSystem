namespace SupportTicket.Application.Commands;

public record AddInternalNoteCommand(
    string TicketId,
    string UserId, 
    string Text);
