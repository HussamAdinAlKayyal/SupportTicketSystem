namespace SupportTicket.Api.Requests;

public record UpdateCategoryRequest(
    string? Name,
    string? Description);
