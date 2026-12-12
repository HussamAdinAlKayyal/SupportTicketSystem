using SupportTicket.Application.Commands;

namespace SupportTicket.Api.Requests;

public record CreateUserRequest(
    string FirstName,
    string LastName,
    string Username,
    string Email,
    string Password)
{
    public CreateUserCommand ToCommand()
    {
        return new(FirstName, LastName, Username, Email, Password);
    }
}