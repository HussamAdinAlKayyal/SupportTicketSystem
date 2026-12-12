using FluentValidation;
using SupportTicket.Api.Requests;

namespace SupportTicket.Api.Validators;

public static class RequestValidationRegistration
{
    public static IServiceCollection AddRequestValidation(this IServiceCollection services)
    {
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<RegisterRequest>, RegisterRequestValidator>();
        services.AddScoped<IValidator<CreateTicketRequest>, CreateTicketRequestValidator>();
        services.AddScoped<IValidator<UpdateTicketRequest>, UpdateTicketRequestValidator>();
        services.AddScoped<IValidator<TicketSearchRequest>, TicketSearchRequestValidator>();
        services.AddScoped<IValidator<TicketListingRequest>, TicketListingRequestValidator>();
        services.AddScoped<IValidator<CategoryListingRequest>, CategoryListingRequestValidator>();
        services.AddScoped<IValidator<GetUsersRequest>, GetUsersRequestValidator>();
        services.AddScoped<IValidator<GetUserRequest>, UserRequestValidator>();
        services.AddScoped<IValidator<CreateCategoryRequest>, CreateCategoryRequestValidator>();
        services.AddScoped<IValidator<UpdateCategoryRequest>, UpdateCategoryRequestValidator>();
        services.AddScoped<IValidator<AddCommentRequest>, AddCommentRequestValidator>();
        services.AddScoped<IValidator<ReopenTicketRequest>, ReopenTicketRequestValidator>();
        services.AddScoped<IValidator<ResolveTicketRequest>, ResolveTicketRequestValidator>();
        services.AddScoped<IValidator<AssignTicketRequest>, AssignTicketRequestValidator>();
        services.AddScoped<IValidator<TakeTicketRequest>, TakeTicketRequestValidator>();
        services.AddScoped<IValidator<ChangePriorityRequest>, ChangePriorityRequestValidator>();

        return services;
    }
}
