namespace SupportTicket.Application.Dtos;

public record LoginProviderResult(
    string UserId,
    IEnumerable<string> Roles);
