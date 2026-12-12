using SupportTicket.Api.Defaults;
using SupportTicket.Application;
using SupportTicket.Application.Defaults;
using SupportTicket.Infrastructure;
using SupportTicket.Api.Validators;
using SupportTicket.Api.Extensions;
using SupportTicket.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers(o => o.Filters.AddService<FluentValidationActionFilter>());
builder.Services.AddScoped<FluentValidationActionFilter>();
builder.Services.AddRequestValidation();
builder.Services.AddOpenApi();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.CanTakeTickets, b => b.RequireRole(Roles.SupportAgent, Roles.Adminstrator))
    .AddPolicy(Policies.CanAssignTickets, b => b.RequireRole(Roles.SupportAgent, Roles.Adminstrator))
    .AddPolicy(Policies.CanAddComments, b => b.RequireRole(Roles.SupportAgent, Roles.Adminstrator))
    .AddPolicy(Policies.CanAddInternalNotes, b => b.RequireRole(Roles.SupportAgent, Roles.Adminstrator))
    .AddPolicy(Policies.CanManageCategories, b => b.RequireRole(Roles.Adminstrator));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
using (IServiceScope scope = app.Services.CreateScope())
{
    await scope.MigrateAsync();
    await scope.SeedAsync();
    //await scope.AddAdminAccountAsync();
}
app.MapControllers();
app.Run();

public partial class Program { }