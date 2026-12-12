using Microsoft.AspNetCore.Identity;
using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Exceptions;
using SupportTicket.Infrastructure.Exceptions;
using SupportTicket.Infrastructure.Extensions;
using SupportTicket.Infrastructure.Persistence.Identity;

namespace SupportTicket.Infrastructure.Providers;

internal class AuthProvider(
    UserManager<ApplicationUser> userManager) : IAuthProvider
{
    private readonly UserManager<ApplicationUser> userManager = userManager;

    public async Task<LoginProviderResult> LoginAsync(LoginCommand command)
    {
        ApplicationUser user = await userManager.FindByEmailAsync(command.Email) ?? throw new EntityNotFoundException("user", "email", command.Email);
        if (!await userManager.CheckPasswordAsync(user, command.Password))
        {
            throw new WrongEmailOrPasswordException();
        }
        return new(user.Id, await userManager.GetRolesAsync(user));
    }

    public async Task<RegistrationProviderResult> RegisterAsync(RegisterUserCommand command)
    {
        ApplicationUser user = new(command.FirstName, command.LastName, command.Username, command.Email);
        IdentityResult result = await userManager.CreateAsync(user, command.Password);
        result.ThrowIfDoesNotSucceed();
        return new(user.Id);
    }
}
