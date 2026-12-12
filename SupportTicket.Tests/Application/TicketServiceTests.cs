using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Enums;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;
using SupportTicket.Application.Services;
using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Enums;

namespace SupportTicket.Tests.Application;

public class TicketServiceTests
{
    [Fact]
    public async Task CreateAsync_ActiveOwner_CreatesTicketAndSavesChanges()
    {
        var tickets = new FakeTicketRepository();
        var users = new FakeUserRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, users, unitOfWork);
        var command = new CreateTicketCommand("Subject", "Description", 2, "customer-1");

        await service.CreateAsync(command);

        Ticket created = Assert.IsType<Ticket>(tickets.CreatedTicket);
        Assert.Equal(command.Subject, created.Subject);
        Assert.Equal(command.Description, created.Description);
        Assert.Equal(command.CategoryId, created.CategoryId);
        Assert.Equal(command.OwnerId, created.OwnerId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAsync_MissingOwner_ThrowsAndDoesNotCreateTicket()
    {
        var tickets = new FakeTicketRepository();
        var users = new FakeUserRepository { Exists = false };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, users, unitOfWork);

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            service.CreateAsync(new CreateTicketCommand("Subject", "Description", 2, "missing")));

        Assert.Null(tickets.CreatedTicket);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAsync_InactiveOwner_ThrowsAndDoesNotCreateTicket()
    {
        var tickets = new FakeTicketRepository();
        var users = new FakeUserRepository { IsActive = false };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, users, unitOfWork);

        await Assert.ThrowsAsync<InactiveUserException>(() =>
            service.CreateAsync(new CreateTicketCommand("Subject", "Description", 2, "customer-1")));

        Assert.Null(tickets.CreatedTicket);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Theory]
    [InlineData(OwneringType.Assign, TicketStatus.Assigned)]
    [InlineData(OwneringType.Take, TicketStatus.Taken)]
    public async Task AssignOrTakeTicketAsync_ActiveOwnerAndOwnedTicket_AppliesOperationAndSaves(
        OwneringType owneringType,
        TicketStatus expectedStatus)
    {
        var ticket = CreateTicket();
        var tickets = new FakeTicketRepository { TicketToReturn = ticket, AgentOwnsTicket = true };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.AssignOrTakeTicketAsync(new AssignOrTakeTicketCommand(
            "ticket-1", "agent-1", TicketPriority.High, owneringType));

        Assert.Equal(expectedStatus, ticket.Status);
        Assert.Equal("agent-1", ticket.AgentId);
        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Equal("ticket-1", tickets.LastTicketId);
        Assert.Equal("agent-1", tickets.LastAgentId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task AssignOrTakeTicketAsync_InactiveAgent_ThrowsBeforeOwnershipCheck()
    {
        var tickets = new FakeTicketRepository();
        var users = new FakeUserRepository { IsActive = false };
        var service = new TicketService(tickets, users, new FakeUnitOfWork());

        await Assert.ThrowsAsync<InactiveUserException>(() => service.AssignOrTakeTicketAsync(
            new AssignOrTakeTicketCommand("ticket-1", "agent-1", TicketPriority.High, OwneringType.Assign)));

        Assert.Null(tickets.LastTicketId);
    }

    [Fact]
    public async Task AssignOrTakeTicketAsync_TicketNotOwnedByAgent_ThrowsUnauthorized()
    {
        var tickets = new FakeTicketRepository { AgentOwnsTicket = false };
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AssignOrTakeTicketAsync(
            new AssignOrTakeTicketCommand("ticket-1", "agent-1", TicketPriority.High, OwneringType.Assign)));

        Assert.Null(tickets.TicketToReturn);
    }

    [Fact]
    public async Task ChangePriorityByAgentAsync_ActiveAssignedAgent_ChangesPriorityAndSaves()
    {
        var ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Low);
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.ChangePriorityByAgentAsync(new ChangePriorityForAgentCommand(
            "ticket-1", "agent-1", TicketPriority.Critical));

        Assert.Equal(TicketPriority.Critical, ticket.Priority);
        Assert.Equal("agent-1", tickets.LastAgentId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task ChangePriorityByAgentAsync_TicketNotAssignedToAgent_ThrowsNotFound()
    {
        var tickets = new FakeTicketRepository { TicketToReturn = null };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            service.ChangePriorityByAgentAsync(new ChangePriorityForAgentCommand(
                "ticket-1", "agent-1", TicketPriority.High)));

        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task ChangePriorityByAdminAsync_ExistingTicket_ChangesPriorityAndSaves()
    {
        var ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Low);
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.ChangePriorityByAdminAsync(new ChangePriorityForAdminCommand("ticket-1", TicketPriority.High));

        Assert.Equal(TicketPriority.High, ticket.Priority);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task ChangePriorityByAdminAsync_MissingTicket_ThrowsNotFoundAndDoesNotSave()
    {
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(new FakeTicketRepository(), new FakeUserRepository(), unitOfWork);

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            service.ChangePriorityByAdminAsync(new ChangePriorityForAdminCommand("missing", TicketPriority.High)));

        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task GetDetailsForAdminAsync_QueryProvided_DelegatesToRepository()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = TicketSearch();

        var result = await service.GetDetailsForAdminAsync(query);

        Assert.Null(result);
        Assert.Equal(query, tickets.LastAdminSearchQuery);
    }

    [Fact]
    public async Task GetDetailsForAgentAsync_ActiveAgent_DelegatesToRepository()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = TicketSearch();

        var result = await service.GetAsyncGetDetailsForAgentAsync(query, "agent-1");

        Assert.Null(result);
        Assert.Equal(query, tickets.LastAgentSearchQuery);
        Assert.Equal("agent-1", tickets.LastAgentId);
    }

    [Fact]
    public async Task GetDetailsForAgentAsync_InactiveAgent_ThrowsBeforeRepositoryCall()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository { IsActive = false }, new FakeUnitOfWork());

        await Assert.ThrowsAsync<InactiveUserException>(() =>
            service.GetAsyncGetDetailsForAgentAsync(TicketSearch(), "agent-1"));

        Assert.Null(tickets.LastAgentSearchQuery);
    }

    [Fact]
    public async Task GetDetailsForCustomerAsync_ActiveCustomer_DelegatesToRepository()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = TicketSearch();

        var result = await service.GetDetailsForCustomerAsync(query, "customer-1");

        Assert.Null(result);
        Assert.Equal(query, tickets.LastCustomerSearchQuery);
        Assert.Equal("customer-1", tickets.LastCustomerId);
    }

    [Fact]
    public async Task GetDetailsForCustomerAsync_InactiveCustomer_ThrowsBeforeRepositoryCall()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository { IsActive = false }, new FakeUnitOfWork());

        await Assert.ThrowsAsync<InactiveUserException>(() =>
            service.GetDetailsForCustomerAsync(TicketSearch(), "customer-1"));

        Assert.Null(tickets.LastCustomerSearchQuery);
    }

    [Fact]
    public async Task GetAllForAdminAsync_QueryProvided_DelegatesToRepository()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = ListingQuery();

        await service.GetAllForAdminAsync(query);

        Assert.Equal(query, tickets.LastAdminListingQuery);
    }

    [Fact]
    public async Task GetAllForAgentAsync_AgentFilterProvided_ThrowsUnauthorized()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = ListingQuery(agentId: "another-agent");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAllForAgentAsync("agent-1", query));

        Assert.Null(tickets.LastAgentListingQuery);
    }

    [Fact]
    public async Task GetAllForAgentAsync_AuthorizedFilters_DelegatesToRepository()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = ListingQuery();

        await service.GetAllForAgentAsync("agent-1", query);

        Assert.Equal(query, tickets.LastAgentListingQuery);
        Assert.Equal("agent-1", tickets.LastAgentId);
    }

    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, false, true)]
    public async Task GetAllForCustomerAsync_RestrictedFilterOrSort_ThrowsUnauthorized(
        bool hasPriority,
        bool hasCustomerId,
        bool hasAgentId,
        bool sortsByPriority)
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = ListingQuery(
            priority: hasPriority ? TicketPriority.High : null,
            customerId: hasCustomerId ? "customer-2" : null,
            agentId: hasAgentId ? "agent-2" : null,
            orderBy: sortsByPriority ? OrderByType.Priority : OrderByType.CreatedAt);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            service.GetAllForCustomerAsync("customer-1", query));

        Assert.Null(tickets.LastCustomerListingQuery);
    }

    [Fact]
    public async Task GetAllForCustomerAsync_AllowedFilters_DelegatesToRepository()
    {
        var tickets = new FakeTicketRepository();
        var service = new TicketService(tickets, new FakeUserRepository(), new FakeUnitOfWork());
        var query = ListingQuery(status: TicketStatus.Open, categoryId: 2);

        await service.GetAllForCustomerAsync("customer-1", query);

        Assert.Equal(query, tickets.LastCustomerListingQuery);
        Assert.Equal("customer-1", tickets.LastCustomerId);
    }

    [Fact]
    public async Task UnassignAsync_AssignedTicket_UnassignsAndSaves()
    {
        var ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.High);
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.UnassignAsync("ticket-1");

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Null(ticket.AgentId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UnassignAsync_MissingTicket_ThrowsAndDoesNotSave()
    {
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(new FakeTicketRepository(), new FakeUserRepository(), unitOfWork);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.UnassignAsync("missing"));

        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task ReopenAsync_ActiveOwnerAndOwnedTicket_ReopensAndSaves()
    {
        var ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Medium);
        ticket.WorkOn();
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.ReopenAsync(new ReopenTicketCommand("ticket-1", "customer-1", "Issue returned."));

        Assert.Equal(MessageType.ReopenReason, Assert.Single(ticket.Messages).Type);
        Assert.Equal("customer-1", tickets.LastCustomerId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task ResolveAsync_ActiveAssignedAgent_ResolvesAndSaves()
    {
        var ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Medium);
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.ResolveAsync(new ResolveTicketCommand("ticket-1", "agent-1", "Issue resolved."));

        Assert.Equal(MessageType.ResolutionMessage, Assert.Single(ticket.Messages).Type);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task SendCommentAsync_CustomerOwner_AddsCustomerCommentAndSaves()
    {
        var ticket = CreateTicket();
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.SendCommentAsync(new AddCommentCommand(
            "ticket-1", "customer-1", "Additional details.", OwnerType.Customer));

        Assert.Equal(MessageType.Comment, Assert.Single(ticket.Messages).Type);
        Assert.Equal("customer-1", ticket.Messages[0].UserId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task SendCommentAsync_AssignedAgent_AddsAgentCommentAndSaves()
    {
        var ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.Medium);
        ticket.WorkOn();
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.SendCommentAsync(new AddCommentCommand(
            "ticket-1", "agent-1", "I am investigating.", OwnerType.Agent));

        Assert.Equal("agent-1", Assert.Single(ticket.Messages).UserId);
        Assert.Equal(TicketStatus.WaitingForCustomer, ticket.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task SendCommentAsync_UnsupportedOwnerType_ThrowsAndDoesNotSave()
    {
        var service = new TicketService(
            new FakeTicketRepository(),
            new FakeUserRepository(),
            new FakeUnitOfWork());

        await Assert.ThrowsAsync<InvalidCastException>(() => service.SendCommentAsync(new AddCommentCommand(
            "ticket-1", "user-1", "Comment.", (OwnerType)99)));
    }

    [Fact]
    public async Task SendInternalNoteAsync_ActiveAssignedAgent_AddsNoteAndSaves()
    {
        var ticket = CreateTicket();
        ticket.Assign("agent-1", TicketPriority.High);
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.SendInternalNoteAsync("ticket-1", "agent-1", "Internal note.");

        Assert.Equal(MessageType.InternalNote, Assert.Single(ticket.Messages).Type);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ChangedFields_UpdatesOwnedTicketAndSaves()
    {
        var ticket = CreateTicket();
        var tickets = new FakeTicketRepository { TicketToReturn = ticket };
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(tickets, new FakeUserRepository(), unitOfWork);

        await service.UpdateAsync(new UpdateTicketCommand(
            "ticket-1", "customer-1", "Updated subject", null, null));

        Assert.Equal("Updated subject", ticket.Subject);
        Assert.Equal("customer-1", tickets.LastCustomerId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_NoFieldsChanged_DoesNotSave()
    {
        var ticket = CreateTicket();
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(
            new FakeTicketRepository { TicketToReturn = ticket },
            new FakeUserRepository(),
            unitOfWork);

        await service.UpdateAsync(new UpdateTicketCommand("ticket-1", "customer-1", null, null, null));

        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_TicketNotOwnedByCustomer_ThrowsNotFoundAndDoesNotSave()
    {
        var unitOfWork = new FakeUnitOfWork();
        var service = new TicketService(new FakeTicketRepository(), new FakeUserRepository(), unitOfWork);

        await Assert.ThrowsAsync<EntityNotFoundException>(() =>
            service.UpdateAsync(new UpdateTicketCommand("ticket-1", "customer-1", "Updated", null, null)));

        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    private static Ticket CreateTicket()
    {
        return new Ticket("Subject", "Description", 2, "customer-1");
    }

    private static TicketSearchQuery TicketSearch()
    {
        return new TicketSearchQuery("ticket-1", SearchForTicketByType.TicketId);
    }

    private static TicketsListingQuery ListingQuery(
        TicketStatus? status = null,
        TicketPriority? priority = null,
        int? categoryId = null,
        string? customerId = null,
        string? agentId = null,
        OrderByType orderBy = OrderByType.CreatedAt)
    {
        return new TicketsListingQuery(
            1,
            new TicketFilters(status, priority, categoryId, agentId, customerId, null, null),
            orderBy,
            false);
    }
}
