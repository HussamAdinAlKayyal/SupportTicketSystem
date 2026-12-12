using SupportTicket.Application.Enums;
using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Commands;

public record AssignOrTakeTicketCommand(
    string TicketId,
    string AgentId,
    TicketPriority Priority,
    OwneringType OwneringType);
