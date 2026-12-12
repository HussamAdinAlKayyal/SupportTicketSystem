using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Dtos;
using SupportTicket.Infrastructure.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SupportTicket.Infrastructure.Providers;

internal class JwtProvider(
    IOptions<JwtDetails> options) : IJwtProvider
{
    private readonly JwtDetails jwt = options.Value;

    public Task<string> GenerateAccessTokenAsync(AccessTokenParameters parameters)
    {
        List<Claim> claims = [
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Actort, parameters.UserId),
            new(JwtRegisteredClaimNames.NameId, parameters.UserId),
            new(JwtRegisteredClaimNames.Email, parameters.Email)];
        claims.AddRange(parameters.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
        SymmetricSecurityKey securityKey = new(Encoding.UTF8.GetBytes(jwt.Key));
        SigningCredentials signingCredentials = new(securityKey, SecurityAlgorithms.HmacSha256);
        JwtSecurityToken token = new(
            jwt.Issuer,
            jwt.Audience,
            claims,
            DateTime.Now,
            DateTime.Now.AddMinutes(jwt.ExpiresInMinutes),
            signingCredentials);
        string accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        return Task.FromResult(accessToken);
    }
}
