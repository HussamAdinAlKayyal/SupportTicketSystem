using SupportTicket.Application.Dtos;
using SupportTicket.Application.Enums;

namespace SupportTicket.Application.Queries;

public record TicketsListingQuery(
    int PageNumber,
    TicketFilters Filters,
    OrderByType OrderBy,
    bool Ascending);
