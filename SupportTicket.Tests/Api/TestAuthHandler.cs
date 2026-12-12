using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace SupportTicket.Tests.Api;

public class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string[] authHeader = Request.Headers.Authorization
            .ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (authHeader.Length < 3)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        string id = authHeader[1];
        string role = authHeader[2];
        IEnumerable<Claim> claims = [
            new(ClaimTypes.NameIdentifier, id), 
            new(ClaimTypes.Role, role)];
        ClaimsIdentity identity = new(claims, "Test");
        ClaimsPrincipal principal = new(identity);
        AuthenticationTicket ticket = new(principal, "TestScheme");
        AuthenticateResult result = AuthenticateResult.Success(ticket);
        return Task.FromResult(result);
    }
}
