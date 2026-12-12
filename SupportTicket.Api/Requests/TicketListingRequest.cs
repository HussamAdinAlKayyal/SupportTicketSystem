using SupportTicket.Application.Dtos;
using SupportTicket.Application.Enums;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Enums;

namespace SupportTicket.Api.Requests;

public sealed record TicketListingRequest(
    int PageNumber = 1,
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    int? CategoryId = null,
    string? AgentId = null,
    string? CustomerId = null,
    DateOnly? CreationDate = null,
    DateOnly? LastUpdatingDate = null,
    OrderByType OrderBy = OrderByType.CreatedAt,
    bool Ascending = true)
{

    public TicketsListingQuery ToQuery()
    {
        return new TicketsListingQuery(
            PageNumber,
            new TicketFilters(
                Status,
                Priority,
                CategoryId,
                AgentId,
                CustomerId,
                CreationDate,
                LastUpdatingDate),
            OrderBy,
            Ascending);
    }
}
