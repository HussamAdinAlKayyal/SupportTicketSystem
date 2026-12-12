namespace SupportTicket.Application.Commands;

public record RegisterUserCommand(
    string FirstName,
    string LastName,
    string Username,
    string Email,
    string Password);
