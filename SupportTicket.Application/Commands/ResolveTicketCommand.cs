namespace SupportTicket.Application.Commands;

public record ResolveTicketCommand(
    string TicketId,
    string AgentId,
    string Message);
