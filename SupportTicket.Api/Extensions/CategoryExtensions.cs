using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Queries;

namespace SupportTicket.Api.Extensions;

public static class CategoryExtensions
{
    public static GetCategoriesQuery ToQuery(this CategoryListingRequest request)
    {
        return new GetCategoriesQuery(request.PageNumber);
    }

    public static CategoryResponse ToResponse(this CategoryDto category)
    {
        return new CategoryResponse(
            category.Id,
            category.Name,
            category.Description,
            category.CreatedAt,
            category.UpdatedAt);
    }
}
