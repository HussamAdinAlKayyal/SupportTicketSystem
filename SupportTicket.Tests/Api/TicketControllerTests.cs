using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using SupportTicket.Api.Extensions;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Mappers;
using SupportTicket.Domain.Entities;
using SupportTicket.Domain.Enums;
using SupportTicket.Infrastructure.Persistence;
using SupportTicket.Infrastructure.Persistence.Identity;
using System.Net;
using System.Net.Http.Json;

namespace SupportTicket.Tests.Api;

public class TicketControllerTests(SupportTicketWebApplicationFactory factory) : IClassFixture<SupportTicketWebApplicationFactory>
{
    private readonly SupportTicketWebApplicationFactory factory = factory;

    private readonly HttpClient client = factory.CreateClient();

    private const string baseAddress = "/api/ticket";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_ValidRequest_ShouldCreateAndReturnCreated()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        ApplicationUser user = CreateUser();
        await context.Users.AddAsync(user, CancellationToken);

        Category category = CreateCategory();
        await context.Categories.AddAsync(category, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        DateTime from = DateTime.Now;
        CreateTicketRequest request = new("s", "d", category.Id);
        AddAuthorizationHeader(user.Id, Roles.Customer);
        HttpResponseMessage result = await client.PostAsJsonAsync(baseAddress, request, CancellationToken);
        DateTime to = DateTime.Now;

        Ticket? ticket = await context.Tickets.FirstOrDefaultAsync(x => x.Subject == request.Subject, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        Assert.NotNull(ticket);
        Assert.Equal(request.Description, ticket.Description);
        Assert.Equal(request.CategoryId, ticket.CategoryId);
        Assert.Equal(user.Id, ticket.OwnerId);
        Assert.Null(ticket.Priority);
        Assert.Null(ticket.AgentId);
        Assert.Empty(ticket.Messages);
        Assert.InRange(ticket.CreatedAt, from, to);
        Assert.InRange(ticket.UpdatedAt, from, to);
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_ShouldUpdateAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Category c1 = CreateCategory(), c2 = CreateCategory();
        await context.Categories.AddRangeAsync([c1, c2], CancellationToken);

        ApplicationUser user = CreateUser();
        await context.Users.AddAsync(user, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        Ticket? ticket = CreateTicket(c1.Id, user.Id);
        EntityEntry<Ticket> entry = await context.Tickets.AddAsync(ticket, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);
        entry.State = EntityState.Detached;

        DateTime from = DateTime.Now;
        UpdateTicketRequest request = new("s2", "d2", c2.Id);
        AddAuthorizationHeader(user.Id, Roles.Customer);
        HttpResponseMessage result = await client.PutAsJsonAsync($"{baseAddress}/{ticket.Id}", request, CancellationToken);
        DateTime to = DateTime.Now;

        ticket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);

        Assert.NotNull(ticket);
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        Assert.Equal(request.Subject, ticket.Subject);
        Assert.Equal(request.Description, ticket.Description);
        Assert.Equal(request.CategoryId, ticket.CategoryId);
        Assert.Equal(user.Id, ticket.OwnerId);
        Assert.Null(ticket.Priority);
        Assert.Null(ticket.AgentId);
        Assert.Empty(ticket.Messages);
        Assert.InRange(ticket.UpdatedAt, from, to);
    }

    [Theory]
    [InlineData(TicketPriority.Low)]
    [InlineData(TicketPriority.Medium)]
    [InlineData(TicketPriority.High)]
    [InlineData(TicketPriority.Critical)]
    public async Task AssignAsync_ValidRequest_ShouldBeAssignedWithAnyPriorityAndReturnNoContent(TicketPriority priority)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        ApplicationUser agent = CreateUser(), owner = CreateUser();
        await context.Users.AddRangeAsync([agent, owner], CancellationToken);

        Category category = CreateCategory();
        await context.Categories.AddAsync(category, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        Ticket? ticket = CreateTicket(category.Id, owner.Id);
        EntityEntry<Ticket> entry = await context.Tickets.AddAsync(ticket, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);
        entry.State = EntityState.Detached;

        DateTime from = DateTime.Now;
        AssignTicketRequest request = new(priority);
        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        HttpResponseMessage result = await client.PutAsJsonAsync($"{baseAddress}/{ticket.Id}/assignment", request, CancellationToken);
        ticket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);
        DateTime to = DateTime.Now;

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        Assert.NotNull(ticket);
        Assert.Equal(agent.Id, ticket.AgentId);
        Assert.Equal(category.Id, ticket.CategoryId);
        Assert.Equal(TicketStatus.Assigned, ticket.Status);
        Assert.Equal(owner.Id, ticket.OwnerId);
        Assert.Equal(priority, ticket.Priority);
        Assert.InRange(ticket.UpdatedAt, from, to);
    }

    [Theory]
    [InlineData(TicketPriority.Low)]
    [InlineData(TicketPriority.Medium)]
    [InlineData(TicketPriority.High)]
    [InlineData(TicketPriority.Critical)]
    public async Task TakeAsync_ValidRequest_ShouldBeTakenWithAnyPriorityAndReturnNoContent(TicketPriority priority)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        ApplicationUser agent = CreateUser(), owner = CreateUser();
        await context.Users.AddRangeAsync([agent, owner], CancellationToken);

        Category category = CreateCategory();
        await context.Categories.AddAsync(category, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        Ticket? ticket = CreateTicket(category.Id, owner.Id);
        EntityEntry<Ticket> entry = await context.Tickets.AddAsync(ticket, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);
        entry.State = EntityState.Detached;

        DateTime from = DateTime.Now;
        TakeTicketRequest request = new(priority);
        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        HttpResponseMessage result = await client.PutAsJsonAsync($"{baseAddress}/{ticket.Id}/taking", request, CancellationToken);
        ticket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);
        DateTime to = DateTime.Now;

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        Assert.NotNull(ticket);
        Assert.Equal(agent.Id, ticket.AgentId);
        Assert.Equal(category.Id, ticket.CategoryId);
        Assert.Equal(TicketStatus.Taken, ticket.Status);
        Assert.Equal(owner.Id, ticket.OwnerId);
        Assert.Equal(priority, ticket.Priority);
        Assert.InRange(ticket.UpdatedAt, from, to);
    }

    [Fact]
    public async Task ChangePriorityByAdminAsync_ValidRequest_ShouldChangePriorityAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Category category = CreateCategory();
        await context.Categories.AddAsync(category, CancellationToken);

        ApplicationUser admin = CreateUser(), owner = CreateUser(), agent = CreateUser();
        await context.Users.AddRangeAsync([admin, owner, agent], CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        Ticket? ticket = CreateTicket(category.Id, owner.Id);
        EntityEntry<Ticket> entry = await context.Tickets.AddAsync(ticket, CancellationToken);
        ticket.Assign(agent.Id, TicketPriority.Medium);
        await context.SaveChangesAsync(CancellationToken);
        entry.State = EntityState.Detached;

        DateTime from = DateTime.Now;
        ChangePriorityRequest request = new(TicketPriority.Low);
        AddAuthorizationHeader(admin.Id, Roles.Adminstrator);
        HttpResponseMessage result = await client.PutAsJsonAsync($"{baseAddress}/admin/{ticket.Id}/priority", request, CancellationToken);
        ticket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);
        DateTime to = DateTime.Now;

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        Assert.NotNull(ticket);
        Assert.Equal(owner.Id, ticket.OwnerId);
        Assert.Equal(agent.Id, ticket.AgentId);
        Assert.Equal(request.Priority, ticket.Priority);
        Assert.InRange(ticket.UpdatedAt, from, to);
    }

    [Fact]
    public async Task ChangePriorityByAgentAsync_ValidRequest_ShouldChangePriorityAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Category category = CreateCategory();
        await context.Categories.AddAsync(category, CancellationToken);

        ApplicationUser owner = CreateUser(), agent = CreateUser();
        await context.Users.AddRangeAsync([owner, agent], CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        Ticket? ticket = CreateTicket(category.Id, owner.Id);
        ticket.Assign(agent.Id, TicketPriority.Medium);
        EntityEntry<Ticket> entry = await context.Tickets.AddAsync(ticket, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);
        entry.State = EntityState.Detached;

        DateTime from = DateTime.Now;
        ChangePriorityRequest request = new(TicketPriority.Low);
        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        HttpResponseMessage result = await client.PutAsJsonAsync($"{baseAddress}/agent/{ticket.Id}/priority", request, CancellationToken);
        ticket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);
        DateTime to = DateTime.Now;

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        Assert.NotNull(ticket);
        Assert.Equal(owner.Id, ticket.OwnerId);
        Assert.Equal(agent.Id, ticket.AgentId);
        Assert.Equal(request.Priority, ticket.Priority);
        Assert.InRange(ticket.UpdatedAt, from, to);
    }

    [Fact]
    public async Task GetAllForAdminAsync_ValidRequest_ShouldReturnAllTicketsFromDifferentUsers()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        List<Category> categories = [];
        for (int i = 0; i < 3; i++)
        {
            categories.Add(CreateCategory());
        }
        await context.Categories.AddRangeAsync(categories, CancellationToken);

        ApplicationUser owner1 = CreateUser(), owner2 = CreateUser(), owner3 = CreateUser(), agent = CreateUser(), admin = CreateUser();
        ApplicationUser[] users = [owner1, owner2, owner3, agent, admin];
        await context.Users.AddRangeAsync(users, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        List<Ticket> tickets = [];
        for (int i = 0; i < 100; i++)
        {
            Ticket ticket;
            int value = Random.Shared.Next(3);
            string ownerId;

            if (value == 0)
                ownerId = owner1.Id;
            else if (value == 1)
                ownerId = owner2.Id;
            else
                ownerId = owner3.Id;

            value = Random.Shared.Next(3);
            int categoryId;
            
            if (value == 0)
                categoryId = categories[0].Id;
            else if (value == 1)
                categoryId = categories[1].Id;
            else
                categoryId = categories[2].Id;

            ticket = CreateTicket(categoryId, ownerId);

            TicketPriority priority = (TicketPriority)Random.Shared.Next(4);
            if (Random.Shared.Next(2) == 1)
            {
                TicketStatus status = (TicketStatus)Random.Shared.Next(7);
                switch (status)
                {
                    case TicketStatus.Assigned:
                        ticket.Assign(agent.Id, priority);
                        break;
                    case TicketStatus.Taken:
                        ticket.Take(agent.Id, priority);
                        break;
                    case TicketStatus.InProgress:
                        ticket.Assign(agent.Id, priority);
                        ticket.WorkOn();
                        break;
                    case TicketStatus.WaitingForCustomer:
                        ticket.Assign(agent.Id, priority);
                        ticket.WorkOn();
                        ticket.AddCommentFromSupportAgent("hi");
                        break;
                    case TicketStatus.Resolved:
                        ticket.Assign(agent.Id, priority);
                        ticket.WorkOn();
                        ticket.Resolve("done");
                        break;
                    case TicketStatus.Closed:
                        ticket.Assign(agent.Id, priority);
                        ticket.WorkOn();
                        ticket.Resolve("done");
                        ticket.Close();
                        break;
                }
            }

            tickets.Add(ticket);
        }

        await context.Tickets.AddRangeAsync(tickets, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        TicketListingRequest request = new(
            Status: TicketStatus.Assigned,
            Priority: TicketPriority.Medium,
            CustomerId: owner1.Id,
            AgentId: agent.Id,
            CategoryId: categories[0].Id);
        AddAuthorizationHeader(admin.Id, Roles.Adminstrator);

        string url = $"/api/ticket/admin?Status={request.Status}&Priority={request.Priority}&CustomerId={request.CustomerId}&AgentId={request.AgentId}&CategoryId={request.CategoryId}";
        HttpResponseMessage response = await client.GetAsync(url, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        IEnumerable<TicketSummaryForAdminResponse>? result =
            await response.Content.ReadFromJsonAsync<IEnumerable<TicketSummaryForAdminResponse>>(CancellationToken);
        Assert.NotNull(result);
        IEnumerable<TicketSummaryForAdminResponse> ticketTests = 
            tickets
            .Join(categories, t => t.CategoryId, c => c.Id, (t, c) => new
            {
                Ticket = t,
                CategoryName = c.Name,
                CategoryId = c.Id,
            })
            .Join(users, t => t.Ticket.OwnerId, u => u.Id, (t, u) => new
            {
                t.Ticket,
                t.CategoryId,
                t.CategoryName,
                OwnerId = u.Id,
                OwnerUsername = u.UserName
            })
            .Join(users, t => t.Ticket.AgentId, u => u.Id, (t, u) => new
            {
                t.Ticket,
                t.CategoryId,
                t.CategoryName,
                t.OwnerId,
                t.OwnerUsername,
                AgentUsername = u.UserName,
            })
            .Where(t =>
                t.Ticket.Status == request.Status &&
                t.Ticket.Priority == request.Priority &&
                t.OwnerId == request.CustomerId &&
                t.CategoryId == request.CategoryId)
            .Select(t => t.Ticket.ToTicketSummaryForAdminDto(t.CategoryName, t.OwnerUsername!, t.AgentUsername!))
            .Select(t => t.ToResponse())
            .OrderBy(r => r.CreatedAt)
            .Take(10);

        Assert.NotNull(result);
        Assert.Equal(result, ticketTests);
    }

    [Fact]
    public async Task GetDetailsForAdminAsync_ValidRequest_ShouldReturnTicketDetails()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, owner, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(CreateUser().Id, Roles.Adminstrator);
        HttpResponseMessage response = await client.GetAsync(
            $"{baseAddress}/admin/details?Subject={ticket.Subject}",
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        TicketDetailsForAdminResponse? result =
            await response.Content.ReadFromJsonAsync<TicketDetailsForAdminResponse>(CancellationToken);
        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.Equal(TicketPriority.Medium, result.Priority);
        Assert.Equal(owner.UserName, result.CustomerUsername);
        Assert.Equal(agent.UserName, result.AgentUserName);
    }

    [Fact]
    public async Task GetDetailsForAgentAsync_ValidRequest_ShouldReturnTicketDetails()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, owner, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        HttpResponseMessage response = await client.GetAsync(
            $"{baseAddress}/agent/details?TicketId={ticket.Id}",
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        TicketDetailsForAgentResponse? result =
            await response.Content.ReadFromJsonAsync<TicketDetailsForAgentResponse>(CancellationToken);
        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.Equal(TicketPriority.Medium, result.Priority);
        Assert.Equal(owner.UserName, result.CustomerUsername);
    }

    [Fact]
    public async Task GetDetailsForCustomerAsync_ValidRequest_ShouldReturnTicketDetails()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (category, owner, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(owner.Id, Roles.Customer);
        HttpResponseMessage response = await client.GetAsync(
            $"{baseAddress}/customer/details?Subject={ticket.Subject}",
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        TicketDetailsForCustomerResponse? result =
            await response.Content.ReadFromJsonAsync<TicketDetailsForCustomerResponse>(CancellationToken);
        Assert.NotNull(result);
        Assert.Equal(ticket.Id, result.TicketId);
        Assert.Equal(ticket.Subject, result.Subject);
        Assert.Equal(TicketStatus.Assigned, result.Status);
        Assert.Equal(category.Name, result.CategoryName);
        Assert.Equal(agent.UserName, result.AgentUsername);
        Assert.Empty(result.Comments);
    }

    [Fact]
    public async Task GetDetailsForAdminAsync_TicketDoesNotExist_ShouldReturnNotFound()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        ApplicationUser admin = CreateUser();
        await context.Users.AddAsync(admin, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        AddAuthorizationHeader(admin.Id, Roles.Adminstrator);
        HttpResponseMessage result = await client.GetAsync(
            $"{baseAddress}/admin/details?Subject=missing-ticket-{Guid.NewGuid()}",
            CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
    }

    [Fact]
    public async Task GetAllForAgentAsync_ValidRequest_ShouldReturnTicketsAssignedToAgent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, _, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        HttpResponseMessage response = await client.GetAsync($"{baseAddress}/agent", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        IEnumerable<TicketSummaryForAgentResponse>? result =
            await response.Content.ReadFromJsonAsync<IEnumerable<TicketSummaryForAgentResponse>>(CancellationToken);
        Assert.NotNull(result);
        TicketSummaryForAgentResponse summary = Assert.Single(result);
        Assert.Equal(ticket.Subject, summary.Subject);
        Assert.Equal(TicketStatus.Assigned, summary.Status);
        Assert.Equal(TicketPriority.Medium, summary.Priority);
    }

    [Fact]
    public async Task GetAllForCustomerAsync_ValidRequest_ShouldReturnTicketsOwnedByCustomer()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (category, owner, _, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(owner.Id, Roles.Customer);
        HttpResponseMessage response = await client.GetAsync($"{baseAddress}/customer", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        IEnumerable<TicketSummaryForCustomerResponse>? result =
            await response.Content.ReadFromJsonAsync<IEnumerable<TicketSummaryForCustomerResponse>>(CancellationToken);
        Assert.NotNull(result);
        TicketSummaryForCustomerResponse summary = Assert.Single(result);
        Assert.Equal(ticket.Subject, summary.Subject);
        Assert.Equal(TicketStatus.Assigned, summary.Status);
        Assert.Equal(category.Name, summary.CategoryName);
    }

    [Fact]
    public async Task UnassignAsync_ValidRequest_ShouldReopenTicketAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, owner, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(owner.Id, Roles.Customer);
        var result = await client.DeleteAsync(
            $"{baseAddress}/admin/{ticket.Id}/unassign",
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);

        Ticket? updatedTicket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);
        Assert.NotNull(updatedTicket);
        Assert.Equal(TicketStatus.Open, updatedTicket.Status);
        Assert.Null(updatedTicket.AgentId);
        Assert.Null(updatedTicket.Priority);
        Assert.Equal(owner.Id, updatedTicket.OwnerId);
        Assert.Equal(TicketStatus.Open, updatedTicket.Status);
    }

    [Fact]
    public async Task ResolveAsync_ValidRequest_ShouldResolveTicketAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, _, agent, ticket) = await CreateAssignedTicketAsync(context, inProgress: true);

        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        var result = await client.PostAsJsonAsync(
            $"{baseAddress}/agent/{ticket.Id}/resolve",
            new ResolveTicketRequest("Resolved"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);

        Ticket? updatedTicket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);
        Assert.NotNull(updatedTicket);
        Assert.Equal(TicketStatus.Resolved, updatedTicket.Status);
        Assert.NotNull(updatedTicket.ResolvedAt);

        context.Entry(updatedTicket).State = EntityState.Detached;
        Ticket persistedTicket = await context.Tickets
            .Include(x => x.Messages)
            .SingleAsync(x => x.Id == ticket.Id, CancellationToken);
        Assert.Contains(persistedTicket.Messages, message =>
            message.Text == "Resolved" &&
            message.Type == MessageType.ResolutionMessage &&
            message.UserId == agent.Id);
    }

    [Fact]
    public async Task ReopenAsync_ValidRequest_ShouldReopenTicketAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, owner, agent, ticket) = await CreateAssignedTicketAsync(context, inProgress: true);
        EntityEntry<Ticket> entry = context.Tickets.Entry(ticket);
        entry.State = EntityState.Unchanged;
        ticket.Resolve("Resolved");
        await context.SaveChangesAsync(CancellationToken);
        entry.State = EntityState.Detached;

        AddAuthorizationHeader(owner.Id, Roles.Customer);
        var result = await client.PostAsJsonAsync(
            $"{baseAddress}/customer/{ticket.Id}/reopen",
            new ReopenTicketRequest("More information is needed"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);

        Ticket? updatedTicket = await context.Tickets.FindAsync([ticket.Id], CancellationToken);
        Assert.NotNull(updatedTicket);
        Assert.Equal(TicketStatus.InProgress, updatedTicket.Status);
        Assert.Equal(agent.Id, updatedTicket.AgentId);

        context.Entry(updatedTicket).State = EntityState.Detached;
        Ticket persistedTicket = await context.Tickets
            .Include(x => x.Messages)
            .SingleAsync(x => x.Id == ticket.Id, CancellationToken);
        Assert.Contains(persistedTicket.Messages, message =>
            message.Text == "More information is needed" &&
            message.Type == MessageType.ReopenReason &&
            message.UserId == owner.Id);
    }

    [Fact]
    public async Task AddAgentCommentAsync_ValidRequest_ShouldSaveCommentAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, _, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        var result = await client.PostAsJsonAsync(
            $"{baseAddress}/agent/{ticket.Id}/comments",
            new AddCommentRequest("Agent comment"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);

        Ticket persistedTicket = await context.Tickets
            .Include(x => x.Messages)
            .SingleAsync(x => x.Id == ticket.Id, CancellationToken);
        Assert.Contains(persistedTicket.Messages, message =>
            message.Text == "Agent comment" &&
            message.Type == MessageType.Comment &&
            message.UserId == agent.Id);
    }

    [Fact]
    public async Task AddInternalNoteAsync_ValidRequest_ShouldSaveInternalNoteAndReturnNoContent()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, _, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        var result = await client.PostAsJsonAsync(
            $"{baseAddress}/{ticket.Id}/internal-notes",
            new AddCommentRequest("Internal note"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);

        Ticket persistedTicket = await context.Tickets
            .Include(x => x.Messages)
            .SingleAsync(x => x.Id == ticket.Id, CancellationToken);
        Assert.Contains(persistedTicket.Messages, message =>
            message.Text == "Internal note" &&
            message.Type == MessageType.InternalNote &&
            message.UserId == agent.Id);
    }

    [Fact]
    public async Task AddCustomerCommentAsync_CustomerRole_ShouldReturnForbidden()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, owner, _, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(owner.Id, Roles.Customer);
        var result = await client.PostAsJsonAsync(
            $"{baseAddress}/customer/{ticket.Id}/comments",
            new AddCommentRequest("Customer comment"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, result.StatusCode);
    }

    [Fact]
    public async Task AddAgentCommentAsync_EmptyText_ShouldReturnBadRequest()
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var (_, _, agent, ticket) = await CreateAssignedTicketAsync(context);

        AddAuthorizationHeader(agent.Id, Roles.SupportAgent);
        var result = await client.PostAsJsonAsync(
            $"{baseAddress}/agent/{ticket.Id}/comments",
            new AddCommentRequest(string.Empty),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
    }

    private static async Task<(Category Category, ApplicationUser Owner, ApplicationUser Agent, Ticket Ticket)>
        CreateAssignedTicketAsync(ApplicationDbContext context, bool inProgress = false)
    {
        Category category = CreateCategory();
        ApplicationUser owner = CreateUser(), agent = CreateUser();

        await context.Categories.AddAsync(category, CancellationToken);
        await context.Users.AddRangeAsync([owner, agent], CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        Ticket ticket = CreateTicket(category.Id, owner.Id);
        ticket.Assign(agent.Id, TicketPriority.Medium);
        if (inProgress)
        {
            ticket.WorkOn();
        }

        EntityEntry<Ticket> entry = await context.Tickets.AddAsync(ticket, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);
        entry.State = EntityState.Detached;

        return (category, owner, agent, ticket);
    }

    private static int categoryCounter = 1;

    private static int ticketCounter = 1;
    
    private static int userCounter = 1;

    private static Category CreateCategory()
    {
        return new($"n{categoryCounter++}", "d");
    }

    private static Ticket CreateTicket(int categoryId, string ownerId)
    {
        return new($"s{ticketCounter++}", "d", categoryId, ownerId);
    }

    private static ApplicationUser CreateUser()
    {
        return new("f", "l", $"u{userCounter++}", "e");
    }

    private void AddAuthorizationHeader(string userId, string role)
    {
        client.DefaultRequestHeaders.Authorization = new("test", $"{userId} {role}");
    }
}
