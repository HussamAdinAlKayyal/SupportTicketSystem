using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;
using SupportTicket.Application.Services;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Tests.Application;

public class CategoryServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidCategory_CreatesCategoryAndSavesChanges()
    {
        var repository = new FakeCategoryRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new CategoryService(repository, unitOfWork);

        await service.CreateAsync(new CreateCategoryCommand("Billing", "Billing questions."));

        Category category = Assert.Single(repository.CreatedCategories);
        Assert.Equal("Billing", category.Name);
        Assert.Equal("Billing questions.", category.Description);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task GetAllAsync_QueryProvided_DelegatesToRepository()
    {
        var repository = new FakeCategoryRepository();
        var expected = new[] { new CategoryDto(1, "Billing", "Questions", DateTime.Now, DateTime.Now) };
        repository.CategoriesToReturn = expected;
        var service = new CategoryService(repository, new FakeUnitOfWork());
        var query = new GetCategoriesQuery(2);

        IEnumerable<CategoryDto> result = await service.GetAllAsync(query);

        Assert.Same(expected, result);
        Assert.Equal(query, repository.LastGetAllQuery);
    }

    [Fact]
    public async Task GetAsync_QueryProvided_DelegatesToRepository()
    {
        var repository = new FakeCategoryRepository();
        var expected = new CategoryDto(4, "Billing", "Questions", DateTime.Now, DateTime.Now);
        repository.CategoryDtoToReturn = expected;
        var service = new CategoryService(repository, new FakeUnitOfWork());
        var query = new GetCategoryQuery(4, null);

        CategoryDto? result = await service.GetAsync(query);

        Assert.Same(expected, result);
        Assert.Equal(query, repository.LastGetQuery);
    }

    [Fact]
    public async Task DeleteAsync_CategoryNotUsed_DeletesCategoryAndSavesChanges()
    {
        var category = new Category("Billing", "Questions.");
        var repository = new FakeCategoryRepository { CategoryToFind = category };
        var unitOfWork = new FakeUnitOfWork();
        var service = new CategoryService(repository, unitOfWork);

        await service.DeleteAsync(new DeleteCategoryCommand(4));

        Assert.Same(category, Assert.Single(repository.DeletedCategories));
        Assert.Equal(4, repository.LastCheckedCategoryId);
        Assert.Equal(4, repository.LastFindCategoryId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task DeleteAsync_CategoryUsed_ThrowsAndDoesNotDelete()
    {
        var repository = new FakeCategoryRepository
        {
            IsUsedByAnyTicket = true,
            CategoryToFind = new Category("Billing", "Questions.")
        };
        var unitOfWork = new FakeUnitOfWork();
        var service = new CategoryService(repository, unitOfWork);

        Exception exception = await Assert.ThrowsAnyAsync<Exception>(
            () => service.DeleteAsync(new DeleteCategoryCommand(4)));

        Assert.Equal("Cannot delete or update any category while it is used in a ticket.", exception.Message);
        Assert.Empty(repository.DeletedCategories);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task DeleteAsync_CategoryDoesNotExist_ThrowsAndDoesNotSave()
    {
        var repository = new FakeCategoryRepository { CategoryToFind = null };
        var unitOfWork = new FakeUnitOfWork();
        var service = new CategoryService(repository, unitOfWork);

        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => service.DeleteAsync(new DeleteCategoryCommand(4)));

        Assert.Empty(repository.DeletedCategories);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_CategoryNotUsed_UpdatesProvidedFieldsAndSavesChanges()
    {
        var category = new Category("Billing", "Questions.");
        var repository = new FakeCategoryRepository { CategoryToFind = category };
        var unitOfWork = new FakeUnitOfWork();
        var service = new CategoryService(repository, unitOfWork);

        await service.UpdateAsync(new UpdateCategoryCommand(4, "Payments", "Payment questions."));

        Assert.Equal("Payments", category.Name);
        Assert.Equal("Payment questions.", category.Description);
        Assert.Equal(4, repository.LastCheckedCategoryId);
        Assert.Equal(4, repository.LastFindCategoryId);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_CategoryUsed_ThrowsAndPreservesCategory()
    {
        var category = new Category("Billing", "Questions.");
        var repository = new FakeCategoryRepository
        {
            IsUsedByAnyTicket = true,
            CategoryToFind = category
        };
        var unitOfWork = new FakeUnitOfWork();
        var service = new CategoryService(repository, unitOfWork);

        await Assert.ThrowsAnyAsync<Exception>(
            () => service.UpdateAsync(new UpdateCategoryCommand(4, "Payments", "Payment questions.")));

        Assert.Equal("Billing", category.Name);
        Assert.Equal("Questions.", category.Description);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_CategoryDoesNotExist_ThrowsAndDoesNotSave()
    {
        var repository = new FakeCategoryRepository { CategoryToFind = null };
        var unitOfWork = new FakeUnitOfWork();
        var service = new CategoryService(repository, unitOfWork);

        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => service.UpdateAsync(new UpdateCategoryCommand(4, "Payments", "Payment questions.")));

        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }
}
