using SupportTicket.Infrastructure;

namespace SupportTicket.Api.Extensions;

public static class WebApplicationExtensions
{
    public static async Task MigrateAsync(this WebApplication app)
    {
        using IServiceScope scope = app.Services.CreateScope();
        await scope.MigrateAsync();
    }

    public static async Task SeedAsync(this WebApplication app)
    {
        using IServiceScope scope = app.Services.CreateScope();
        await scope.SeedAsync();
    }
}
