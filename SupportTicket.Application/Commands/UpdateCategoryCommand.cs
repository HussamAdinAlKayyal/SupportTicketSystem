namespace SupportTicket.Application.Commands;

public record UpdateCategoryCommand(
    int CategoryId,
    string? Name,
    string? Description);
