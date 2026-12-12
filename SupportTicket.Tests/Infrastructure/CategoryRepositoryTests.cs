using Microsoft.EntityFrameworkCore;
using SupportTicket.Application.Dtos;
using SupportTicket.Domain.Entities;
using SupportTicket.Infrastructure;
using SupportTicket.Infrastructure.Persistence.Identity;
using SupportTicket.Infrastructure.Repositories;

namespace SupportTicket.Tests.Infrastructure;

public class CategoryRepositoryTests(InfrastructureTestFixture fixture)
    : RepositoryTestBase(fixture), IClassFixture<InfrastructureTestFixture>
{
    private int counter;

    private CategoryRepository CreateRepository() => new(Context);

    private Category CreateCategory(string? name = null)
    {
        counter++;
        return new(name ?? $"Category {counter}", $"Description {counter}");
    }

    private async Task<Category> AddCategoryAsync(string? name = null)
    {
        Category category = CreateCategory(name);
        await Context.Categories.AddAsync(category);
        await Context.SaveChangesAsync();
        return category;
    }

    private async Task<ApplicationUser> AddUserAsync()
    {
        counter++;
        ApplicationUser user = new("First", "Last", $"category-user{counter}", $"category-user{counter}@example.com");
        Context.Users.Add(user);
        await Context.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task CreateAsync_ValidCategory_ShouldBeStored()
    {
        DateTime from = DateTime.Now;
        Category category = await AddCategoryAsync();
        DateTime to = DateTime.Now;

        Assert.NotEqual(0, category.Id);
        Category? stored = await Context.Categories.FindAsync([category.Id], CancellationToken);
        Assert.NotNull(stored);
        Assert.Equal(category.Name, stored.Name);
        Assert.Equal(category.Description, stored.Description);
        Assert.InRange(stored.CreatedAt, from, to);
        Assert.InRange(stored.UpdatedAt, from, to);
    }

    [Fact]
    public async Task DeleteAsync_ExistingCategory_ShouldRemoveIt()
    {
        Category category = await AddCategoryAsync();
        CategoryRepository repository = CreateRepository();
        UnitOfWork unitOfWork = new(Context);

        await repository.DeleteAsync(category);
        await unitOfWork.SaveChangesAsync();

        Assert.Null(await Context.Categories.FindAsync([category.Id], CancellationToken));
        Assert.False(await Context.Categories.AnyAsync(c => c.Id == category.Id, CancellationToken));
    }

    [Fact]
    public async Task ExistsAsync_ById_ReturnsTrueWhenCategoryExists()
    {
        Category category = await AddCategoryAsync();

        Assert.True(await CreateRepository().ExistsAsync(category.Id));
    }

    [Fact]
    public async Task ExistsAsync_ById_ReturnsFalseWhenCategoryDoesNotExist()
    {
        Assert.False(await CreateRepository().ExistsAsync(int.MaxValue));
    }

    [Fact]
    public async Task ExistsAsync_ByName_ReturnsTrueWhenCategoryExists()
    {
        Category category = await AddCategoryAsync("Unique category name");

        Assert.True(await CreateRepository().ExistsAsync(category.Name));
    }

    [Fact]
    public async Task ExistsAsync_ByName_ReturnsFalseWhenCategoryDoesNotExist()
    {
        Assert.False(await CreateRepository().ExistsAsync("A category that does not exist"));
    }

    [Fact]
    public async Task FindAsync_ExistingCategory_ReturnsCategory()
    {
        Category category = await AddCategoryAsync();

        Category? result = await CreateRepository().FindAsync(category.Id);

        Assert.NotNull(result);
        Assert.Equal(category.Id, result.Id);
        Assert.Equal(category.Name, result.Name);
        Assert.Equal(category.Description, result.Description);
    }

    [Fact]
    public async Task FindAsync_MissingCategory_ReturnsNull()
    {
        Assert.Null(await CreateRepository().FindAsync(int.MaxValue));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsCategoriesOrderedByName()
    {
        await AddCategoryAsync("Charlie");
        await AddCategoryAsync("Alpha");
        await AddCategoryAsync("Bravo");

        IEnumerable<CategoryDto> result = await CreateRepository().GetAllAsync(new(1));

        Assert.Equal(["Alpha", "Bravo", "Charlie"], result.Select(c => c.Name));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedProperties()
    {
        Category category = await AddCategoryAsync("Mapped category");

        CategoryDto result = Assert.Single(await CreateRepository().GetAllAsync(new(1)));

        Assert.Equal(category.Id, result.Id);
        Assert.Equal(category.Name, result.Name);
        Assert.Equal(category.Description, result.Description);
        Assert.Equal(category.CreatedAt, result.CreatedAt);
        Assert.Equal(category.UpdatedAt, result.UpdatedAt);
    }

    [Fact]
    public async Task GetAllAsync_RespectsPageSizeAndPageNumber()
    {
        const int total = 25;
        for (int i = 1; i <= total; i++)
        {
            await AddCategoryAsync($"Category {i:D2}");
        }

        CategoryRepository repository = CreateRepository();

        List<CategoryDto> firstPage = [.. await repository.GetAllAsync(new(1))];
        List<CategoryDto> secondPage = [.. await repository.GetAllAsync(new(2))];
        List<CategoryDto> thirdPage = [.. await repository.GetAllAsync(new(3))];
        List<CategoryDto> fourthPage = [.. await repository.GetAllAsync(new(4))];

        Assert.Equal(10, firstPage.Count);
        Assert.Equal(10, secondPage.Count);
        Assert.Equal(5, thirdPage.Count);
        Assert.Empty(fourthPage);
        Assert.Equal("Category 01", firstPage[0].Name);
        Assert.Equal("Category 10", firstPage[9].Name);
        Assert.Equal("Category 11", secondPage[0].Name);
        Assert.Equal("Category 20", secondPage[9].Name);
        Assert.Equal("Category 21", thirdPage[0].Name);
        Assert.Equal("Category 25", thirdPage[4].Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task GetAllAsync_NonPositivePageNumber_ReturnsFirstPage(int pageNumber)
    {
        for (int i = 1; i <= 15; i++)
        {
            await AddCategoryAsync($"Category {i:D2}");
        }

        List<CategoryDto> result = [.. await CreateRepository().GetAllAsync(new(pageNumber))];

        Assert.Equal(10, result.Count);
        Assert.Equal("Category 01", result[0].Name);
        Assert.Equal("Category 10", result[9].Name);
    }

    [Fact]
    public async Task GetAllAsync_NoCategories_ReturnsEmptyCollection()
    {
        Assert.Empty(await CreateRepository().GetAllAsync(new(1)));
    }

    [Fact]
    public async Task GetAsync_ById_ReturnsCategory()
    {
        Category category = await AddCategoryAsync();

        CategoryDto? result = await CreateRepository().GetAsync(new(category.Id, null));

        Assert.NotNull(result);
        Assert.Equal(category.Id, result.Id);
        Assert.Equal(category.Name, result.Name);
    }

    [Fact]
    public async Task GetAsync_MissingId_ReturnsNull()
    {
        Assert.Null(await CreateRepository().GetAsync(new(int.MaxValue, null)));
    }

    [Fact]
    public async Task GetAsync_ByName_ReturnsCategory()
    {
        Category category = await AddCategoryAsync("Lookup by name");

        CategoryDto? result = await CreateRepository().GetAsync(new(null, category.Name));

        Assert.NotNull(result);
        Assert.Equal(category.Id, result.Id);
        Assert.Equal(category.Name, result.Name);
    }

    [Fact]
    public async Task GetAsync_MissingName_ReturnsNull()
    {
        Assert.Null(await CreateRepository().GetAsync(new(null, "Missing category")));
    }

    [Fact]
    public async Task GetAsync_NeitherIdNorName_ThrowsNotImplementedException()
    {
        await Assert.ThrowsAsync<NotImplementedException>(
            () => CreateRepository().GetAsync(new(null, null)));
    }

    [Fact]
    public async Task IsUsedByAnyTicketAsync_CategoryUsedByTicket_ReturnsTrue()
    {
        Category category = await AddCategoryAsync();
        ApplicationUser owner = await AddUserAsync();
        Context.Tickets.Add(new Ticket("Subject", "Description", category.Id, owner.Id));
        await Context.SaveChangesAsync(CancellationToken);

        Assert.True(await CreateRepository().IsUsedByAnyTicketAsync(category.Id));
    }

    [Fact]
    public async Task IsUsedByAnyTicketAsync_CategoryNotUsedByAnyTicket_ReturnsFalse()
    {
        Category category = await AddCategoryAsync();

        Assert.False(await CreateRepository().IsUsedByAnyTicketAsync(category.Id));
    }

    [Fact]
    public async Task IsUsedByAnyTicketAsync_OnlyOtherCategoriesUsed_ReturnsFalse()
    {
        Category usedCategory = await AddCategoryAsync();
        Category unusedCategory = await AddCategoryAsync();
        ApplicationUser owner = await AddUserAsync();
        Context.Tickets.Add(new Ticket("Subject", "Description", usedCategory.Id, owner.Id));
        await Context.SaveChangesAsync(CancellationToken);

        Assert.True(await CreateRepository().IsUsedByAnyTicketAsync(usedCategory.Id));
        Assert.False(await CreateRepository().IsUsedByAnyTicketAsync(unusedCategory.Id));
    }

    [Fact]
    public async Task IsUsedByAnyTicketAsync_MissingCategory_ReturnsFalse()
    {
        Assert.False(await CreateRepository().IsUsedByAnyTicketAsync(int.MaxValue));
    }
}
