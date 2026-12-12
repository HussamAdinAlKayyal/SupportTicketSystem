using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record DetailedTicketForAgentDto(
    string TicketId,
    string Subject,
    string Description,
    TicketStatus Status,
    TicketPriority Priority,
    string CategoryName,
    string CustomerUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IEnumerable<MessageSummaryForAgentDto> Messages);