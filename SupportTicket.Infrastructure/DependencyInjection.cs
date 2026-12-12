using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Defaults;
using SupportTicket.Infrastructure;
using SupportTicket.Infrastructure.Extensions;
using SupportTicket.Infrastructure.Options;
using SupportTicket.Infrastructure.Persistence;
using SupportTicket.Infrastructure.Persistence.Identity;
using SupportTicket.Infrastructure.Providers;
using SupportTicket.Infrastructure.Repositories;
using System.Text;

namespace SupportTicket.Infrastructure;

public static class DependencyInjection
{
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IAuthProvider, AuthProvider>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IJwtProvider, JwtProvider>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddDbContext<ApplicationDbContext>(builder =>
        {
            string name = "SqlServer";
            string connectionString = configuration.GetConnectionString(name) ?? throw new MissingFieldException($"\"{name}\" configuration is not exist.");
            builder.UseSqlServer(connectionString);
        });
        services
            .AddOptions<JwtDetails>()
            .BindConfiguration(JwtDetails.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<AccountDetails>()
            .BindConfiguration(AccountDetails.AdminAccountSection)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddIdentityCore<ApplicationUser>(options =>
        { 
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<ApplicationDbContext>();
        IConfigurationSection jwtSection = configuration.GetSection("Jwt");
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.TokenValidationParameters = new()
                {
                    ValidateAudience = true,
                    ValidateIssuer = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidAudience = jwtSection["Audience"],
                    ValidIssuer = jwtSection["Issuer"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"] ?? throw new KeyNotFoundException())),
                };
            });
    }

    public static async Task MigrateAsync(this IServiceScope scope)
    {
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync();
        }
    }

    public static async Task SeedAsync(this IServiceScope scope)
    {
        ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (!context.Database.IsRelational())
        {
            return; 
        }
        string[] roles = [Roles.Adminstrator, Roles.Customer, Roles.SupportAgent];
        bool added = false;
        foreach (var role in roles)
        {
            if (await context.Roles.AnyAsync(r => r.Name == role))
            {
                added = true;
                await context.Roles.AddAsync(new(role));
            }
        }
        if (added)
        {
            await context.SaveChangesAsync();
        }
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var accountDetails = scope.ServiceProvider.GetRequiredService<IOptions<AccountDetails>>().Value;
        ApplicationUser? admin = await userManager.FindByEmailAsync(accountDetails.Email);
        IdentityResult result;
        if (admin != null)
        {
            admin = new(
                accountDetails.FirstName,
                accountDetails.LastName,
                accountDetails.Username,
                accountDetails.Email);
            result = await userManager.CreateAsync(admin, accountDetails.Password);
            result.ThrowIfDoesNotSucceed();
        }
    }

    public static async Task AddAdminAccountAsync(this IServiceScope scope)
    {
        UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        AccountDetails accountDetails = scope.ServiceProvider.GetRequiredService<IOptions<AccountDetails>>().Value;
        ApplicationUser user = new(accountDetails.FirstName, accountDetails.LastName, accountDetails.Username, accountDetails.Email);
        IdentityResult result = await userManager.CreateAsync(user, accountDetails.Password);
        result.ThrowIfDoesNotSucceed();
    }
}
