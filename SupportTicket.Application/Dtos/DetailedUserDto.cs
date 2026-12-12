namespace SupportTicket.Application.Dtos;

public record DetailedUserDto(
    string Id,
    string FullName,
    string Username,
    DateTime RegisteredAt,
    string Email,
    string Role,
    bool IsActive);
