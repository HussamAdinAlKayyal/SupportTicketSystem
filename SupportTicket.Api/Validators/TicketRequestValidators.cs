using FluentValidation;
using SupportTicket.Api.Requests;

namespace SupportTicket.Api.Validators;

public sealed class CreateTicketRequestValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketRequestValidator()
    {
        RuleFor(request => request.Subject)
            .NotEmpty();

        RuleFor(request => request.Description)
            .NotEmpty();

        RuleFor(request => request.CategoryId)
            .GreaterThan(0);
    }
}

public sealed class UpdateTicketRequestValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketRequestValidator()
    {
        RuleFor(request => request)
            .Must(request => request.Subject is not null ||
                             request.Description is not null ||
                             request.CategoryId.HasValue)
            .WithMessage("At least one ticket field must be supplied.");

        RuleFor(request => request.Subject)
            .NotEmpty()
            .When(request => request.Subject is not null);

        RuleFor(request => request.Description)
            .NotEmpty()
            .When(request => request.Description is not null);

        RuleFor(request => request.CategoryId)
            .GreaterThan(0)
            .When(request => request.CategoryId.HasValue);
    }
}

public sealed class TicketSearchRequestValidator : AbstractValidator<TicketSearchRequest>
{
    public TicketSearchRequestValidator()
    {
        RuleFor(request => request)
            .Must(request =>
                string.IsNullOrWhiteSpace(request.Subject) !=
                string.IsNullOrWhiteSpace(request.TicketId))
            .WithMessage("Provide exactly one non-empty subject or ticket id.");
    }
}

public sealed class TicketListingRequestValidator : AbstractValidator<TicketListingRequest>
{
    public TicketListingRequestValidator()
    {
        RuleFor(request => request.PageNumber)
            .GreaterThan(0);

        RuleFor(request => request.Status)
            .Must(value => !value.HasValue || Enum.IsDefined(value.Value));

        RuleFor(request => request.Priority)
            .Must(value => !value.HasValue || Enum.IsDefined(value.Value));

        RuleFor(request => request.CategoryId)
            .GreaterThan(0)
            .When(request => request.CategoryId.HasValue);

        RuleFor(request => request.AgentId)
            .NotEmpty()
            .When(request => request.AgentId is not null);

        RuleFor(request => request.CustomerId)
            .NotEmpty()
            .When(request => request.CustomerId is not null);

        RuleFor(request => request.OrderBy)
            .Must(value => Enum.IsDefined(value));
    }
}

public sealed class AddCommentRequestValidator : AbstractValidator<AddCommentRequest>
{
    public AddCommentRequestValidator()
    {
        RuleFor(request => request.Text)
            .NotEmpty()
            .MaximumLength(1024);
    }
}

public sealed class ReopenTicketRequestValidator : AbstractValidator<ReopenTicketRequest>
{
    public ReopenTicketRequestValidator()
    {
        RuleFor(request => request.Reason)
            .NotEmpty()
            .MaximumLength(1024);
    }
}

public sealed class ResolveTicketRequestValidator : AbstractValidator<ResolveTicketRequest>
{
    public ResolveTicketRequestValidator()
    {
        RuleFor(request => request.Message)
            .NotEmpty()
            .MaximumLength(1024);
    }
}

public sealed class AssignTicketRequestValidator : AbstractValidator<AssignTicketRequest>
{
    public AssignTicketRequestValidator()
    {
        RuleFor(request => request.Priority)
            .Must(value => Enum.IsDefined(value));
    }
}

public sealed class TakeTicketRequestValidator : AbstractValidator<TakeTicketRequest>
{
    public TakeTicketRequestValidator()
    {
        RuleFor(request => request.Priority)
            .Must(value => Enum.IsDefined(value));
    }
}

public sealed class ChangePriorityRequestValidator : AbstractValidator<ChangePriorityRequest>
{
    public ChangePriorityRequestValidator()
    {
        RuleFor(request => request.Priority)
            .Must(value => Enum.IsDefined(value));
    }
}
