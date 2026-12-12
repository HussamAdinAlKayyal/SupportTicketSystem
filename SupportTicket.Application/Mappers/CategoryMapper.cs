using SupportTicket.Application.Dtos;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Application.Mappers;

public static class CategoryMapper
{
    public static CategoryDto ToDto(this Category category)
    {
        return new(
            category.Id,
            category.Name,
            category.Description,
            category.CreatedAt,
            category.UpdatedAt);
    }
}
