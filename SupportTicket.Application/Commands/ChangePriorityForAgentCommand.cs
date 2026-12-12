using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Commands;

public record ChangePriorityForAgentCommand(
    string TicketId,
    string AgentId,
    TicketPriority Priority);