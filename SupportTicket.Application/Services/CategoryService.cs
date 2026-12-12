using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Application.Services;

public class CategoryService(
    ICategoryRepository categoryRepository, 
    IUnitOfWork unitOfWork)
{
    public async Task CreateAsync(CreateCategoryCommand command)
    {
        if (await categoryRepository.ExistsAsync(command.Name))
        {
            throw new NonUnqiueCategoryNameException(command.Name);
        }
        Category category = new(command.Name, command.Description);
        await categoryRepository.CreateAsync(category);
        await unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(DeleteCategoryCommand command)
    {
        await ThrowIfCategoryIsUsedAsync(command.CategoryId);
        Category category = await FindAsync(command.CategoryId);
        await categoryRepository.DeleteAsync(category);
        await unitOfWork.SaveChangesAsync();
    }

    private async Task<Category> FindAsync(int categoryId) => await categoryRepository.FindAsync(categoryId) ?? throw new EntityNotFoundException("category", "id", categoryId);

    public Task<IEnumerable<CategoryDto>> GetAllAsync(GetCategoriesQuery query)
    {
        return categoryRepository.GetAllAsync(query);
    }

    public async Task<CategoryDto?> GetAsync(GetCategoryQuery query)
    {
        return await categoryRepository.GetAsync(query);
    }

    private async Task ThrowIfCategoryIsUsedAsync(int categoryId)
    {
        if (await categoryRepository.IsUsedByAnyTicketAsync(categoryId))
        {
            throw new UsedCategoryException();
        }
    }

    public async Task UpdateAsync(UpdateCategoryCommand command)
    {
        await ThrowIfCategoryIsUsedAsync(command.CategoryId);
        Category category = await FindAsync(command.CategoryId);
        category.SetName(command.Name);
        category.SetDescription(command.Description);
        await unitOfWork.SaveChangesAsync();
    }
}
