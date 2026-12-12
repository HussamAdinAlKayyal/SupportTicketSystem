using Microsoft.AspNetCore.Identity;
using SupportTicket.Infrastructure.Exceptions;

namespace SupportTicket.Infrastructure.Extensions;

public static class IdentityResultExtensions
{
    public static void ThrowIfDoesNotSucceed(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new IdentityException(result.Errors);
        }
    }
}
