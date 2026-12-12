using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Commands;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;

namespace SupportTicket.Application.Services;

public class UserService(
    IUnitOfWork unitOfWork,
    IUserRepository userRepository)
{
    private readonly IUnitOfWork unitOfWork = unitOfWork;

    private readonly IUserRepository userRepository = userRepository;
    
    private async Task ChangeActivationAsync(string id, bool isActive)
    {
        if (!await userRepository.ExistsAsync(id))
        {
            throw new EntityNotFoundException("user", "id", id);
        }
        await userRepository.ChangeActivationAsync(id, isActive);
        await unitOfWork.SaveChangesAsync();
    }

    public async Task CreateAgentAsync(CreateUserCommand command)
    {
        await CreateUserAsync(command, Roles.SupportAgent);
    }

    public async Task CreateAdminAsync(CreateUserCommand command)
    {
        await CreateUserAsync(command, Roles.Adminstrator);
    }

    private async Task CreateUserAsync(CreateUserCommand command, string role)
    {
        await userRepository.CreateUserAsync(command.ToCreateUserDto(role));
    }

    public Task<bool> ExistsAsync(string id)
    {
        return userRepository.ExistsAsync(id);
    }

    public Task<IEnumerable<UserSummaryDto>> GetAllAsync(GetUsersQuery query)
    {
        return userRepository.GetAllAsync(query);
    }

    public Task<DetailedUserDto?> GetAsync(GetUserQuery query)
    {
        if (query.UserId is not null)
            return userRepository.GetByUserIdAsync(query.UserId);
        if (query.Username is not null)
            return userRepository.GetByUsernameAsync(query.Username);
        throw new NotImplementedException();
    }
    
    public async Task InactiveAsync(string id)
    {
        await ChangeActivationAsync(id, false);
    }

    public Task<bool> IsActiveAsync(string id)
    {
        return userRepository.IsActiveAsync(id);
    }
    
    public async Task ReactiveAsync(string id)
    {
        await ChangeActivationAsync(id, true);
    }
}
