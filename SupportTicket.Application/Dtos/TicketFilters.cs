using SupportTicket.Domain.Enums;

namespace SupportTicket.Application.Dtos;

public record TicketFilters(
    TicketStatus? Status,
    TicketPriority? Priority,
    int? CategoryId,
    string? AgentId,
    string? CustomerId,
    DateOnly? CreationDate,
    DateOnly? LastUpdatingDate);
