using SupportTicket.Api.Exceptions;
using SupportTicket.Application.Enums;
using SupportTicket.Application.Queries;

namespace SupportTicket.Api.Requests;

public sealed record TicketSearchRequest(
    string? Subject,
    string? TicketId)
{
    public TicketSearchQuery ToQuery()
    {
        if (Subject is not null && TicketId is not null)
        {
            throw new QueryConflictException();
        }
        if (TicketId is not null)
        {
            return new(TicketId, SearchForTicketByType.TicketId, Subject, TicketId);
        }
        if (Subject is not null)
        {
            return new(Subject!, SearchForTicketByType.Subject, Subject, TicketId);
        }
        throw new QueryConflictException();
    }
}