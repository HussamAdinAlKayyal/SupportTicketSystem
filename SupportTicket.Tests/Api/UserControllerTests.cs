using Microsoft.EntityFrameworkCore;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Dtos;
using SupportTicket.Infrastructure.Persistence.Identity;
using System.Net;
using System.Net.Http.Json;

namespace SupportTicket.Tests.Api;

public class UserControllerTests(SupportTicketWebApplicationFactory factory)
    : ControllerTestBase(factory, "api/user"), IClassFixture<SupportTicketWebApplicationFactory>
{
    [Fact]
    public async Task CreateAdminAsync_ValidRequest_ShouldCreateAdminAndReturnNoContent()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        string suffix = Guid.NewGuid().ToString("N");
        CreateUserRequest request = new(
            "New",
            "Admin",
            $"new_admin_{suffix}",
            $"new_admin_{suffix}@example.com",
            ValidPassword);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("add/admin"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        ApplicationUser? user = await FindUserByEmailAsync(request.Email);
        Assert.NotNull(user);
        Assert.Equal(request.FirstName, user.FirstName);
        Assert.Equal(request.LastName, user.LastName);
        Assert.Equal(request.Username, user.UserName);

        IList<string> roles = await GetRolesAsync(user);
        Assert.Contains(Roles.Adminstrator, roles);
    }

    [Fact]
    public async Task CreateAgentAsync_ValidRequest_ShouldCreateAgentAndReturnNoContent()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        string suffix = Guid.NewGuid().ToString("N");
        CreateUserRequest request = new(
            "New",
            "Agent",
            $"new_agent_{suffix}",
            $"new_agent_{suffix}@example.com",
            ValidPassword);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("add/agent"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        ApplicationUser? user = await FindUserByEmailAsync(request.Email);
        Assert.NotNull(user);

        IList<string> roles = await GetRolesAsync(user);
        Assert.Contains(Roles.SupportAgent, roles);
    }

    [Fact]
    public async Task CreateAdminAsync_NonAdminRole_ShouldReturnForbidden()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.SupportAgent);

        CreateUserRequest request = new(
            "New",
            "Admin",
            $"forbidden_admin_{Guid.NewGuid():N}",
            $"forbidden_admin_{Guid.NewGuid():N}@example.com",
            ValidPassword);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("add/admin"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(await FindUserByEmailAsync(request.Email));
    }

    [Fact]
    public async Task CreateAgentAsync_DuplicateEmail_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        ApplicationUser existing = await CreateUserAsync(Roles.Customer);
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        CreateUserRequest request = new(
            "Duplicate",
            "Agent",
            $"duplicate_{Guid.NewGuid():N}",
            existing.Email!,
            ValidPassword);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("add/agent"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAgentAsync_InvalidRequest_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        CreateUserRequest request = new(
            string.Empty,
            "Agent",
            $"invalid_{Guid.NewGuid():N}",
            $"invalid_{Guid.NewGuid():N}@example.com",
            ValidPassword);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("add/agent"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAllAsync_ValidRequest_ShouldReturnUsers()
    {
        await ResetDatabaseAsync();
        ApplicationUser customer = await CreateUserAsync(
            Roles.Customer,
            username: "customer_user",
            email: "customer_user@example.com");
        ApplicationUser agent = await CreateUserAsync(
            Roles.SupportAgent,
            username: "support_agent",
            email: "support_agent@example.com");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.GetAsync($"{Url()}?PageNumber=1", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        IEnumerable<UserSummaryDto>? users =
            await response.Content.ReadFromJsonAsync<IEnumerable<UserSummaryDto>>(CancellationToken);

        Assert.NotNull(users);
        Assert.Contains(users, user =>
            user.Username == customer.UserName &&
            user.Role == Roles.Customer &&
            user.IsActive);
        Assert.Contains(users, user =>
            user.Username == agent.UserName &&
            user.Role == Roles.SupportAgent &&
            user.IsActive);
    }

    [Fact]
    public async Task GetAllAsync_NonAdminRole_ShouldReturnForbidden()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Customer);

        HttpResponseMessage response = await HttpClient.GetAsync($"{Url()}?PageNumber=1", CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAsync_ExistingUserId_ShouldReturnUserDetails()
    {
        await ResetDatabaseAsync();
        ApplicationUser user = await CreateUserAsync(
            Roles.SupportAgent,
            username: "agent_details",
            email: "agent_details@example.com");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.GetAsync(
            Url($"details?UserId={user.Id}"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        DetailedUserResponse? result =
            await response.Content.ReadFromJsonAsync<DetailedUserResponse>(CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal($"{user.FirstName} {user.LastName}", result.FullName);
        Assert.Equal(user.UserName, result.Username);
        Assert.Equal(user.Email, result.Email);
        Assert.Equal(Roles.SupportAgent, result.Role);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetAsync_ExistingUsername_ShouldReturnUserDetails()
    {
        await ResetDatabaseAsync();
        ApplicationUser user = await CreateUserAsync(
            Roles.Customer,
            username: "customer_details",
            email: "customer_details@example.com");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.GetAsync(
            Url($"details?Username={user.UserName}"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        DetailedUserResponse? result =
            await response.Content.ReadFromJsonAsync<DetailedUserResponse>(CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.UserName, result.Username);
        Assert.Equal(Roles.Customer, result.Role);
    }

    [Fact]
    public async Task GetAsync_MissingUser_ShouldReturnNotFound()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage byIdResponse = await HttpClient.GetAsync(
            Url($"details?UserId={Guid.NewGuid()}"),
            CancellationToken);
        HttpResponseMessage byUsernameResponse = await HttpClient.GetAsync(
            Url("details?Username=missing-user"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, byIdResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, byUsernameResponse.StatusCode);
    }

    [Fact]
    public async Task GetAsync_NoIdentifier_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.GetAsync(Url("details"), CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAsync_BothIdentifiers_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        ApplicationUser user = await CreateUserAsync(Roles.Customer);
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.GetAsync(
            Url($"details?UserId={user.Id}&Username={user.UserName}"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InactiveAsync_ExistingUser_ShouldDeactivateUserAndReturnNoContent()
    {
        await ResetDatabaseAsync();
        ApplicationUser user = await CreateUserAsync(Roles.Customer);
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PutAsync(
            Url($"inactive/{user.Id}"),
            null,
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        ApplicationUser? stored = await QueryAsync(context => context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == user.Id, CancellationToken));

        Assert.NotNull(stored);
        Assert.False(stored.IsActive);
    }

    [Fact]
    public async Task ReactiveAsync_InactiveUser_ShouldActivateUserAndReturnNoContent()
    {
        await ResetDatabaseAsync();
        ApplicationUser user = await CreateUserAsync(Roles.Customer, isActive: false);
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PutAsync(
            Url($"reactive/{user.Id}"),
            null,
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        ApplicationUser? stored = await QueryAsync(context => context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == user.Id, CancellationToken));

        Assert.NotNull(stored);
        Assert.True(stored.IsActive);
    }

    [Fact]
    public async Task InactiveAsync_MissingUser_ShouldReturnNotFound()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PutAsync(
            Url($"inactive/{Guid.NewGuid()}"),
            null,
            CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task InactiveAsync_NonAdminRole_ShouldReturnForbidden()
    {
        await ResetDatabaseAsync();
        ApplicationUser user = await CreateUserAsync(Roles.Customer);
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.SupportAgent);

        HttpResponseMessage response = await HttpClient.PutAsync(
            Url($"inactive/{user.Id}"),
            null,
            CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        ApplicationUser? stored = await QueryAsync(context => context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == user.Id, CancellationToken));

        Assert.NotNull(stored);
        Assert.True(stored.IsActive);
    }

    private async Task<ApplicationUser?> FindUserByEmailAsync(string email)
    {
        return await QueryAsync(context => context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.Email == email, CancellationToken));
    }
}
