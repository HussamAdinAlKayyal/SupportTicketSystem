using SupportTicket.Application.Dtos;

namespace SupportTicket.Application.Abstractions;

public interface IJwtProvider
{
    Task<string> GenerateAccessTokenAsync(AccessTokenParameters parameters);
}
