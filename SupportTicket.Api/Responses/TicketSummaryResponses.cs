using SupportTicket.Domain.Enums;

namespace SupportTicket.Api.Responses;

public sealed record TicketSummaryForAdminResponse(
    string Subject,
    TicketStatus Status,
    TicketPriority Priority,
    string CategoryName,
    string OwnerUsername,
    string AgentUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record TicketSummaryForAgentResponse(
    string Subject,
    TicketStatus Status,
    TicketPriority Priority,
    string CategoryName,
    string OwnerUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record TicketSummaryForCustomerResponse(
    string Subject,
    TicketStatus Status,
    string CategoryName,
    DateTime CreatedAt,
    DateTime UpdatedAt);
