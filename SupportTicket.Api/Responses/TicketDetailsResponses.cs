using SupportTicket.Domain.Enums;

namespace SupportTicket.Api.Responses;

public sealed record TicketDetailsForAdminResponse(
    string TicketId,
    string Subject,
    string Description,
    TicketStatus Status,
    TicketPriority? Priority,
    string CategoryName,
    string? AgentUserName,
    string CustomerUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IEnumerable<TicketMessageResponse> Messages);

public sealed record TicketDetailsForAgentResponse(
    string TicketId,
    string Subject,
    string Description,
    TicketStatus Status,
    TicketPriority Priority,
    string CategoryName,
    string CustomerUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IEnumerable<TicketMessageResponse> Messages);

public sealed record TicketDetailsForCustomerResponse(
    string TicketId,
    string Subject,
    string Description,
    TicketStatus Status,
    string CategoryName,
    string? AgentUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IEnumerable<TicketCommentResponse> Comments);

public sealed record TicketMessageResponse(
    string Text,
    string SenderUsername,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    MessageType MessageType);

public sealed record TicketCommentResponse(
    string Text,
    DateTime CreatedAt,
    DateTime UpdatedAt);
