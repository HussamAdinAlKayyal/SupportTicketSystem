using Microsoft.EntityFrameworkCore;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Defaults;
using SupportTicket.Infrastructure.Persistence.Identity;
using System.Net;
using System.Net.Http.Json;

namespace SupportTicket.Tests.Api;

public class AuthControllerTests(SupportTicketWebApplicationFactory factory)
    : ControllerTestBase(factory, "api/auth"), IClassFixture<SupportTicketWebApplicationFactory>
{
    [Fact]
    public async Task RegisterAsync_ValidRequest_ShouldCreateCustomerAndReturnCreated()
    {
        await ResetDatabaseAsync();

        string suffix = Guid.NewGuid().ToString("N");
        RegisterRequest request = new()
        {
            FirstName = "Jane",
            LastName = "Doe",
            Username = $"jane_{suffix}",
            Email = $"jane_{suffix}@example.com",
            Password = ValidPassword
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("register"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        AuthResponse? auth = await response.Content.ReadFromJsonAsync<AuthResponse>(CancellationToken);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));

        ApplicationUser? user = await QueryAsync(context => context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Email == request.Email, CancellationToken));

        Assert.NotNull(user);
        Assert.Equal(request.FirstName, user.FirstName);
        Assert.Equal(request.LastName, user.LastName);
        Assert.Equal(request.Username, user.UserName);
        Assert.True(user.IsActive);
    }

    [Fact]
    public async Task RegisterAsync_InvalidEmail_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();

        RegisterRequest request = new()
        {
            FirstName = "Jane",
            LastName = "Doe",
            Username = "jane",
            Email = "not-an-email",
            Password = ValidPassword
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("register"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();

        ApplicationUser existing = await CreateUserAsync(Roles.Customer);

        RegisterRequest request = new()
        {
            FirstName = "Jane",
            LastName = "Doe",
            Username = $"jane_{Guid.NewGuid():N}",
            Email = existing.Email!,
            Password = ValidPassword
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("register"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ShouldReturnAccessToken()
    {
        await ResetDatabaseAsync();

        string suffix = Guid.NewGuid().ToString("N");
        ApplicationUser user = await CreateUserAsync(
            Roles.Customer,
            username: $"customer_{suffix}",
            email: $"customer_{suffix}@example.com");

        LoginRequest request = new()
        {
            Email = user.Email!,
            Password = ValidPassword
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("login"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        AuthResponse? auth = await response.Content.ReadFromJsonAsync<AuthResponse>(CancellationToken);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
    }

    [Fact]
    public async Task LoginAsync_RegisteredUser_ShouldReturnAccessToken()
    {
        await ResetDatabaseAsync();

        string suffix = Guid.NewGuid().ToString("N");
        RegisterRequest registerRequest = new()
        {
            FirstName = "John",
            LastName = "Doe",
            Username = $"john_{suffix}",
            Email = $"john_{suffix}@example.com",
            Password = ValidPassword
        };

        HttpResponseMessage registerResponse = await HttpClient.PostAsJsonAsync(
            Url("register"),
            registerRequest,
            CancellationToken);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        LoginRequest loginRequest = new()
        {
            Email = registerRequest.Email,
            Password = registerRequest.Password
        };

        HttpResponseMessage loginResponse = await HttpClient.PostAsJsonAsync(
            Url("login"),
            loginRequest,
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        AuthResponse? auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(CancellationToken);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();

        ApplicationUser user = await CreateUserAsync(Roles.Customer);

        LoginRequest request = new()
        {
            Email = user.Email!,
            Password = "WrongPassword123!"
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("login"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ShouldReturnNotFound()
    {
        await ResetDatabaseAsync();

        LoginRequest request = new()
        {
            Email = $"missing_{Guid.NewGuid():N}@example.com",
            Password = ValidPassword
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("login"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_InvalidRequest_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();

        LoginRequest request = new()
        {
            Email = "not-an-email",
            Password = string.Empty
        };

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url("login"),
            request,
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
