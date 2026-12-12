using Microsoft.EntityFrameworkCore;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Defaults;
using SupportTicket.Domain.Entities;
using SupportTicket.Infrastructure.Persistence.Identity;
using System.Net;
using System.Net.Http.Json;

namespace SupportTicket.Tests.Api;

public class CategoryControllerTests(SupportTicketWebApplicationFactory factory)
    : ControllerTestBase(factory, "api/category"), IClassFixture<SupportTicketWebApplicationFactory>
{
    [Fact]
    public async Task GetAllAsync_NoCategories_ShouldReturnEmptyList()
    {
        await ResetDatabaseAsync();

        HttpResponseMessage response = await HttpClient.GetAsync(Url(), CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        IEnumerable<CategoryResponse>? categories =
            await response.Content.ReadFromJsonAsync<IEnumerable<CategoryResponse>>(CancellationToken);

        Assert.NotNull(categories);
        Assert.Empty(categories);
    }

    [Fact]
    public async Task GetAllAsync_ExistingCategories_ShouldReturnPagedCategoriesOrderedByName()
    {
        await ResetDatabaseAsync();

        List<string> names = [.. Enumerable.Range(0, 12).Select(index => $"category-{index:D2}")];

        foreach (string name in names)
        {
            await CreateCategoryAsync(name, $"description-{name}");
        }

        HttpResponseMessage firstPageResponse =
            await HttpClient.GetAsync($"{Url()}?PageNumber=1", CancellationToken);
        HttpResponseMessage secondPageResponse =
            await HttpClient.GetAsync($"{Url()}?PageNumber=2", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstPageResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);

        IEnumerable<CategoryResponse>? firstPage =
            await firstPageResponse.Content.ReadFromJsonAsync<IEnumerable<CategoryResponse>>(CancellationToken);
        IEnumerable<CategoryResponse>? secondPage =
            await secondPageResponse.Content.ReadFromJsonAsync<IEnumerable<CategoryResponse>>(CancellationToken);

        Assert.NotNull(firstPage);
        Assert.NotNull(secondPage);
        Assert.Equal(names.Take(10), firstPage.Select(category => category.Name));
        Assert.Equal(names.Skip(10), secondPage.Select(category => category.Name));
    }

    [Fact]
    public async Task GetAsync_ExistingCategoryId_ShouldReturnCategory()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("hardware", "Hardware issues");

        HttpResponseMessage response = await HttpClient.GetAsync(Url(category.Id.ToString()), CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        CategoryResponse? result =
            await response.Content.ReadFromJsonAsync<CategoryResponse>(CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(category.Id, result.Id);
        Assert.Equal(category.Name, result.Name);
        Assert.Equal(category.Description, result.Description);
    }

    [Fact]
    public async Task GetAsync_ExistingCategoryName_ShouldReturnCategory()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("software", "Software issues");

        HttpResponseMessage response = await HttpClient.GetAsync(Url(category.Name), CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        CategoryResponse? result =
            await response.Content.ReadFromJsonAsync<CategoryResponse>(CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(category.Id, result.Id);
        Assert.Equal(category.Name, result.Name);
    }

    [Fact]
    public async Task GetAsync_MissingCategory_ShouldReturnNotFound()
    {
        await ResetDatabaseAsync();

        HttpResponseMessage byIdResponse = await HttpClient.GetAsync(Url("999999"), CancellationToken);
        HttpResponseMessage byNameResponse = await HttpClient.GetAsync(Url("missing-category"), CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, byIdResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, byNameResponse.StatusCode);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ShouldCreateCategoryAndReturnCreated()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        CreateCategoryRequest request = new("billing", "Billing questions");
        DateTime from = DateTime.Now;

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(Url(), request, CancellationToken);

        DateTime to = DateTime.Now;

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        Category? category = await QueryAsync(context => context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Name == request.Name, CancellationToken));

        Assert.NotNull(category);
        Assert.Equal(request.Description, category.Description);
        Assert.InRange(category.CreatedAt, from, to);
        Assert.InRange(category.UpdatedAt, from, to);
    }

    [Fact]
    public async Task CreateAsync_NonAdminRole_ShouldReturnForbidden()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Customer);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url(),
            new CreateCategoryRequest("billing", "Billing questions"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Category? category = await QueryAsync(context => context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Name == "billing", CancellationToken));

        Assert.Null(category);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        await CreateCategoryAsync("duplicate", "First category");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url(),
            new CreateCategoryRequest("duplicate", "Second category"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAsync_InvalidRequest_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            Url(),
            new CreateCategoryRequest(string.Empty, string.Empty),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_ShouldUpdateCategoryAndReturnNoContent()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("old-name", "Old description");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        UpdateCategoryRequest request = new("new-name", "New description");
        DateTime from = DateTime.Now;

        HttpResponseMessage response = await HttpClient.PutAsJsonAsync(
            Url(category.Id.ToString()),
            request,
            CancellationToken);

        DateTime to = DateTime.Now;

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Category? updated = await QueryAsync(context => context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == category.Id, CancellationToken));

        Assert.NotNull(updated);
        Assert.Equal(request.Name, updated.Name);
        Assert.Equal(request.Description, updated.Description);
        Assert.InRange(updated.UpdatedAt, from, to);
    }

    [Fact]
    public async Task UpdateAsync_OneUpdatingField_ShouldUpdateCategoryAndReturnNoContent()
    {
        await ResetDatabaseAsync();

        string name = "valid-name";
        Category category = await CreateCategoryAsync(name, "Valid description");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        string newDescription = "New description";
        HttpResponseMessage response = await HttpClient.PutAsJsonAsync(
            Url(category.Id.ToString()),
            new UpdateCategoryRequest(null, newDescription),
            CancellationToken);

        Category? entity = await QueryAsync(context => context.Categories.AsNoTracking().SingleOrDefaultAsync(c => c.Id == category.Id, CancellationToken));
        Assert.NotNull(entity);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(name, entity.Name);
        Assert.Equal(newDescription, entity.Description);
    }

    [Fact]
    public async Task UpdateAsync_InvalidRequest_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("valid-name", "Valid description");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PutAsJsonAsync(
            Url(category.Id.ToString()),
            new UpdateCategoryRequest(null, null),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateAsync_CategoryUsedByTicket_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("used-category", "Used by a ticket");
        ApplicationUser owner = await CreateUserAsync(Roles.Customer);
        await CreateTicketAsync(category.Id, owner.Id);
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PutAsJsonAsync(
            Url(category.Id.ToString()),
            new UpdateCategoryRequest("new-name", "New description"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Category? stored = await QueryAsync(context => context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == category.Id, CancellationToken));

        Assert.NotNull(stored);
        Assert.Equal(category.Name, stored.Name);
    }

    [Fact]
    public async Task UpdateAsync_MissingCategory_ShouldReturnNotFound()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.PutAsJsonAsync(
            Url("999999"),
            new UpdateCategoryRequest("new-name", "New description"),
            CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_ValidRequest_ShouldDeleteCategoryAndReturnNoContent()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("temporary", "Temporary category");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.DeleteAsync(
            Url(category.Id.ToString()),
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Category? deleted = await QueryAsync(context => context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == category.Id, CancellationToken));

        Assert.Null(deleted);
    }

    [Fact]
    public async Task DeleteAsync_CategoryUsedByTicket_ShouldReturnBadRequest()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("used-category", "Used by a ticket");
        ApplicationUser owner = await CreateUserAsync(Roles.Customer);
        await CreateTicketAsync(category.Id, owner.Id);
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.DeleteAsync(
            Url(category.Id.ToString()),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Category? stored = await QueryAsync(context => context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == category.Id, CancellationToken));

        Assert.NotNull(stored);
    }

    [Fact]
    public async Task DeleteAsync_MissingCategory_ShouldReturnNotFound()
    {
        await ResetDatabaseAsync();
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.Adminstrator);

        HttpResponseMessage response = await HttpClient.DeleteAsync(Url("999999"), CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_NonAdminRole_ShouldReturnForbidden()
    {
        await ResetDatabaseAsync();
        Category category = await CreateCategoryAsync("protected", "Protected category");
        AddAuthorizationHeader(Guid.NewGuid().ToString(), Roles.SupportAgent);

        HttpResponseMessage response = await HttpClient.DeleteAsync(
            Url(category.Id.ToString()),
            CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Category? stored = await QueryAsync(context => context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == category.Id, CancellationToken));

        Assert.NotNull(stored);
    }
}
