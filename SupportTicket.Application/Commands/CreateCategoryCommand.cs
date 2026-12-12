namespace SupportTicket.Application.Commands;

public record CreateCategoryCommand(
    string Name,
    string Description);
