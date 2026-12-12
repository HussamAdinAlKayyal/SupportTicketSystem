namespace SupportTicket.Application.Queries;

public record TicketForAgentQuery(
    string TicketId,
    string AgentId);
