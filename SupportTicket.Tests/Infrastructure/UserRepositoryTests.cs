using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;
using SupportTicket.Infrastructure.Exceptions;
using SupportTicket.Infrastructure.Persistence.Identity;
using SupportTicket.Infrastructure.Repositories;

namespace SupportTicket.Tests.Infrastructure;

public class UserRepositoryTests : RepositoryTestBase, IClassFixture<InfrastructureTestFixture>
{
    private const string ValidPassword = "Password123!";

    private readonly UserManager<ApplicationUser> userManager;

    private readonly UserRepository repository;

    private int counter;

    public UserRepositoryTests(InfrastructureTestFixture fixture) : base(fixture)
    {
        userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        repository = new(userManager);
    }

    private async Task<ApplicationUser> AddUserAsync(
        string? username = null,
        string role = Roles.Customer,
        bool isActive = true)
    {
        counter++;
        username ??= $"user{counter}";
        ApplicationUser user =
            new(
                "First",
                "Last",
                username,
                $"{username}@example.com")
            {
                IsActive = isActive
            };

        IdentityResult createResult = await userManager.CreateAsync(user, ValidPassword);
        Assert.True(createResult.Succeeded, Describe(createResult));

        IdentityResult roleResult = await userManager.AddToRoleAsync(user, role);
        Assert.True(roleResult.Succeeded, Describe(roleResult));

        return user;
    }

    private static string Describe(IdentityResult result)
    {
        return string.Join(" | ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
    }

    [Fact]
    public async Task CreateUserAsync_ValidDto_CreatesUserAndAssignsRole()
    {
        CreateUserDto dto = new(
            "John",
            "Doe",
            "john.doe",
            "john.doe@example.com",
            ValidPassword,
            Roles.SupportAgent);
        DateTime from = DateTime.Now;

        await repository.CreateUserAsync(dto);
        DateTime to = DateTime.Now;

        ApplicationUser? user = await userManager.FindByNameAsync(dto.Username);
        Assert.NotNull(user);
        Assert.Equal(dto.FirstName, user.FirstName);
        Assert.Equal(dto.LastName, user.LastName);
        Assert.Equal(dto.Username, user.UserName);
        Assert.Equal(dto.Email, user.Email);
        Assert.True(user.IsActive);
        Assert.InRange(user.RegisteredAt, from, to);
        Assert.Contains(Roles.SupportAgent, await userManager.GetRolesAsync(user));
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.SupportAgent)]
    [InlineData(Roles.Adminstrator)]
    public async Task CreateUserAsync_EachSupportedRole_AssignsRequestedRole(string role)
    {
        CreateUserDto dto = new(
            "Role",
            "User",
            $"role.user.{role.ToLowerInvariant()}",
            $"role.user.{role.ToLowerInvariant()}@example.com",
            ValidPassword,
            role);

        await repository.CreateUserAsync(dto);

        ApplicationUser? user = await userManager.FindByNameAsync(dto.Username);
        Assert.NotNull(user);
        IList<string> roles = await userManager.GetRolesAsync(user);
        Assert.Equal([role], roles);
    }

    [Fact]
    public async Task CreateUserAsync_InvalidPassword_ThrowsIdentityExceptionAndDoesNotCreateUser()
    {
        CreateUserDto dto = new(
            "Short",
            "Password",
            "short.password",
            "short.password@example.com",
            "short",
            Roles.Customer);

        await Assert.ThrowsAsync<IdentityException>(() => repository.CreateUserAsync(dto));

        Assert.Null(await userManager.FindByNameAsync(dto.Username));
    }

    [Fact]
    public async Task CreateUserAsync_DuplicateUsername_ThrowsIdentityException()
    {
        await AddUserAsync("duplicate.username");
        CreateUserDto dto = new(
            "Duplicate",
            "Username",
            "duplicate.username",
            "another.email@example.com",
            ValidPassword,
            Roles.Customer);

        await Assert.ThrowsAsync<IdentityException>(() => repository.CreateUserAsync(dto));
    }

    [Fact]
    public async Task CreateUserAsync_DuplicateEmail_ThrowsIdentityException()
    {
        ApplicationUser existing = await AddUserAsync("existing.user");
        CreateUserDto dto = new(
            "Duplicate",
            "Email",
            "duplicate.email",
            existing.Email,
            ValidPassword,
            Roles.Customer);

        await Assert.ThrowsAsync<IdentityException>(() => repository.CreateUserAsync(dto));
    }

    [Fact]
    public async Task ExistsAsync_ExistingUser_ReturnsTrue()
    {
        ApplicationUser user = await AddUserAsync();

        Assert.True(await repository.ExistsAsync(user.Id));
    }

    [Fact]
    public async Task ExistsAsync_MissingUser_ReturnsFalse()
    {
        Assert.False(await repository.ExistsAsync(Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task GetAllAsync_NoUsers_ReturnsEmptyCollection()
    {
        Assert.Empty(await repository.GetAllAsync(new GetUsersQuery(1)));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedUsers()
    {
        ApplicationUser user = await AddUserAsync("mapped.user", Roles.SupportAgent, isActive: false);

        UserSummaryDto summary = Assert.Single(await repository.GetAllAsync(new GetUsersQuery(1)));

        Assert.Equal($"{user.FirstName} {user.LastName}", summary.FullName);
        Assert.Equal(user.UserName, summary.Username);
        Assert.Equal(Roles.SupportAgent, summary.Role);
        Assert.False(summary.IsActive);
    }

    [Fact]
    public async Task GetAllAsync_RespectsPageSizeAndPageNumber()
    {
        const int total = 15;
        for (int i = 1; i <= total; i++)
        {
            await AddUserAsync($"paged.user{i:D2}");
        }

        List<UserSummaryDto> firstPage = [.. await repository.GetAllAsync(new GetUsersQuery(1))];
        List<UserSummaryDto> secondPage = [.. await repository.GetAllAsync(new GetUsersQuery(2))];
        List<UserSummaryDto> thirdPage = [.. await repository.GetAllAsync(new GetUsersQuery(3))];

        Assert.Equal(10, firstPage.Count);
        Assert.Equal(5, secondPage.Count);
        Assert.Empty(thirdPage);
        Assert.Empty(firstPage.Select(u => u.Username).Intersect(secondPage.Select(u => u.Username)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetAllAsync_NonPositivePageNumber_ReturnsFirstPage(int pageNumber)
    {
        for (int i = 1; i <= 15; i++)
        {
            await AddUserAsync($"paged.user{i:D2}");
        }

        List<UserSummaryDto> result = [.. await repository.GetAllAsync(new GetUsersQuery(pageNumber))];

        Assert.Equal(10, result.Count);
    }

    [Fact]
    public async Task GetByUserIdAsync_ExistingUser_ReturnsDetailedUser()
    {
        ApplicationUser user = await AddUserAsync("detailed.by.id", Roles.Adminstrator, isActive: false);

        DetailedUserDto? result = await repository.GetByUserIdAsync(user.Id);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal($"{user.FirstName} {user.LastName}", result.FullName);
        Assert.Equal(user.UserName, result.Username);
        Assert.Equal(user.RegisteredAt, result.RegisteredAt);
        Assert.Equal(user.Email, result.Email);
        Assert.Equal(Roles.Adminstrator, result.Role);
        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task GetByUserIdAsync_MissingUser_ReturnsNull()
    {
        Assert.Null(await repository.GetByUserIdAsync(Guid.NewGuid().ToString()));
    }

    [Fact]
    public async Task GetByUsernameAsync_ExistingUser_ReturnsDetailedUser()
    {
        ApplicationUser user = await AddUserAsync("detailed.by.username", Roles.Customer, isActive: true);

        DetailedUserDto? result = await repository.GetByUsernameAsync(user.UserName!);

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
        Assert.Equal($"{user.FirstName} {user.LastName}", result.FullName);
        Assert.Equal(user.UserName, result.Username);
        Assert.Equal(user.RegisteredAt, result.RegisteredAt);
        Assert.Equal(user.Email, result.Email);
        Assert.Equal(Roles.Customer, result.Role);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetByUsernameAsync_MissingUser_ReturnsNull()
    {
        Assert.Null(await repository.GetByUsernameAsync("missing.user"));
    }

    [Fact]
    public async Task IsActiveAsync_ActiveUser_ReturnsTrue()
    {
        ApplicationUser user = await AddUserAsync(isActive: true);

        Assert.True(await repository.IsActiveAsync(user.Id));
    }

    [Fact]
    public async Task IsActiveAsync_InactiveUser_ReturnsFalse()
    {
        ApplicationUser user = await AddUserAsync(isActive: false);

        Assert.False(await repository.IsActiveAsync(user.Id));
    }

    [Fact]
    public async Task IsActiveAsync_MissingUser_ThrowsEntityNotFoundException()
    {
        string userId = Guid.NewGuid().ToString();

        EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => repository.IsActiveAsync(userId));

        Assert.Contains(userId, exception.Message);
    }

    [Fact]
    public async Task ChangeActivationAsync_ActiveUser_MarksUserInactiveAndPersistsAfterSave()
    {
        ApplicationUser user = await AddUserAsync(isActive: true);

        await repository.ChangeActivationAsync(user.Id, false);
        await Context.SaveChangesAsync(CancellationToken);
        Context.ChangeTracker.Clear();

        ApplicationUser? stored = await userManager.FindByIdAsync(user.Id);
        Assert.NotNull(stored);
        Assert.False(stored.IsActive);
        Assert.False(await repository.IsActiveAsync(user.Id));
    }

    [Fact]
    public async Task ChangeActivationAsync_InactiveUser_MarksUserActiveAndPersistsAfterSave()
    {
        ApplicationUser user = await AddUserAsync(isActive: false);

        await repository.ChangeActivationAsync(user.Id, true);
        await Context.SaveChangesAsync(CancellationToken);
        Context.ChangeTracker.Clear();

        ApplicationUser? stored = await userManager.FindByIdAsync(user.Id);
        Assert.NotNull(stored);
        Assert.True(stored.IsActive);
        Assert.True(await repository.IsActiveAsync(user.Id));
    }
}
