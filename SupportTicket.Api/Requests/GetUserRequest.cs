using SupportTicket.Application.Queries;

namespace SupportTicket.Api.Requests;

public record GetUserRequest(
    string? UserId,
    string? Username)
{
    public GetUserQuery ToQuery()
    {
        return new(UserId, Username);
    }
}