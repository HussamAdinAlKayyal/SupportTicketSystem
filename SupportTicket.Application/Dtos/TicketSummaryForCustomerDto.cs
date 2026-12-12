using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record TicketSummaryForCustomerDto(
    string Subject,
    TicketStatus Status,
    string CategoryName,
    DateTime CreatedAt,
    DateTime UpdatedAt);