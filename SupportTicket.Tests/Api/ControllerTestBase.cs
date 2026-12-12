using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportTicket.Application.Defaults;
using SupportTicket.Domain.Entities;
using SupportTicket.Infrastructure.Persistence;
using SupportTicket.Infrastructure.Persistence.Identity;

namespace SupportTicket.Tests.Api;

public abstract class ControllerTestBase(SupportTicketWebApplicationFactory factory, string baseAddress) : IDisposable
{
    protected const string ValidPassword = "Password123!";

    private readonly HttpClient client = factory.CreateClient();

    protected SupportTicketWebApplicationFactory Factory { get; } = factory;

    protected string BaseAddress { get; } = baseAddress.Trim('/');

    protected HttpClient HttpClient => client;

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected string Url(string relative = "")
    {
        string path = $"/{BaseAddress}";
        return string.IsNullOrWhiteSpace(relative)
            ? path
            : $"{path}/{relative.TrimStart('/')}";
    }

    protected IServiceScope CreateScope() => Factory.Services.CreateScope();

    protected async Task<T> QueryAsync<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await query(context);
    }

    protected void AddAuthorizationHeader(string userId, string role)
    {
        HttpClient.DefaultRequestHeaders.Authorization = new("test", $"{userId} {role}");
    }

    protected async Task ResetDatabaseAsync()
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await context.Messages.ExecuteDeleteAsync(CancellationToken);
        await context.Tickets.ExecuteDeleteAsync(CancellationToken);
        await context.UserRoles.ExecuteDeleteAsync(CancellationToken);
        await context.RoleClaims.ExecuteDeleteAsync(CancellationToken);
        await context.UserClaims.ExecuteDeleteAsync(CancellationToken);
        await context.UserLogins.ExecuteDeleteAsync(CancellationToken);
        await context.UserTokens.ExecuteDeleteAsync(CancellationToken);
        await context.Roles.ExecuteDeleteAsync(CancellationToken);
        await context.Users.ExecuteDeleteAsync(CancellationToken);
        await context.Categories.ExecuteDeleteAsync(CancellationToken);

        await SeedRolesAsync(context);
    }

    protected async Task<ApplicationUser> CreateUserAsync(
        string role,
        string? username = null,
        string? email = null,
        string password = ValidPassword,
        bool isActive = true)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        await EnsureRolesAsync(scope.ServiceProvider);

        UserManager<ApplicationUser> userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string suffix = Guid.NewGuid().ToString("N");
        username ??= $"user_{suffix}";
        email ??= $"{username}@example.com";

        ApplicationUser user = new("First", "Last", username, email)
        {
            IsActive = isActive
        };

        EnsureSucceeded(await userManager.CreateAsync(user, password));
        EnsureSucceeded(await userManager.AddToRoleAsync(user, role));

        return user;
    }

    protected async Task<IList<string>> GetRolesAsync(ApplicationUser user)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        UserManager<ApplicationUser> userManager =
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return await userManager.GetRolesAsync(user);
    }

    protected async Task<Category> CreateCategoryAsync(string? name = null, string? description = null)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Category category = new(
            name ?? $"category-{Guid.NewGuid():N}",
            description ?? "description");

        await context.Categories.AddAsync(category, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        return category;
    }

    protected async Task<Ticket> CreateTicketAsync(int categoryId, string ownerId, string? subject = null)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Ticket ticket = new(
            subject ?? $"subject-{Guid.NewGuid():N}",
            "description",
            categoryId,
            ownerId);

        await context.Tickets.AddAsync(ticket, CancellationToken);
        await context.SaveChangesAsync(CancellationToken);

        return ticket;
    }

    private static async Task EnsureRolesAsync(IServiceProvider services)
    {
        RoleManager<IdentityRole> roleManager =
            services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (string role in new[] { Roles.Customer, Roles.SupportAgent, Roles.Adminstrator })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }
    }

    private static async Task SeedRolesAsync(ApplicationDbContext context)
    {
        foreach (string role in new[] { Roles.Customer, Roles.SupportAgent, Roles.Adminstrator })
        {
            await context.Roles.AddAsync(new IdentityRole(role)
            {
                NormalizedName = role.ToUpperInvariant()
            });
        }

        await context.SaveChangesAsync();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            string errors = string.Join(" | ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
            throw new InvalidOperationException(errors);
        }
    }

    public void Dispose()
    {
        client.Dispose();
        GC.SuppressFinalize(this);
    }
}
