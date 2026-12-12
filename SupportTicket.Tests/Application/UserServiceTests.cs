using SupportTicket.Application.Commands;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;
using SupportTicket.Application.Services;

namespace SupportTicket.Tests.Application;

public class UserServiceTests
{
    [Fact]
    public async Task CreateAgentAsync_ValidCommand_CreatesUserWithAgentRole()
    {
        var repository = new FakeUserRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new UserService(unitOfWork, repository);
        var command = CreateUserCommand();

        await service.CreateAgentAsync(command);

        CreateUserDto dto = Assert.Single(repository.CreatedUsers);
        Assert.Equal(command.FirstName, dto.FirstName);
        Assert.Equal(command.LastName, dto.LastName);
        Assert.Equal(command.Username, dto.Username);
        Assert.Equal(command.Email, dto.Email);
        Assert.Equal(command.Password, dto.Password);
        Assert.Equal(Roles.SupportAgent, dto.Role);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateAdminAsync_ValidCommand_CreatesUserWithAdministratorRole()
    {
        var repository = new FakeUserRepository();
        var unitOfWork = new FakeUnitOfWork();
        var service = new UserService(unitOfWork, repository);

        await service.CreateAdminAsync(CreateUserCommand());

        Assert.Equal(Roles.Adminstrator, Assert.Single(repository.CreatedUsers).Role);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task ExistsAsync_UserIdProvided_ReturnsRepositoryResult()
    {
        var repository = new FakeUserRepository { Exists = true };
        var service = new UserService(new FakeUnitOfWork(), repository);

        bool result = await service.ExistsAsync("user-1");

        Assert.True(result);
        Assert.Equal("user-1", repository.LastUserId);
    }

    [Fact]
    public async Task GetAllAsync_QueryProvided_DelegatesToRepository()
    {
        var repository = new FakeUserRepository();
        var expected = new[] { new UserSummaryDto("Alex Customer", "alex", Roles.Customer, true) };
        repository.UsersToReturn = expected;
        var service = new UserService(new FakeUnitOfWork(), repository);
        var query = new GetUsersQuery(3);

        IEnumerable<UserSummaryDto> result = await service.GetAllAsync(query);

        Assert.Same(expected, result);
        Assert.Equal(query, repository.LastGetUsersQuery);
    }

    [Fact]
    public async Task GetAsync_UserIdProvided_ReturnsUserById()
    {
        var expected = CreateDetailedUserDto();
        var repository = new FakeUserRepository { UserById = expected };
        var service = new UserService(new FakeUnitOfWork(), repository);

        DetailedUserDto? result = await service.GetAsync(new GetUserQuery("user-1", null));

        Assert.Same(expected, result);
        Assert.Equal("user-1", repository.LastUserId);
    }

    [Fact]
    public async Task GetAsync_UsernameProvided_ReturnsUserByUsername()
    {
        var expected = CreateDetailedUserDto();
        var repository = new FakeUserRepository { UserByUsername = expected };
        var service = new UserService(new FakeUnitOfWork(), repository);

        DetailedUserDto? result = await service.GetAsync(new GetUserQuery(null, "alex"));

        Assert.Same(expected, result);
        Assert.Equal("alex", repository.LastUsername);
    }

    [Fact]
    public async Task GetAsync_NoLookupKeyProvided_ThrowsNotImplementedException()
    {
        var service = new UserService(new FakeUnitOfWork(), new FakeUserRepository());

        await Assert.ThrowsAsync<NotImplementedException>(
            () => service.GetAsync(new GetUserQuery(null, null)));
    }

    [Fact]
    public async Task InactiveAsync_ExistingUser_DeactivatesAndSavesChanges()
    {
        var repository = new FakeUserRepository { Exists = true };
        var unitOfWork = new FakeUnitOfWork();
        var service = new UserService(unitOfWork, repository);

        await service.InactiveAsync("user-1");

        Assert.Equal([("user-1", false)], repository.ActivationChanges);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task InactiveAsync_MissingUser_ThrowsAndDoesNotSave()
    {
        var repository = new FakeUserRepository { Exists = false };
        var unitOfWork = new FakeUnitOfWork();
        var service = new UserService(unitOfWork, repository);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.InactiveAsync("missing"));

        Assert.Empty(repository.ActivationChanges);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task IsActiveAsync_UserIdProvided_ReturnsRepositoryResult()
    {
        var repository = new FakeUserRepository { IsActive = false };
        var service = new UserService(new FakeUnitOfWork(), repository);

        bool result = await service.IsActiveAsync("user-1");

        Assert.False(result);
        Assert.Equal("user-1", repository.LastUserId);
    }

    [Fact]
    public async Task ReactiveAsync_ExistingUser_ReactivatesAndSavesChanges()
    {
        var repository = new FakeUserRepository { Exists = true };
        var unitOfWork = new FakeUnitOfWork();
        var service = new UserService(unitOfWork, repository);

        await service.ReactiveAsync("user-1");

        Assert.Equal([("user-1", true)], repository.ActivationChanges);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task ReactiveAsync_MissingUser_ThrowsAndDoesNotSave()
    {
        var repository = new FakeUserRepository { Exists = false };
        var unitOfWork = new FakeUnitOfWork();
        var service = new UserService(unitOfWork, repository);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => service.ReactiveAsync("missing"));

        Assert.Empty(repository.ActivationChanges);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    private static CreateUserCommand CreateUserCommand()
    {
        return new CreateUserCommand("Alex", "Customer", "alex", "alex@example.com", "password");
    }

    private static DetailedUserDto CreateDetailedUserDto()
    {
        return new DetailedUserDto(
            "user-1",
            "Alex Customer",
            "alex",
            DateTime.UtcNow,
            "alex@example.com",
            Roles.Customer,
            true);
    }
}
