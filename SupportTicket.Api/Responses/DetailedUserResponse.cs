using SupportTicket.Application.Dtos;

namespace SupportTicket.Api.Responses;

public record DetailedUserResponse(
    string Id,
    string FullName,
    string Username,
    DateTime RegisteredAt,
    string Email,
    string Role,
    bool IsActive);