using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Dtos;

namespace SupportTicket.Application.Services;

public class AuthService(
    IJwtProvider jwtProvider,
    IAuthProvider authProvider)
{
    private readonly IJwtProvider jwtProvider = jwtProvider;

    private readonly IAuthProvider authProvider = authProvider;

    public async Task<LoginResult> LoginAsync(LoginCommand command)
    {
        LoginProviderResult result = await authProvider.LoginAsync(command);
        string accessToken = await jwtProvider.GenerateAccessTokenAsync(new(result.UserId, command.Email, result.Roles));
        return new LoginResult(accessToken);
    }

    public async Task<RegistrationResult> RegisterAsync(RegisterUserCommand command)
    {
        RegistrationProviderResult result = await authProvider.RegisterAsync(command);
        string accessToken = await jwtProvider.GenerateAccessTokenAsync(new(result.UserId, command.Email, [Roles.Customer]));
        return new RegistrationResult(accessToken);
    }
}
