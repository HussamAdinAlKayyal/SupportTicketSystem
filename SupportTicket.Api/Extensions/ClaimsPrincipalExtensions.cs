using SupportTicket.Api.Exceptions;
using System.Security.Claims;

namespace SupportTicket.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string GetId(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new MissingCredintialsException();
}
