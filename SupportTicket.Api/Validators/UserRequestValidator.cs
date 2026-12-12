using FluentValidation;
using SupportTicket.Api.Requests;

namespace SupportTicket.Api.Validators;

public class GetUsersRequestValidator : AbstractValidator<GetUsersRequest>
{
    public GetUsersRequestValidator()
    {
        RuleFor(request => request.PageNumber)
            .GreaterThan(0);
    }
}

public class UserRequestValidator : AbstractValidator<GetUserRequest>
{
    public UserRequestValidator()
    {
        RuleFor(request => request)
            .Must(request => string.IsNullOrWhiteSpace(request.UserId) != string.IsNullOrWhiteSpace(request.Username))
            .WithMessage("At least one user field must be supplied.");
    }
}
