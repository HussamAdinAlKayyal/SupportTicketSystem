using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Commands;

public record ChangePriorityForAdminCommand(
    string TicketId,
    TicketPriority Priority);