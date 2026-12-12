using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record MessageSummaryForAgentDto(
    string Text,
    string SenderUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    MessageType MessageType);
