using Microsoft.EntityFrameworkCore;
using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Enums;
using SupportTicket.Application.Mappers;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;
using SupportTicket.Infrastructure.Persistence;
using SupportTicket.Infrastructure.Persistence.Identity;
using System.Linq.Expressions;

namespace SupportTicket.Infrastructure.Repositories;

public class TicketRepository(ApplicationDbContext context) : ITicketRepository
{
    private const int PageSize = 10;

    private static IQueryable<Ticket> ApplyFilters(IQueryable<Ticket> tickets, TicketFilters query)
    {
        if (query.Status.HasValue)
        {
            tickets = tickets.Where(t => t.Status == query.Status.Value);
        }
        if (query.Priority.HasValue)
        {
            tickets = tickets.Where(t => t.Priority == query.Priority.Value);
        }
        if (query.CategoryId.HasValue)
        {
            tickets = tickets.Where(t => t.CategoryId == query.CategoryId.Value);
        }
        if (query.AgentId is not null)
        {
            tickets = tickets.Where(t => t.AgentId == query.AgentId);
        }
        if (query.CustomerId is not null)
        {
            tickets = tickets.Where(t => t.OwnerId == query.CustomerId);
        }
        if (query.CreationDate.HasValue)
        {
            DateTime start = query.CreationDate.Value.ToDateTime(TimeOnly.MinValue);
            DateTime end = start.AddDays(1);
            tickets = tickets.Where(t => t.CreatedAt >= start && t.CreatedAt < end);
        }
        if (query.LastUpdatingDate.HasValue)
        {
            DateTime start = query.LastUpdatingDate.Value.ToDateTime(TimeOnly.MinValue);
            DateTime end = start.AddDays(1);
            tickets = tickets.Where(t => t.UpdatedAt >= start && t.UpdatedAt < end);
        }

        return tickets;
    }

    private static IQueryable<Ticket> ApplySorting(IQueryable<Ticket> tickets, OrderByType orderBy, bool ascending)
    {
        Expression<Func<Ticket, object>> expression;
        switch (orderBy)
        {
            case OrderByType.CreatedAt:
                expression = t => t.CreatedAt;
                break;
            case OrderByType.UpdatedAt:
                expression = t => t.UpdatedAt;
                break;
            case OrderByType.Priority:
                expression = t => t.Priority!;
                break;
            default:
                return tickets;
        }
        if (ascending)
        {
            tickets = tickets.OrderBy(expression);
        }
        else
        {
            tickets = tickets.OrderByDescending(expression);
        }
        return tickets;
    }

    private static IQueryable<Ticket> ApplyListing(IQueryable<Ticket> tickets, TicketsListingQuery query)
    {
        return 
            ApplySorting(
                ApplyFilters(
                    tickets,
                    query.Filters),
                query.OrderBy,
                query.Ascending)
            .Skip(
                GetPageIndex(query.PageNumber) * PageSize)
            .Take(PageSize);
    }

    public async Task CreateAsync(Ticket ticket)
    {
        await context.Tickets.AddAsync(ticket);
    }

    public Task<bool> DoesAgentOwnTicket(string ticketId, string agentId)
    {
        return context.Tickets.AsNoTracking().AnyAsync(t => t.Id == ticketId && t.AgentId == agentId);
    }

    public Task<bool> DoesCustomerOwnTicket(string ticketId, string customerId)
    {
        return context.Tickets.AsNoTracking().AnyAsync(t => t.Id == ticketId && t.OwnerId == customerId);
    }

    public Task<bool> ExistsAsync(string id)
    {
        return context.Tickets.AsNoTracking().AnyAsync(t => t.Id == id);
    }

    public async Task<IEnumerable<TicketSummaryForAdminDto>> GetAllForAdminAsync(TicketsListingQuery query)
    {
        IQueryable<Ticket> tickets = ApplyListing(context.Tickets.AsNoTracking(), query);

        IQueryable<ApplicationUser> users = context.Users.AsNoTracking();

        return await (
            from ticket in tickets
            join category in context.Categories.AsNoTracking() on ticket.CategoryId equals category.Id
            join owner in users on ticket.OwnerId equals owner.Id
            join agent in users on ticket.AgentId equals agent.Id
            select ticket.ToTicketSummaryForAdminDto(category.Name, owner.UserName, agent.UserName)).ToListAsync();
    }

    public async Task<IEnumerable<TicketSummaryForAgentDto>> GetAllForAgentAsync(string agentId, TicketsListingQuery query)
    {
        IQueryable<Ticket> tickets = ApplyListing(context.Tickets.AsNoTracking().Where(t => t.AgentId == agentId), query);

        return await (
            from ticket in tickets
            join category in context.Categories.AsNoTracking() on ticket.CategoryId equals category.Id
            join owner in context.Users.AsNoTracking() on ticket.OwnerId equals owner.Id
            select ticket.ToTicketSummaryForAgentDto(category.Name, owner.UserName)).ToListAsync();
    }

    public async Task<IEnumerable<TicketSummaryForCustomerDto>> GetAllForCustomerAsync(string customerId, TicketsListingQuery query)
    {
        IQueryable<Ticket> tickets = ApplyListing(context.Tickets.AsNoTracking().Where(t => t.OwnerId == customerId), query);

        return await (
            from ticket in tickets
            join category in context.Categories.AsNoTracking() on ticket.CategoryId equals category.Id
            select ticket.ToTicketSummaryForCustomerDto(category.Name)).ToListAsync();
    }

    public Task<Ticket?> GetByIdAndAgentIdAsync(string ticketId, string agentId)
    {
        return context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.AgentId == agentId);
    }

    public Task<Ticket?> GetByIdAndCustomerIdAsync(string ticketId, string customerId)
    {
        return context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.OwnerId == customerId);
    }

    public Task<Ticket?> GetByIdAsync(string id)
    {
        return context.Tickets.FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<DetailedTicketForAdminDto?> GetDetailsForAdminAsync(TicketSearchQuery query)
    {
        IQueryable<ApplicationUser> users = context.Users.AsNoTracking();
        IQueryable<Ticket> tickets = context.Tickets.AsNoTracking();
        IQueryable<Message> messages = context.Messages.AsNoTracking();
        IQueryable<Category> categories = context.Categories.AsNoTracking();

        if (query.TicketId is not null)
        {
            tickets = tickets.Where(t => query.TicketId == t.Id);
        }
        else if (query.Subject is not null)
        {
            tickets = tickets.Where(t => query.Subject == t.Subject);
        }

        var ticketData = await (
            from ticket in tickets
            join category in categories on ticket.CategoryId equals category.Id
            join owner in users on ticket.OwnerId equals owner.Id
            join agent in users on ticket.AgentId equals agent.Id into agents
            from agent in agents.DefaultIfEmpty()
            select new 
            {
                Ticket = ticket,
                CategoryName = category.Name, 
                OwnerUsername = owner.UserName, 
                AgentUsername = agent.UserName,
            })
            .FirstOrDefaultAsync();

        if (ticketData == null) return null;

        List<MessageSummaryForAdminDto> messageDtos = await (
            from message in messages
            join user in users on message.UserId equals user.Id
            join ticket in tickets on message.TicketId equals ticket.Id
            select message.ToMessageSummaryForAdminDto(user.UserName)).ToListAsync();

        return ticketData.Ticket.ToDetailedTicketForAdminDto(
            ticketData.CategoryName,
            ticketData.OwnerUsername,
            ticketData.AgentUsername,
            messageDtos);
    }

    public async Task<DetailedTicketForAgentDto?> GetDetailsForAgentAsync(TicketSearchQuery query, string agentId)
    {
        IQueryable<ApplicationUser> users = context.Users.AsNoTracking();
        IQueryable<Message> messages = context.Messages.AsNoTracking();
        IQueryable<Category> categories = context.Categories.AsNoTracking();
        IQueryable<Ticket> tickets = context.Tickets.AsNoTracking();

        if (query.Subject is not null)
        {
            tickets = tickets.Where(t => query.Subject == t.Subject);
        }
        else if (query.TicketId is not null)
        {
            tickets = tickets.Where(t => query.TicketId == t.Id);
            messages = messages.Where(m => query.TicketId == m.TicketId);
        }

        var ticketData = await (
            from ticket in tickets
            join category in categories on ticket.CategoryId equals category.Id
            join owner in users on ticket.OwnerId equals owner.Id
            where ticket.AgentId == agentId
            select new
            {
                Ticket = ticket,
                CategoryName = category.Name,
                OwnerUsername = owner.UserName,
            })
            .FirstOrDefaultAsync();

        if (ticketData is null) return null;

        var messageDtos = 
            from message in messages
            join owner in users on message.UserId equals owner.Id
            join ticket in tickets on message.TicketId equals ticket.Id
            select new
            {
                Message = message,
                OwnerUsername = owner.UserName,
                TicketId = ticket.Id,
                ticket.Subject,
            };

        if (query.Subject is not null)
        {
            messageDtos = messageDtos.Where(m => m.Subject == query.Subject);
        }
        if (query.TicketId is not null)
        {
            messageDtos = messageDtos.Where(m => m.TicketId == query.TicketId);
        }

        var messageList = await messageDtos.Select(m => m.Message.ToMessageSummaryForAgentDto(m.OwnerUsername)).ToListAsync();

        return ticketData.Ticket.ToDetailedTicketForAgentDto(ticketData.CategoryName, ticketData.OwnerUsername, messageList);
    }

    public async Task<DetailedTicketForCustomerDto?> GetDetailsForCustomerAsync(TicketSearchQuery query, string customerId)
    {
        IQueryable<Message> messages = context.Messages.AsNoTracking();
        IQueryable<ApplicationUser> users = context.Users.AsNoTracking();
        IQueryable<Ticket> tickets = context.Tickets.AsNoTracking();
        IQueryable<Category> categories = context.Categories.AsNoTracking();

        if (query.TicketId is not null)
        {
            tickets = tickets.Where(t => t.Id == query.TicketId);
        }
        else if (query.Subject is not null)
        {
            tickets = tickets.Where(t => t.Subject == query.Subject);
        }

        var ticketData = await (
            from ticket in tickets
            join category in categories on ticket.CategoryId equals category.Id
            join owner in users on ticket.OwnerId equals owner.Id
            join agent in users on ticket.AgentId equals agent.Id into agents
            from agent in agents.DefaultIfEmpty()
            select new
            {
                Ticket = ticket,
                AgentUsername = agent.UserName,
                CategoryName = category.Name,
            })
            .FirstOrDefaultAsync();

        if (ticketData is null) return null;

        var messageDtos = 
            from message in messages
            join ticket in tickets on message.TicketId equals ticket.Id
            select new
            {
                Message = message,
                TicketId = ticket.Id,
                ticket.Subject,
            };

        if (query.TicketId is not null)
        {
            messageDtos = messageDtos.Where(m => m.TicketId == query.TicketId);
        }
        else if (query.Subject is not null)
        {
            messageDtos = messageDtos.Where(m => m.Subject == query.Subject);
        }

        List<MessageSummaryToCustomerDto> messageList = await messageDtos.Select(x => x.Message.ToMessageSummaryToCustomerDto()).ToListAsync();

        return ticketData.Ticket.ToDetailedTicketForCustomerDto(ticketData.AgentUsername, ticketData.CategoryName, messageList);
    }


    private static int GetPageIndex(int pageNumber)
    {
        return Math.Max(pageNumber - 1, 0);
    }
}
