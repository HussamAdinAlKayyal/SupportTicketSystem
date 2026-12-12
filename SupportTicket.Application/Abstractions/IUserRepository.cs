using SupportTicket.Application.Commands;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Queries;

namespace SupportTicket.Application.Abstractions;

public interface IUserRepository
{
    Task ChangeActivationAsync(string userId, bool isActive);
    Task CreateUserAsync(CreateUserDto dto);
    Task<IEnumerable<UserSummaryDto>> GetAllAsync(GetUsersQuery query);
    Task<DetailedUserDto?> GetByUserIdAsync(string userId);
    Task<DetailedUserDto?> GetByUsernameAsync(string username);
    Task<bool> ExistsAsync(string userId);
    Task<bool> IsActiveAsync(string userId);
}
