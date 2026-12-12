using Microsoft.AspNetCore.Diagnostics;
using SupportTicket.Application.Exceptions;
using SupportTicket.Domain.Exceptions;
using SupportTicket.Infrastructure.Exceptions;

namespace SupportTicket.Api;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> logger = logger;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, 
        Exception exception, 
        CancellationToken cancellationToken)
    {
        string message = exception.Message;
        logger.LogError(exception, "Unhandled exception occurred!");

        var (statusCode, title, detail) = exception switch
        {
            NonUnqiueCategoryNameException => (StatusCodes.Status400BadRequest, "Non unique category name", message),
            EntityNotFoundException => (StatusCodes.Status404NotFound, "Resource not found", message),
            UsedCategoryException => (StatusCodes.Status400BadRequest, "Used category", message),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "No enough privileges to do the action", message),
            InactiveUserException => (StatusCodes.Status400BadRequest, "Inactive user", message),
            UpdatingUnopenTicketException => (StatusCodes.Status400BadRequest, "Updating unopen ticket", message),
            InvalidPriorityChangeException => (StatusCodes.Status400BadRequest, "Invalid updating for ticket priority", message),
            InvalidStatusException => (StatusCodes.Status400BadRequest, "Invalid status", message),
            ClosedTicketException => (StatusCodes.Status400BadRequest, "Closed ticket", message),
            EmptyOrWhiteSpaceException or IdentityException => (StatusCodes.Status400BadRequest, "Typing mistake", message),
            WrongEmailOrPasswordException => (StatusCodes.Status400BadRequest, "Wrong email or password", message),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong!", null)
        };

        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            extensions: [
                new("traceId", Guid.NewGuid()),
                ]).ExecuteAsync(httpContext);

        return true;
    }
}
