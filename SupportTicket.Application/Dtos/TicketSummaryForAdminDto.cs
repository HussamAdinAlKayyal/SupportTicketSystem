using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record TicketSummaryForAdminDto(
    string Subject,
    TicketStatus Status,
    TicketPriority Priority,
    string CategoryName,
    string OwnerUsername,
    string AgentUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt);