using SupportTicket.Application.Dtos;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Application.Abstractions;

public interface ITicketRepository
{
    Task CreateAsync(Ticket ticket);
    Task<bool> DoesCustomerOwnTicket(string ticketId, string customerId);
    Task<bool> DoesAgentOwnTicket(string ticketId, string agentId);
    Task<bool> ExistsAsync(string id);
    Task<IEnumerable<TicketSummaryForAdminDto>> GetAllForAdminAsync(TicketsListingQuery query);
    Task<IEnumerable<TicketSummaryForAgentDto>> GetAllForAgentAsync(string agentId, TicketsListingQuery query);
    Task<IEnumerable<TicketSummaryForCustomerDto>> GetAllForCustomerAsync(string customerId, TicketsListingQuery query);
    Task<Ticket?> GetByIdAsync(string id);
    Task<Ticket?> GetByIdAndCustomerIdAsync(string ticketId, string customerId);
    Task<Ticket?> GetByIdAndAgentIdAsync(string ticketId, string agentId);
    Task<DetailedTicketForAdminDto?> GetDetailsForAdminAsync(TicketSearchQuery query);
    Task<DetailedTicketForAgentDto?> GetDetailsForAgentAsync(TicketSearchQuery query, string agentId);
    Task<DetailedTicketForCustomerDto?> GetDetailsForCustomerAsync(TicketSearchQuery query, string customerId);
}
