namespace SupportTicket.Api.Requests;

public sealed record CreateTicketRequest(
    string Subject,
    string Description,
    int CategoryId);
