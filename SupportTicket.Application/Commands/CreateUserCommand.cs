using SupportTicket.Application.Dtos;

namespace SupportTicket.Application.Commands;

public record CreateUserCommand(
    string FirstName,
    string LastName,
    string Username,
    string Email,
    string Password)
{
    public CreateUserDto ToCreateUserDto(string role)
    {
        return new(FirstName, LastName, Username, Email, Password, role);
    }
}