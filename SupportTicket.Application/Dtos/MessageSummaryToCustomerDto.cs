namespace SupportTicket.Application.Dtos;

public record MessageSummaryToCustomerDto(
    string Text,
    DateTime CreatedAt,
    DateTime UpdatedAt);
