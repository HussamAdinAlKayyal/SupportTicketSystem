using FluentValidation;
using SupportTicket.Api.Requests;

namespace SupportTicket.Api.Validators;

public sealed class CategoryListingRequestValidator : AbstractValidator<CategoryListingRequest>
{
    public CategoryListingRequestValidator()
    {
        RuleFor(request => request.PageNumber)
            .GreaterThan(0);
    }
}

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(32);

        RuleFor(request => request.Description)
            .NotEmpty()
            .MaximumLength(256);
    }
}

public sealed class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(request => request)
            .Must(request => request.Name is not null || request.Description is not null);

        RuleFor(request => request.Name)
            .NotEmpty()
            .When(request => request.Name is not null)
            .MaximumLength(32);

        RuleFor(request => request.Description)
            .NotEmpty()
            .When(request => request.Description is not null)
            .MaximumLength(256);
    }
}
