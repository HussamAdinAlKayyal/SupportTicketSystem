using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Enums;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Application.Services;

public class TicketService(
    ITicketRepository ticketRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
{
    private readonly ITicketRepository ticketRepository = ticketRepository;

    private readonly IUserRepository userRepository = userRepository;

    private readonly IUnitOfWork unitOfWork = unitOfWork;

    public async Task AssignOrTakeTicketAsync(AssignOrTakeTicketCommand command)
    {
        await ThrowIfUserNotExistOrInactiveAsync(command.AgentId);
        Ticket ticket = await FindAsync(command.TicketId);
        if (command.OwneringType == OwneringType.Take)
        {
            ticket.Take(command.AgentId, command.Priority);
        }
        else if (command.OwneringType == OwneringType.Assign)
        {
            ticket.Assign(command.AgentId, command.Priority);
        }
        await unitOfWork.SaveChangesAsync();
    }

    public async Task ChangePriorityByAgentAsync(ChangePriorityForAgentCommand command)
    {
        await ThrowIfUserNotExistOrInactiveAsync(command.AgentId);
        Ticket ticket = await FindByAgentIdAsync(command.TicketId, command.AgentId);
        ticket.ChangePriority(command.Priority);
        await unitOfWork.SaveChangesAsync();
    }

    public async Task ChangePriorityByAdminAsync(ChangePriorityForAdminCommand command)
    {
        Ticket ticket = await FindAsync(command.TicketId);
        ticket.ChangePriority(command.Priority);
        await unitOfWork.SaveChangesAsync();
    }

    public async Task CreateAsync(CreateTicketCommand command)
    {
        await ThrowIfUserNotExistOrInactiveAsync(command.OwnerId);
        Ticket ticket = new(command.Subject, command.Description, command.CategoryId, command.OwnerId);
        await ticketRepository.CreateAsync(ticket);
        await unitOfWork.SaveChangesAsync();
    }

    private async Task<Ticket> FindAsync(string ticketId)
    {
        return await ticketRepository.GetByIdAsync(ticketId) ?? throw new EntityNotFoundException("ticket", "id", ticketId);
    }

    private async Task<Ticket> FindByAgentIdAsync(string ticketId, string agentId)
    {
        return await ticketRepository.GetByIdAndAgentIdAsync(ticketId, agentId) ?? throw new EntityNotFoundException("ticket", "id", ticketId);
    }

    private async Task<Ticket> FindByCustomerIdAsync(string ticketId, string customerId)
    {
        return await ticketRepository.GetByIdAndCustomerIdAsync(ticketId, customerId) ?? throw new EntityNotFoundException("ticket", "id", ticketId);
    }

    public async Task<DetailedTicketForAdminDto?> GetDetailsForAdminAsync(TicketSearchQuery query)
    {
        return await ticketRepository.GetDetailsForAdminAsync(query);
    }

    public async Task<DetailedTicketForAgentDto?> GetAsyncGetDetailsForAgentAsync(TicketSearchQuery query, string agentId)
    {
        await ThrowIfUserNotExistOrInactiveAsync(agentId);
        return await ticketRepository.GetDetailsForAgentAsync(query, agentId);
    }

    public async Task<DetailedTicketForCustomerDto?> GetDetailsForCustomerAsync(TicketSearchQuery query, string customerId)
    {
        await ThrowIfUserNotExistOrInactiveAsync(customerId);
        return await ticketRepository.GetDetailsForCustomerAsync(query, customerId);
    }

    public Task<IEnumerable<TicketSummaryForAdminDto>> GetAllForAdminAsync(TicketsListingQuery query)
    {
        return ticketRepository.GetAllForAdminAsync(query);
    }

    public async Task<IEnumerable<TicketSummaryForAgentDto>> GetAllForAgentAsync(string agentId, TicketsListingQuery query)
    {
        if (query.Filters.AgentId is not null)
        {
            throw new UnauthorizedAccessException("You are not authorized to filter using agent id.");
        }
        return await ticketRepository.GetAllForAgentAsync(agentId, query);
    }

    public async Task<IEnumerable<TicketSummaryForCustomerDto>> GetAllForCustomerAsync(string customerId, TicketsListingQuery query)
    {
        TicketFilters filters = query.Filters;
        if (filters.Priority is not null ||
            filters.CustomerId is not null ||
            filters.AgentId is not null ||
            query.OrderBy == OrderByType.Priority)
        {
            throw new UnauthorizedAccessException("You are not authorized to filter by priority, customer id, agent id, or sort by priority.");
        }
        return await ticketRepository.GetAllForCustomerAsync(customerId, query);
    }

    public async Task UnassignAsync(string ticketId)
    {
        Ticket ticket = await FindAsync(ticketId);
        ticket.Unassign();
        await unitOfWork.SaveChangesAsync();
    }

    public async Task ReopenAsync(ReopenTicketCommand command)
    {
        await ThrowIfUserNotExistOrInactiveAsync(command.CustomerId);
        Ticket ticket = await FindByCustomerIdAsync(command.TicketId, command.CustomerId);
        ticket.Reopen(command.Reason);
        await unitOfWork.SaveChangesAsync();
    }

    public async Task ResolveAsync(ResolveTicketCommand command)
    {
        await ThrowIfUserNotExistOrInactiveAsync(command.AgentId);
        Ticket ticket = await FindByAgentIdAsync(command.TicketId, command.AgentId);
        ticket.Resolve(command.Message);
        await unitOfWork.SaveChangesAsync();
    }

    public async Task SendCommentAsync(AddCommentCommand command)
    {
        await ThrowIfUserNotExistOrInactiveAsync(command.UserId);
        Ticket ticket;
        if (command.OwnerType == OwnerType.Customer)
        {
            ticket = await FindByCustomerIdAsync(command.TicketId, command.UserId);
            ticket.AddCommentFromCustomer(command.Text);
        }
        else if (command.OwnerType == OwnerType.Agent)
        {
            ticket = await FindByAgentIdAsync(command.TicketId, command.UserId);
            ticket.AddCommentFromSupportAgent(command.Text);
        }
        else
        {
            throw new InvalidCastException("Cannot cast OwnerType except to 'Agent' or 'Customer'.");
        }
        await unitOfWork.SaveChangesAsync();
    }

    public async Task SendInternalNoteAsync(string ticketId, string agentId, string text)
    {
        await ThrowIfUserNotExistOrInactiveAsync(agentId);
        Ticket ticket = await FindByAgentIdAsync(ticketId, agentId);
        ticket.AddInternalNote(text);
        await unitOfWork.SaveChangesAsync();
    }

    private async Task ThrowIfUserNotExistOrInactiveAsync(string userId)
    {
        if (!await userRepository.ExistsAsync(userId))
        {
            throw new EntityNotFoundException("user", "id", userId);
        }
        if (!await userRepository.IsActiveAsync(userId))
        {
            throw new InactiveUserException();
        }
    }

    public async Task UpdateAsync(UpdateTicketCommand command)
    {
        await ThrowIfUserNotExistOrInactiveAsync(command.OwnerId);
        Ticket ticket = await FindByCustomerIdAsync(command.TicketId, command.OwnerId);
        bool updated = ticket.Update(command.Subject, command.Description, command.CategoryId);
        if (updated)
        {
            await unitOfWork.SaveChangesAsync();
        }
    }
}
