using Microsoft.EntityFrameworkCore;
using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Mappers;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;
using SupportTicket.Infrastructure.Persistence;

namespace SupportTicket.Infrastructure.Repositories;

public class CategoryRepository(ApplicationDbContext context) : ICategoryRepository
{
    private const int PageSize = 10;

    public async Task CreateAsync(Category category)
    {
        await context.Categories.AddAsync(category);
    }

    public Task DeleteAsync(Category category)
    {
        context.Categories.Remove(category);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistsAsync(int categoryId)
    {
        return await context.Categories.AsNoTracking().AnyAsync(c => c.Id == categoryId);
    }

    public async Task<bool> ExistsAsync(string name)
    {
        return await context.Categories.AsNoTracking().AnyAsync(c => c.Name == name);
    }

    public Task<Category?> FindAsync(int categoryId)
    {
        return context.Categories.FirstOrDefaultAsync(category => category.Id == categoryId);
    }

    public async Task<IEnumerable<CategoryDto>> GetAllAsync(GetCategoriesQuery query)
    {
        int skip = query.PageNumber <= 1
            ? 0
            : (int)Math.Min(((long)query.PageNumber - 1) * PageSize, int.MaxValue);

        return await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ThenBy(category => category.Id)
            .Skip(skip)
            .Take(PageSize)
            .Select(category => category.ToDto())
            .ToListAsync();
    }

    public async Task<CategoryDto?> GetAsync(GetCategoryQuery query)
    {
        if (query.CategoryId.HasValue)
        {
            return (await context.Categories.FindAsync(query.CategoryId))?.ToDto();
        }
        if (query.Name is not null)
        {
            return (await context.Categories.FirstOrDefaultAsync(c => c.Name == query.Name))?.ToDto();
        }
        throw new NotImplementedException();
    }

    public Task<bool> IsUsedByAnyTicketAsync(int categoryId)
    {
        var values = from category in context.Categories.AsNoTracking()
                     join ticket in context.Tickets.AsNoTracking() on category.Id equals ticket.CategoryId
                     where category.Id == categoryId
                     select 1;
        return Task.FromResult(values.Any());
    }
}
