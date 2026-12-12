namespace SupportTicket.Application.Queries;

public record TicketForCustomerQuery(
    string TicketId,
    string CustomerId);
