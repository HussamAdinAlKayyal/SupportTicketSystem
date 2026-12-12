using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record TicketSummaryForAgentDto(
    string Subject,
    TicketStatus Status,
    TicketPriority Priority,
    string CategoryName,
    string OwnerUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt);