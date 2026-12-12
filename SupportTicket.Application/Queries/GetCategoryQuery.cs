namespace SupportTicket.Application.Queries;

public record GetCategoryQuery(
    int? CategoryId,
    string? Name);
