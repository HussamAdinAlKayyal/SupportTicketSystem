using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;

namespace SupportTicket.Application.Abstractions;

public interface IAuthProvider
{
    Task<LoginProviderResult> LoginAsync(LoginCommand command);
    Task<RegistrationProviderResult> RegisterAsync(RegisterUserCommand command);
}
