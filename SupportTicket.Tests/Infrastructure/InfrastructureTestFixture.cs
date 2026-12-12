using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportTicket.Application.Defaults;
using SupportTicket.Infrastructure.Persistence;
using SupportTicket.Infrastructure.Persistence.Identity;

namespace SupportTicket.Tests.Infrastructure;

public sealed class InfrastructureTestFixture : IDisposable
{
    private readonly string databaseName = $"SupportTicketDb_Tests_{Guid.NewGuid():N}";

    private readonly ServiceProvider serviceProvider;

    public InfrastructureTestFixture()
    {
        string connectionString =
            $"Data Source=.;Initial Catalog={databaseName};Integrated Security=True;Encrypt=True;Trust Server Certificate=True";

        ServiceCollection services = new();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        serviceProvider = services.BuildServiceProvider();

        using IServiceScope scope = serviceProvider.CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();
        SeedRolesAsync(context).GetAwaiter().GetResult();
    }

    public IServiceScope CreateScope() => serviceProvider.CreateScope();

    public async Task ResetAsync()
    {
        using IServiceScope scope = CreateScope();
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        context.Messages.RemoveRange(context.Messages);
        context.Tickets.RemoveRange(context.Tickets);
        context.UserRoles.RemoveRange(context.UserRoles);
        context.RoleClaims.RemoveRange(context.RoleClaims);
        context.UserClaims.RemoveRange(context.UserClaims);
        context.UserLogins.RemoveRange(context.UserLogins);
        context.UserTokens.RemoveRange(context.UserTokens);
        context.Roles.RemoveRange(context.Roles);
        context.Users.RemoveRange(context.Users);
        context.Categories.RemoveRange(context.Categories);
        await context.SaveChangesAsync();

        await SeedRolesAsync(context);
    }

    private static async Task SeedRolesAsync(ApplicationDbContext context)
    {
        string[] roles = [Roles.Adminstrator, Roles.Customer, Roles.SupportAgent];

        foreach (string role in roles)
        {
            if (!await context.Roles.AnyAsync(r => r.Name == role))
            {
                await context.Roles.AddAsync(new IdentityRole(role) { NormalizedName = role.ToUpperInvariant() });
            }
        }

        await context.SaveChangesAsync();
    }

    public void Dispose()
    {
        try
        {
            using IServiceScope scope = CreateScope();
            scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureDeleted();
        }
        catch
        {

        }

        serviceProvider.Dispose();
    }
}
