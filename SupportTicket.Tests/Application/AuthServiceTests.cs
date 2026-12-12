using SupportTicket.Application.Commands;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Services;

namespace SupportTicket.Tests.Application;

public class AuthServiceTests
{
    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsGeneratedAccessToken()
    {
        var authProvider = new FakeAuthProvider
        {
            LoginResult = new LoginProviderResult("user-1", [Roles.Customer, Roles.SupportAgent])
        };
        var jwtProvider = new FakeJwtProvider { Token = "generated-token" };
        var service = new AuthService(jwtProvider, authProvider);
        var command = new LoginCommand("user@example.com", "password");

        LoginResult result = await service.LoginAsync(command);

        Assert.Equal("generated-token", result.AccessToken);
        Assert.Equal(command, authProvider.LoginCommand);
        Assert.Equal("user-1", jwtProvider.Parameters!.UserId);
        Assert.Equal(command.Email, jwtProvider.Parameters.Email);
        Assert.Equal([Roles.Customer, Roles.SupportAgent], jwtProvider.Parameters.Roles);
    }

    [Fact]
    public async Task RegisterAsync_ValidUser_ReturnsTokenWithCustomerRole()
    {
        var authProvider = new FakeAuthProvider
        {
            RegistrationResult = new RegistrationProviderResult("new-user")
        };
        var jwtProvider = new FakeJwtProvider { Token = "registration-token" };
        var service = new AuthService(jwtProvider, authProvider);
        var command = new RegisterUserCommand(
            "Alex",
            "Customer",
            "alex.customer",
            "alex@example.com",
            "password");

        RegistrationResult result = await service.RegisterAsync(command);

        Assert.Equal("registration-token", result.AccessToken);
        Assert.Equal(command, authProvider.RegisterUserCommand);
        Assert.Equal("new-user", jwtProvider.Parameters!.UserId);
        Assert.Equal(command.Email, jwtProvider.Parameters.Email);
        Assert.Equal([Roles.Customer], jwtProvider.Parameters.Roles);
    }
}
