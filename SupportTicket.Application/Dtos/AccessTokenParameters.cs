namespace SupportTicket.Application.Dtos;

public record AccessTokenParameters(
    string UserId,
    string Email,
    IEnumerable<string> Roles);
