using Microsoft.EntityFrameworkCore;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Enums;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Enums;
using SupportTicket.Infrastructure;
using SupportTicket.Infrastructure.Persistence.Identity;
using SupportTicket.Infrastructure.Repositories;

namespace SupportTicket.Tests.Infrastructure;

public class TicketRepositoryTests(InfrastructureTestFixture fixture)
    : RepositoryTestBase(fixture), IClassFixture<InfrastructureTestFixture>
{
    private const int PageSize = 10;

    private int counter;

    private TicketRepository CreateRepository() => new(Context);

    private UnitOfWork CreateUnitOfWork() => new(Context);

    private async Task<ApplicationUser> AddUserAsync(string prefix)
    {
        counter++;
        ApplicationUser user = new(
            "First",
            "Last",
            $"{prefix}{counter}",
            $"{prefix}{counter}@example.com");
        Context.Users.Add(user);
        await Context.SaveChangesAsync();
        return user;
    }

    private async Task<Category> AddCategoryAsync(string name)
    {
        Category category = new(name, "Description");
        Context.Categories.Add(category);
        await Context.SaveChangesAsync();
        return category;
    }

    private async Task<Ticket> AddTicketAsync(
        Category category,
        ApplicationUser owner,
        string subject,
        Action<Ticket>? configure = null)
    {
        Ticket ticket = new(subject, "Description", category.Id, owner.Id);
        configure?.Invoke(ticket);
        Context.Tickets.Add(ticket);
        await Context.SaveChangesAsync();
        return ticket;
    }

    private async Task<Message> AddMessageAsync(
        Ticket ticket,
        ApplicationUser sender,
        string text,
        MessageType type = MessageType.Comment)
    {
        Message message = new(text, sender.Id, ticket.Id, type);
        Context.Messages.Add(message);
        await Context.SaveChangesAsync();
        return message;
    }

    private async Task SetTimestampsAsync(Ticket ticket, DateTime createdAt, DateTime updatedAt)
    {
        await Context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE [Tickets]
            SET [CreatedAt] = {createdAt}, [UpdatedAt] = {updatedAt}
            WHERE [Id] = {ticket.Id}
            """);
        Context.Entry(ticket).State = EntityState.Detached;
    }

    private static TicketsListingQuery CreateListingQuery(
        int pageNumber = 1,
        TicketFilters? filters = null,
        OrderByType orderBy = OrderByType.CreatedAt,
        bool ascending = true)
    {
        return new(
            pageNumber,
            filters ?? new TicketFilters(null, null, null, null, null, null, null),
            orderBy,
            ascending);
    }

    [Fact]
    public async Task CreateAsync_ValidTicket_ShouldBeStored()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        DateTime from = DateTime.Now;
        Ticket ticket = new("Ticket subject", "Ticket description", category.Id, owner.Id);

        await CreateRepository().CreateAsync(ticket);
        await CreateUnitOfWork().SaveChangesAsync();
        DateTime to = DateTime.Now;

        Ticket? stored = await Context.Tickets.FindAsync([ticket.Id], CancellationToken);
        Assert.NotNull(stored);
        Assert.Equal(ticket.Subject, stored.Subject);
        Assert.Equal(ticket.Description, stored.Description);
        Assert.Equal(category.Id, stored.CategoryId);
        Assert.Equal(owner.Id, stored.OwnerId);
        Assert.Equal(TicketStatus.Open, stored.Status);
        Assert.Null(stored.AgentId);
        Assert.Null(stored.Priority);
        Assert.InRange(stored.CreatedAt, from, to);
        Assert.InRange(stored.UpdatedAt, from, to);
    }

    [Fact]
    public async Task ExistsAsync_ExistingTicket_ReturnsTrue()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Ticket subject");

        Assert.True(await CreateRepository().ExistsAsync(ticket.Id));
    }

    [Fact]
    public async Task ExistsAsync_MissingTicket_ReturnsFalse()
    {
        Assert.False(await CreateRepository().ExistsAsync(Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task GetByIdAsync_ExistingTicket_ReturnsTicket()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Ticket subject");

        Ticket? result = await CreateRepository().GetByIdAsync(ticket.Id);

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.Id);
        Assert.Equal(ticket.Subject, result.Subject);
    }

    [Fact]
    public async Task GetByIdAsync_MissingTicket_ReturnsNull()
    {
        Assert.Null(await CreateRepository().GetByIdAsync(Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task GetByIdAndAgentIdAsync_MatchingAgent_ReturnsTicket()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Ticket subject",
            t => t.Assign(agent.Id, TicketPriority.Medium));

        Ticket? result = await CreateRepository().GetByIdAndAgentIdAsync(ticket.Id, agent.Id);

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.Id);
        Assert.Equal(agent.Id, result.AgentId);
    }

    [Fact]
    public async Task GetByIdAndAgentIdAsync_DifferentAgent_ReturnsNull()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        ApplicationUser otherAgent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Ticket subject",
            t => t.Assign(agent.Id, TicketPriority.Medium));

        Assert.Null(await CreateRepository().GetByIdAndAgentIdAsync(ticket.Id, otherAgent.Id));
        Assert.Null(await CreateRepository().GetByIdAndAgentIdAsync(Guid.NewGuid().ToString(), agent.Id));
    }

    [Fact]
    public async Task GetByIdAndCustomerIdAsync_MatchingCustomer_ReturnsTicket()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Ticket subject");

        Ticket? result = await CreateRepository().GetByIdAndCustomerIdAsync(ticket.Id, owner.Id);

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.Id);
        Assert.Equal(owner.Id, result.OwnerId);
    }

    [Fact]
    public async Task GetByIdAndCustomerIdAsync_DifferentCustomer_ReturnsNull()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        ApplicationUser otherCustomer = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Ticket subject");

        Assert.Null(await CreateRepository().GetByIdAndCustomerIdAsync(ticket.Id, otherCustomer.Id));
        Assert.Null(await CreateRepository().GetByIdAndCustomerIdAsync(Guid.NewGuid().ToString(), owner.Id));
    }

    [Fact]
    public async Task DoesAgentOwnTicket_AssignedAgent_ReturnsTrue()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Ticket subject",
            t => t.Assign(agent.Id, TicketPriority.High));

        Assert.True(await CreateRepository().DoesAgentOwnTicket(ticket.Id, agent.Id));
    }

    [Fact]
    public async Task DoesAgentOwnTicket_DifferentAgent_ReturnsFalse()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        ApplicationUser otherAgent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Ticket subject",
            t => t.Assign(agent.Id, TicketPriority.High));

        Assert.False(await CreateRepository().DoesAgentOwnTicket(ticket.Id, otherAgent.Id));
        Assert.False(await CreateRepository().DoesAgentOwnTicket(Guid.NewGuid().ToString(), agent.Id));
    }

    [Fact]
    public async Task DoesCustomerOwnTicket_Owner_ReturnsTrue()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Ticket subject");

        Assert.True(await CreateRepository().DoesCustomerOwnTicket(ticket.Id, owner.Id));
    }

    [Fact]
    public async Task DoesCustomerOwnTicket_DifferentCustomer_ReturnsFalse()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        ApplicationUser otherCustomer = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Ticket subject");

        Assert.False(await CreateRepository().DoesCustomerOwnTicket(ticket.Id, otherCustomer.Id));
        Assert.False(await CreateRepository().DoesCustomerOwnTicket(Guid.NewGuid().ToString(), owner.Id));
    }

    [Fact]
    public async Task GetAllForCustomerAsync_ReturnsOnlyTicketsOwnedByCustomer()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        ApplicationUser otherOwner = await AddUserAsync("owner");

        Ticket ownTicket = await AddTicketAsync(category, owner, "Owned ticket");
        await AddTicketAsync(category, otherOwner, "Other customer ticket");

        IEnumerable<TicketSummaryForCustomerDto> result =
            await CreateRepository().GetAllForCustomerAsync(owner.Id, CreateListingQuery());

        TicketSummaryForCustomerDto summary = Assert.Single(result);
        Assert.Equal(ownTicket.Subject, summary.Subject);
        Assert.Equal(TicketStatus.Open, summary.Status);
        Assert.Equal(category.Name, summary.CategoryName);
        Assert.Equal(ownTicket.CreatedAt, summary.CreatedAt);
        Assert.Equal(ownTicket.UpdatedAt, summary.UpdatedAt);
    }

    [Fact]
    public async Task GetAllForCustomerAsync_NoTickets_ReturnsEmptyCollection()
    {
        ApplicationUser customer = await AddUserAsync("owner");

        Assert.Empty(await CreateRepository().GetAllForCustomerAsync(customer.Id, CreateListingQuery()));
    }

    [Fact]
    public async Task GetAllForAgentAsync_ReturnsOnlyTicketsAssignedToAgent()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner");
        ApplicationUser agent = await AddUserAsync("agent"), otherAgent = await AddUserAsync("agent");

        Ticket agentTicket = await AddTicketAsync(
            category,
            owner,
            "Agent ticket",
            t => t.Assign(agent.Id, TicketPriority.High));
        await AddTicketAsync(
            category,
            owner,
            "Other agent ticket",
            t => t.Assign(otherAgent.Id, TicketPriority.Low));
        await AddTicketAsync(category, owner, "Unassigned ticket");

        IEnumerable<TicketSummaryForAgentDto> result =
            await CreateRepository().GetAllForAgentAsync(agent.Id, CreateListingQuery());

        TicketSummaryForAgentDto summary = Assert.Single(result);
        Assert.Equal(agentTicket.Subject, summary.Subject);
        Assert.Equal(TicketStatus.Assigned, summary.Status);
        Assert.Equal(TicketPriority.High, summary.Priority);
        Assert.Equal(category.Name, summary.CategoryName);
        Assert.Equal(owner.UserName, summary.OwnerUsername);
    }

    [Fact]
    public async Task GetAllForAgentAsync_NoAssignedTickets_ReturnsEmptyCollection()
    {
        ApplicationUser agent = await AddUserAsync("agent");

        Assert.Empty(await CreateRepository().GetAllForAgentAsync(agent.Id, CreateListingQuery()));
    }

    [Fact]
    public async Task GetAllForAdminAsync_ReturnsTicketsWithJoinedUsersAndCategory()
    {
        Category category = await AddCategoryAsync("Admin category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Admin ticket",
            t => t.Assign(agent.Id, TicketPriority.Critical));

        IEnumerable<TicketSummaryForAdminDto> result =
            await CreateRepository().GetAllForAdminAsync(CreateListingQuery());

        TicketSummaryForAdminDto summary = Assert.Single(result);
        Assert.Equal(ticket.Subject, summary.Subject);
        Assert.Equal(TicketStatus.Assigned, summary.Status);
        Assert.Equal(TicketPriority.Critical, summary.Priority);
        Assert.Equal(category.Name, summary.CategoryName);
        Assert.Equal(owner.UserName, summary.OwnerUsername);
        Assert.Equal(agent.UserName, summary.AgentUsername);
        Assert.Equal(ticket.CreatedAt, summary.CreatedAt);
        Assert.Equal(ticket.UpdatedAt, summary.UpdatedAt);
    }

    [Fact]
    public async Task GetAllForAdminAsync_NoTickets_ReturnsEmptyCollection()
    {
        Assert.Empty(await CreateRepository().GetAllForAdminAsync(CreateListingQuery()));
    }

    [Fact]
    public async Task GetAllForAdminAsync_StatusFilter_ReturnsMatchingTickets()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(filters: new TicketFilters(
                TicketStatus.Assigned, null, null, null, null, null, null)));

        Assert.Equal([data.Ticket1.Subject], result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_PriorityFilter_ReturnsMatchingTickets()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(filters: new TicketFilters(
                null, TicketPriority.Low, null, null, null, null, null)));

        Assert.Equal([data.Ticket2.Subject], result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_CategoryFilter_ReturnsMatchingTickets()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(filters: new TicketFilters(
                null, null, data.CategoryB.Id, null, null, null, null)));

        Assert.Equal(
            [data.Ticket3.Subject, data.Ticket4.Subject],
            result.Select(t => t.Subject).Order());
    }

    [Fact]
    public async Task GetAllForAdminAsync_AgentFilter_ReturnsMatchingTickets()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(filters: new TicketFilters(
                null, null, null, data.Agent1.Id, null, null, null)));

        Assert.Equal(
            [data.Ticket1.Subject, data.Ticket4.Subject],
            result.Select(t => t.Subject).Order());
    }

    [Fact]
    public async Task GetAllForAdminAsync_CustomerFilter_ReturnsMatchingTickets()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(filters: new TicketFilters(
                null, null, null, null, data.Owner1.Id, null, null)));

        Assert.Equal(
            [data.Ticket1.Subject, data.Ticket3.Subject],
            result.Select(t => t.Subject).Order());
    }

    [Fact]
    public async Task GetAllForAdminAsync_CreationDateFilter_ReturnsTicketsCreatedOnDate()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(filters: new TicketFilters(
                null, null, null, null, null, DateOnly.FromDateTime(DateTime.Now), null)));

        Assert.Equal(
            [data.Ticket1.Subject, data.Ticket2.Subject],
            result.Select(t => t.Subject).Order());
    }

    [Fact]
    public async Task GetAllForAdminAsync_LastUpdatingDateFilter_ReturnsTicketsUpdatedOnDate()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(filters: new TicketFilters(
                null, null, null, null, null, null, DateOnly.FromDateTime(DateTime.Now.AddDays(-1)))));

        Assert.Equal(
            [data.Ticket3.Subject, data.Ticket4.Subject],
            result.Select(t => t.Subject).Order());
    }

    [Fact]
    public async Task GetAllForAdminAsync_NoFilters_ReturnsAllTickets()
    {
        TicketDataset data = await CreateFilterDatasetAsync();

        IEnumerable<TicketSummaryForAdminDto> result =
            await CreateRepository().GetAllForAdminAsync(CreateListingQuery());

        Assert.Equal(
            [data.Ticket1.Subject, data.Ticket2.Subject, data.Ticket3.Subject, data.Ticket4.Subject],
            result.Select(t => t.Subject).Order());
    }

    [Fact]
    public async Task GetAllForAdminAsync_SortsByCreatedAtAscending()
    {
        (Ticket first, Ticket second, Ticket third) = await CreateThreeTicketsAsync();
        await SetTimestampsAsync(first, new(2024, 1, 2), new(2024, 1, 2));
        await SetTimestampsAsync(second, new(2024, 1, 1), new(2024, 1, 1));
        await SetTimestampsAsync(third, new(2024, 1, 3), new(2024, 1, 3));

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(orderBy: OrderByType.CreatedAt, ascending: true));

        Assert.Equal([second.Subject, first.Subject, third.Subject], result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_SortsByCreatedAtDescending()
    {
        (Ticket first, Ticket second, Ticket third) = await CreateThreeTicketsAsync();
        await SetTimestampsAsync(first, new(2024, 1, 2), new(2024, 1, 2));
        await SetTimestampsAsync(second, new(2024, 1, 1), new(2024, 1, 1));
        await SetTimestampsAsync(third, new(2024, 1, 3), new(2024, 1, 3));

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(orderBy: OrderByType.CreatedAt, ascending: false));

        Assert.Equal([third.Subject, first.Subject, second.Subject], result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_SortsByUpdatedAtAscending()
    {
        (Ticket first, Ticket second, Ticket third) = await CreateThreeTicketsAsync();
        await SetTimestampsAsync(first, new(2024, 1, 1), new(2024, 1, 2));
        await SetTimestampsAsync(second, new(2024, 1, 1), new(2024, 1, 1));
        await SetTimestampsAsync(third, new(2024, 1, 1), new(2024, 1, 3));

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(orderBy: OrderByType.UpdatedAt, ascending: true));

        Assert.Equal([second.Subject, first.Subject, third.Subject], result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_SortsByUpdatedAtDescending()
    {
        (Ticket first, Ticket second, Ticket third) = await CreateThreeTicketsAsync();
        await SetTimestampsAsync(first, new(2024, 1, 1), new(2024, 1, 2));
        await SetTimestampsAsync(second, new(2024, 1, 1), new(2024, 1, 1));
        await SetTimestampsAsync(third, new(2024, 1, 1), new(2024, 1, 3));

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(orderBy: OrderByType.UpdatedAt, ascending: false));

        Assert.Equal([third.Subject, first.Subject, second.Subject], result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_SortsByPriorityAscending()
    {
        (Ticket first, Ticket second, Ticket third) = await CreateThreeTicketsAsync(
            priorities: [TicketPriority.Medium, TicketPriority.Critical, TicketPriority.Low]);

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(orderBy: OrderByType.Priority, ascending: true));

        Assert.Equal(
            [second.Subject, third.Subject, first.Subject],
            result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_SortsByPriorityDescending()
    {
        (Ticket first, Ticket second, Ticket third) = await CreateThreeTicketsAsync(
            priorities: [TicketPriority.Medium, TicketPriority.Critical, TicketPriority.Low]);

        IEnumerable<TicketSummaryForAdminDto> result = await CreateRepository().GetAllForAdminAsync(
            CreateListingQuery(orderBy: OrderByType.Priority, ascending: false));

        Assert.Equal(
            [first.Subject, third.Subject, second.Subject],
            result.Select(t => t.Subject));
    }

    [Fact]
    public async Task GetAllForAdminAsync_Pagination_ReturnsCorrectPages()
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");

        for (int i = 1; i <= 12; i++)
        {
            await AddTicketAsync(
                category,
                owner,
                $"Paged ticket {i:D2}",
                t => t.Assign(agent.Id, TicketPriority.Medium));
        }

        TicketRepository repository = CreateRepository();
        List<TicketSummaryForAdminDto> firstPage = [.. await repository.GetAllForAdminAsync(CreateListingQuery(1))];
        List<TicketSummaryForAdminDto> secondPage = [.. await repository.GetAllForAdminAsync(CreateListingQuery(2))];
        List<TicketSummaryForAdminDto> thirdPage = [.. await repository.GetAllForAdminAsync(CreateListingQuery(3))];

        Assert.Equal(PageSize, firstPage.Count);
        Assert.Equal(2, secondPage.Count);
        Assert.Empty(thirdPage);
        Assert.Empty(firstPage.Select(t => t.Subject).Intersect(secondPage.Select(t => t.Subject)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetAllForAdminAsync_NonPositivePageNumber_ReturnsFirstPage(int pageNumber)
    {
        Category category = await AddCategoryAsync("Category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");

        for (int i = 1; i <= 12; i++)
        {
            await AddTicketAsync(
                category,
                owner,
                $"Paged ticket {i:D2}",
                t => t.Assign(agent.Id, TicketPriority.Medium));
        }

        List<TicketSummaryForAdminDto> result =
            [.. await CreateRepository().GetAllForAdminAsync(CreateListingQuery(pageNumber))];

        Assert.Equal(PageSize, result.Count);
    }

    [Fact]
    public async Task GetDetailsForAdminAsync_ByTicketId_ReturnsTicketDetailsAndMessages()
    {
        Category category = await AddCategoryAsync("Admin details");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Admin details subject",
            t => t.Assign(agent.Id, TicketPriority.High));
        await AddMessageAsync(ticket, owner, "Customer message");
        await AddMessageAsync(ticket, agent, "Agent message");

        DetailedTicketForAdminDto? result = await CreateRepository().GetDetailsForAdminAsync(
            new(ticket.Id, SearchForTicketByType.TicketId, TicketId: ticket.Id));

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
        Assert.Equal(ticket.Description, result.Description);
        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.Equal(TicketPriority.High, result.Priority);
        Assert.Equal(category.Name, result.CategoryName);
        Assert.Equal(owner.UserName, result.CustomerUsername);
        Assert.Equal(agent.UserName, result.AgentUserName);
        Assert.Contains(result.Messages, m =>
            m.Text == "Customer message" && m.SenderUsername == owner.UserName && m.MessageType == MessageType.Comment);
        Assert.Contains(result.Messages, m =>
            m.Text == "Agent message" && m.SenderUsername == agent.UserName && m.MessageType == MessageType.Comment);
    }

    [Fact]
    public async Task GetDetailsForAdminAsync_BySubject_ReturnsTicketDetails()
    {
        Category category = await AddCategoryAsync("Admin details");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Unique admin subject",
            t => t.Assign(agent.Id, TicketPriority.Low));

        DetailedTicketForAdminDto? result = await CreateRepository().GetDetailsForAdminAsync(
            new(ticket.Subject, SearchForTicketByType.Subject, Subject: ticket.Subject));

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
    }

    [Fact]
    public async Task GetDetailsForAdminAsync_UnassignedTicket_ReturnsNullAgentNameAndPriority()
    {
        Category category = await AddCategoryAsync("Admin details");
        ApplicationUser owner = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Unassigned admin subject");

        DetailedTicketForAdminDto? result = await CreateRepository().GetDetailsForAdminAsync(
            new(ticket.Id, SearchForTicketByType.TicketId, TicketId: ticket.Id));

        Assert.NotNull(result);
        Assert.Null(result.AgentUserName);
        Assert.Null(result.Priority);
        Assert.Empty(result.Messages);
    }

    [Fact]
    public async Task GetDetailsForAdminAsync_MissingTicket_ReturnsNull()
    {
        Assert.Null(await CreateRepository().GetDetailsForAdminAsync(
            new(Guid.NewGuid().ToString(), SearchForTicketByType.TicketId, TicketId: Guid.NewGuid().ToString())));
    }

    [Fact]
    public async Task GetDetailsForAgentAsync_ByTicketId_ReturnsTicketDetailsAndMessages()
    {
        Category category = await AddCategoryAsync("Agent details");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Agent details subject",
            t =>
            {
                t.Assign(agent.Id, TicketPriority.Critical);
                t.WorkOn();
            });
        await AddMessageAsync(ticket, owner, "Customer message");
        await AddMessageAsync(ticket, agent, "Agent message");

        DetailedTicketForAgentDto? result = await CreateRepository().GetDetailsForAgentAsync(
            new(ticket.Id, SearchForTicketByType.TicketId, TicketId: ticket.Id),
            agent.Id);

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
        Assert.Equal(TicketStatus.InProgress, result.Status);
        Assert.Equal(TicketPriority.Critical, result.Priority);
        Assert.Equal(category.Name, result.CategoryName);
        Assert.Equal(owner.UserName, result.CustomerUsername);
        Assert.Equal(2, result.Messages.Count());
        Assert.Contains(result.Messages, m => m.Text == "Customer message" && m.SenderUsername == owner.UserName);
        Assert.Contains(result.Messages, m => m.Text == "Agent message" && m.SenderUsername == agent.UserName);
    }

    [Fact]
    public async Task GetDetailsForAgentAsync_BySubject_ReturnsTicketDetails()
    {
        Category category = await AddCategoryAsync("Agent details");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Unique agent subject",
            t => t.Assign(agent.Id, TicketPriority.Medium));

        DetailedTicketForAgentDto? result = await CreateRepository().GetDetailsForAgentAsync(
            new(ticket.Subject, SearchForTicketByType.Subject, Subject: ticket.Subject),
            agent.Id);

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
    }

    [Fact]
    public async Task GetDetailsForAgentAsync_TicketAssignedToAnotherAgent_ReturnsNull()
    {
        Category category = await AddCategoryAsync("Agent details");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        ApplicationUser otherAgent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Other agent subject",
            t => t.Assign(agent.Id, TicketPriority.Medium));

        Assert.Null(await CreateRepository().GetDetailsForAgentAsync(
            new(ticket.Id, SearchForTicketByType.TicketId, TicketId: ticket.Id),
            otherAgent.Id));
    }

    [Fact]
    public async Task GetDetailsForAgentAsync_MissingTicket_ReturnsNull()
    {
        ApplicationUser agent = await AddUserAsync("agent");

        Assert.Null(await CreateRepository().GetDetailsForAgentAsync(
            new(Guid.NewGuid().ToString(), SearchForTicketByType.TicketId, TicketId: Guid.NewGuid().ToString()),
            agent.Id));
    }

    [Fact]
    public async Task GetDetailsForCustomerAsync_ByTicketId_ReturnsTicketDetailsAndMessages()
    {
        Category category = await AddCategoryAsync("Customer details");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        Ticket ticket = await AddTicketAsync(
            category,
            owner,
            "Customer details subject",
            t => t.Assign(agent.Id, TicketPriority.Medium));
        await AddMessageAsync(ticket, owner, "Customer message");
        await AddMessageAsync(ticket, agent, "Agent message");

        DetailedTicketForCustomerDto? result = await CreateRepository().GetDetailsForCustomerAsync(
            new(ticket.Id, SearchForTicketByType.TicketId, TicketId: ticket.Id),
            owner.Id);

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
        Assert.Equal(ticket.Description, result.Description);
        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.Equal(category.Name, result.CategoryName);
        Assert.Equal(agent.UserName, result.AgentUsername);
        Assert.Equal(2, result.Comments.Count());
        Assert.Contains(result.Comments, m => m.Text == "Customer message");
        Assert.Contains(result.Comments, m => m.Text == "Agent message");
    }

    [Fact]
    public async Task GetDetailsForCustomerAsync_BySubject_ReturnsTicketDetails()
    {
        Category category = await AddCategoryAsync("Customer details");
        ApplicationUser owner = await AddUserAsync("owner");
        Ticket ticket = await AddTicketAsync(category, owner, "Unique customer subject");

        DetailedTicketForCustomerDto? result = await CreateRepository().GetDetailsForCustomerAsync(
            new(ticket.Subject, SearchForTicketByType.Subject, Subject: ticket.Subject),
            owner.Id);

        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
        Assert.Null(result.AgentUsername);
    }

    [Fact]
    public async Task GetDetailsForCustomerAsync_MissingTicket_ReturnsNull()
    {
        ApplicationUser customer = await AddUserAsync("owner");

        Assert.Null(await CreateRepository().GetDetailsForCustomerAsync(
            new(Guid.NewGuid().ToString(), SearchForTicketByType.TicketId, TicketId: Guid.NewGuid().ToString()),
            customer.Id));
    }

    private async Task<TicketDataset> CreateFilterDatasetAsync()
    {
        Category categoryA = await AddCategoryAsync("Filters A");
        Category categoryB = await AddCategoryAsync("Filters B");
        ApplicationUser owner1 = await AddUserAsync("owner");
        ApplicationUser owner2 = await AddUserAsync("owner");
        ApplicationUser agent1 = await AddUserAsync("agent");
        ApplicationUser agent2 = await AddUserAsync("agent");

        Ticket ticket1 = await AddTicketAsync(
            categoryA,
            owner1,
            "Filter ticket 1",
            t => t.Assign(agent1.Id, TicketPriority.High));
        Ticket ticket2 = await AddTicketAsync(
            categoryA,
            owner2,
            "Filter ticket 2",
            t => t.Take(agent2.Id, TicketPriority.Low));
        Ticket ticket3 = await AddTicketAsync(
            categoryB,
            owner1,
            "Filter ticket 3",
            t =>
            {
                t.Assign(agent2.Id, TicketPriority.Critical);
                t.WorkOn();
            });
        Ticket ticket4 = await AddTicketAsync(
            categoryB,
            owner2,
            "Filter ticket 4",
            t =>
            {
                t.Assign(agent1.Id, TicketPriority.Medium);
                t.WorkOn();
                t.Resolve("Resolved");
            });

        DateTime today = DateTime.Now;
        DateTime yesterday = today.AddDays(-1);
        await SetTimestampsAsync(ticket1, today.Date.AddHours(9), today.Date.AddHours(10));
        await SetTimestampsAsync(ticket2, today.Date.AddHours(11), today.Date.AddHours(12));
        await SetTimestampsAsync(ticket3, yesterday.Date.AddHours(9), yesterday.Date.AddHours(10));
        await SetTimestampsAsync(ticket4, yesterday.Date.AddHours(11), yesterday.Date.AddHours(12));

        return new(categoryA, categoryB, owner1, owner2, agent1, agent2, ticket1, ticket2, ticket3, ticket4);
    }

    private async Task<(Ticket First, Ticket Second, Ticket Third)> CreateThreeTicketsAsync(
        TicketPriority[]? priorities = null)
    {
        Category category = await AddCategoryAsync("Sorting category");
        ApplicationUser owner = await AddUserAsync("owner"), agent = await AddUserAsync("agent");
        TicketPriority[] values = priorities ?? [TicketPriority.Medium, TicketPriority.High, TicketPriority.Low];

        Ticket first = await AddTicketAsync(
            category,
            owner,
            "Sorting ticket 1",
            t => t.Assign(agent.Id, values[0]));
        Ticket second = await AddTicketAsync(
            category,
            owner,
            "Sorting ticket 2",
            t => t.Assign(agent.Id, values[1]));
        Ticket third = await AddTicketAsync(
            category,
            owner,
            "Sorting ticket 3",
            t => t.Assign(agent.Id, values[2]));

        return (first, second, third);
    }

    private sealed record TicketDataset(
        Category CategoryA,
        Category CategoryB,
        ApplicationUser Owner1,
        ApplicationUser Owner2,
        ApplicationUser Agent1,
        ApplicationUser Agent2,
        Ticket Ticket1,
        Ticket Ticket2,
        Ticket Ticket3,
        Ticket Ticket4);
}
