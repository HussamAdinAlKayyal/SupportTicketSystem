namespace SupportTicket.Api.Requests;

public sealed record UpdateTicketRequest(
    string? Subject, 
    string? Description,
    int? CategoryId);
