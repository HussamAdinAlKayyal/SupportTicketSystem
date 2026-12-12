using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Queries;
using SupportTicket.Domain.Entities;

namespace SupportTicket.Tests.Application;

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCount { get; private set; }

    public Task<int> SaveChangesAsync()
    {
        SaveChangesCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakeAuthProvider : IAuthProvider
{
    public LoginProviderResult LoginResult { get; set; } = new("user-1", []);
    public RegistrationProviderResult RegistrationResult { get; set; } = new("user-1");
    public LoginCommand? LoginCommand { get; private set; }
    public RegisterUserCommand? RegisterUserCommand { get; private set; }

    public Task<LoginProviderResult> LoginAsync(LoginCommand command)
    {
        LoginCommand = command;
        return Task.FromResult(LoginResult);
    }

    public Task<RegistrationProviderResult> RegisterAsync(RegisterUserCommand command)
    {
        RegisterUserCommand = command;
        return Task.FromResult(RegistrationResult);
    }
}

internal sealed class FakeJwtProvider : IJwtProvider
{
    public AccessTokenParameters? Parameters { get; private set; }
    public string Token { get; set; } = "test-token";

    public Task<string> GenerateAccessTokenAsync(AccessTokenParameters parameters)
    {
        Parameters = parameters;
        return Task.FromResult(Token);
    }
}

internal sealed class FakeCategoryRepository : ICategoryRepository
{
    public List<Category> CreatedCategories { get; } = [];
    public List<Category> DeletedCategories { get; } = [];
    public Category? CategoryToFind { get; set; }
    public CategoryDto? CategoryDtoToReturn { get; set; }
    public IEnumerable<CategoryDto> CategoriesToReturn { get; set; } = [];
    public bool IsUsedByAnyTicket { get; set; }
    public bool Exists { get; set; } = true;
    public GetCategoriesQuery? LastGetAllQuery { get; private set; }
    public GetCategoryQuery? LastGetQuery { get; private set; }
    public int? LastFindCategoryId { get; private set; }
    public int? LastCheckedCategoryId { get; private set; }

    public Task CreateAsync(Category category)
    {
        CreatedCategories.Add(category);
        CategoryToFind = category;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Category category)
    {
        DeletedCategories.Add(category);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(int categoryId)
    {
        return Task.FromResult(Exists);
    }

    public Task<bool> ExistsAsync(string name)
    {
        return Task.FromResult(Exists);
    }

    public Task<Category?> FindAsync(int categoryId)
    {
        LastFindCategoryId = categoryId;
        return Task.FromResult(CategoryToFind);
    }

    public Task<IEnumerable<CategoryDto>> GetAllAsync(GetCategoriesQuery query)
    {
        LastGetAllQuery = query;
        return Task.FromResult(CategoriesToReturn);
    }

    public Task<CategoryDto?> GetAsync(GetCategoryQuery query)
    {
        LastGetQuery = query;
        return Task.FromResult(CategoryDtoToReturn);
    }

    public Task<bool> IsUsedByAnyTicketAsync(int categoryId)
    {
        LastCheckedCategoryId = categoryId;
        return Task.FromResult(IsUsedByAnyTicket);
    }
}

internal sealed class FakeTicketRepository : ITicketRepository
{
    public Ticket? TicketToReturn { get; set; }
    public bool AgentOwnsTicket { get; set; } = true;
    public bool CustomerOwnsTicket { get; set; } = true;
    public Ticket? CreatedTicket { get; private set; }
    public TicketSearchQuery? LastAdminSearchQuery { get; private set; }
    public TicketSearchQuery? LastAgentSearchQuery { get; private set; }
    public TicketSearchQuery? LastCustomerSearchQuery { get; private set; }
    public TicketsListingQuery? LastAdminListingQuery { get; private set; }
    public TicketsListingQuery? LastAgentListingQuery { get; private set; }
    public TicketsListingQuery? LastCustomerListingQuery { get; private set; }
    public string? LastAgentId { get; private set; }
    public string? LastCustomerId { get; private set; }
    public string? LastTicketId { get; private set; }
    public IEnumerable<TicketSummaryForAdminDto> AdminSummaries { get; set; } = [];
    public IEnumerable<TicketSummaryForAgentDto> AgentSummaries { get; set; } = [];
    public IEnumerable<TicketSummaryForCustomerDto> CustomerSummaries { get; set; } = [];
    public DetailedTicketForAdminDto? AdminDetails { get; set; }
    public DetailedTicketForAgentDto? AgentDetails { get; set; }
    public DetailedTicketForCustomerDto? CustomerDetails { get; set; }

    public Task CreateAsync(Ticket ticket)
    {
        CreatedTicket = ticket;
        TicketToReturn = ticket;
        return Task.CompletedTask;
    }

    public Task<bool> DoesCustomerOwnTicket(string ticketId, string customerId)
    {
        LastTicketId = ticketId;
        LastCustomerId = customerId;
        return Task.FromResult(CustomerOwnsTicket);
    }

    public Task<bool> DoesAgentOwnTicket(string ticketId, string agentId)
    {
        LastTicketId = ticketId;
        LastAgentId = agentId;
        return Task.FromResult(AgentOwnsTicket);
    }

    public Task<bool> ExistsAsync(string id)
    {
        return Task.FromResult(TicketToReturn?.Id == id);
    }

    public Task<IEnumerable<TicketSummaryForAdminDto>> GetAllForAdminAsync(TicketsListingQuery query)
    {
        LastAdminListingQuery = query;
        return Task.FromResult(AdminSummaries);
    }

    public Task<IEnumerable<TicketSummaryForAgentDto>> GetAllForAgentAsync(string agentId, TicketsListingQuery query)
    {
        LastAgentId = agentId;
        LastAgentListingQuery = query;
        return Task.FromResult(AgentSummaries);
    }

    public Task<IEnumerable<TicketSummaryForCustomerDto>> GetAllForCustomerAsync(string customerId, TicketsListingQuery query)
    {
        LastCustomerId = customerId;
        LastCustomerListingQuery = query;
        return Task.FromResult(CustomerSummaries);
    }

    public Task<Ticket?> GetByIdAsync(string id)
    {
        LastTicketId = id;
        return Task.FromResult(TicketToReturn);
    }

    public Task<Ticket?> GetByIdAndCustomerIdAsync(string ticketId, string customerId)
    {
        LastTicketId = ticketId;
        LastCustomerId = customerId;
        return Task.FromResult(TicketToReturn);
    }

    public Task<Ticket?> GetByIdAndAgentIdAsync(string ticketId, string agentId)
    {
        LastTicketId = ticketId;
        LastAgentId = agentId;
        return Task.FromResult(TicketToReturn);
    }

    public Task<DetailedTicketForAdminDto?> GetDetailsForAdminAsync(TicketSearchQuery query)
    {
        LastAdminSearchQuery = query;
        return Task.FromResult(AdminDetails);
    }

    public Task<DetailedTicketForAgentDto?> GetDetailsForAgentAsync(TicketSearchQuery query, string agentId)
    {
        LastAgentId = agentId;
        LastAgentSearchQuery = query;
        return Task.FromResult(AgentDetails);
    }

    public Task<DetailedTicketForCustomerDto?> GetDetailsForCustomerAsync(TicketSearchQuery query, string customerId)
    {
        LastCustomerId = customerId;
        LastCustomerSearchQuery = query;
        return Task.FromResult(CustomerDetails);
    }
}

internal sealed class FakeUserRepository : IUserRepository
{
    public List<CreateUserDto> CreatedUsers { get; } = [];
    public List<(string UserId, bool IsActive)> ActivationChanges { get; } = [];
    public IEnumerable<UserSummaryDto> UsersToReturn { get; set; } = [];
    public DetailedUserDto? UserById { get; set; }
    public DetailedUserDto? UserByUsername { get; set; }
    public bool Exists { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public string? LastUserId { get; private set; }
    public string? LastUsername { get; private set; }
    public GetUsersQuery? LastGetUsersQuery { get; private set; }

    public Task ChangeActivationAsync(string userId, bool isActive)
    {
        ActivationChanges.Add((userId, isActive));
        LastUserId = userId;
        return Task.CompletedTask;
    }

    public Task CreateUserAsync(CreateUserDto dto)
    {
        CreatedUsers.Add(dto);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<UserSummaryDto>> GetAllAsync(GetUsersQuery query)
    {
        LastGetUsersQuery = query;
        return Task.FromResult(UsersToReturn);
    }

    public Task<DetailedUserDto?> GetByUserIdAsync(string userId)
    {
        LastUserId = userId;
        return Task.FromResult(UserById);
    }

    public Task<DetailedUserDto?> GetByUsernameAsync(string username)
    {
        LastUsername = username;
        return Task.FromResult(UserByUsername);
    }

    public Task<bool> ExistsAsync(string userId)
    {
        LastUserId = userId;
        return Task.FromResult(Exists);
    }

    public Task<bool> IsActiveAsync(string userId)
    {
        LastUserId = userId;
        return Task.FromResult(IsActive);
    }
}
