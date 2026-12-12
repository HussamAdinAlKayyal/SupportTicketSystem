namespace SupportTicket.Api.Requests;

public record CreateCategoryRequest(
    string Name,
    string Description);
