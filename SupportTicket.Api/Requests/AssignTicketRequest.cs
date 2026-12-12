using SupportTicket.Domain.Enums;

namespace SupportTicket.Api.Requests;

public sealed record AssignTicketRequest(
    TicketPriority Priority);
