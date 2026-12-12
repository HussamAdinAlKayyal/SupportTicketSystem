using SupportTicket.Application.Queries;

namespace SupportTicket.Api.Requests;

public record GetUsersRequest(int PageNumber)
{
    public GetUsersQuery ToQuery()
    {
        return new(PageNumber);
    }
}