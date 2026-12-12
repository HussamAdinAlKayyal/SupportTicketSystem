namespace SupportTicket.Application.Dtos;

public record UserSummaryDto(
    string FullName,
    string Username,
    string Role,
    bool IsActive);
