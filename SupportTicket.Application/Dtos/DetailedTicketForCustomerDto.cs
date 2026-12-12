using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record DetailedTicketForCustomerDto(
    string TicketId,
    string Subject,
    string Description,
    TicketStatus Status,
    string CategoryName,
    string? AgentUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IEnumerable<MessageSummaryToCustomerDto> Comments);