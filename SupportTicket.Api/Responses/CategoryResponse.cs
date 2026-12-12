namespace SupportTicket.Api.Responses;

public sealed record CategoryResponse(
    int Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    DateTime UpdatedAt);
