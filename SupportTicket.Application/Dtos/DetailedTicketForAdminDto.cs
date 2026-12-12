using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record DetailedTicketForAdminDto(
    string TicketId,
    string Subject,
    string Description,
    TicketStatus Status,
    TicketPriority? Priority,
    string CategoryName,
    string? AgentUserName,
    string CustomerUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IEnumerable<MessageSummaryForAdminDto> Messages);