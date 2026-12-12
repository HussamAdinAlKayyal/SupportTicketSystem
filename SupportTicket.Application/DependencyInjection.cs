using Microsoft.Extensions.DependencyInjection;
using SupportTicket.Application.Services;

namespace SupportTicket.Application;

public static class DependencyInjection
{
    public static void AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<TicketService>();
        services.AddScoped<UserService>();
    }
}
