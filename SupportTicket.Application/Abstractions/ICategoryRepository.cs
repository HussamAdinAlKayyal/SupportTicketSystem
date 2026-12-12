using SupportTicket.Application.Dtos;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Application.Abstractions;

public interface ICategoryRepository
{
    Task CreateAsync(Category category);
    Task DeleteAsync(Category category);
    Task<bool> ExistsAsync(int categoryId);
    Task<bool> ExistsAsync(string name);
    Task<Category?> FindAsync(int categoryId);
    Task<IEnumerable<CategoryDto>> GetAllAsync(GetCategoriesQuery query);
    Task<CategoryDto?> GetAsync(GetCategoryQuery query);
    Task<bool> IsUsedByAnyTicketAsync(int categoryId);
}
