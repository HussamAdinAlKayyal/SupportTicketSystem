namespace SupportTicket.Application.Dtos;

public record CreateUserDto(
    string FirstName,
    string LastName,
    string Username,
    string Email,
    string Password,
    string Role);
