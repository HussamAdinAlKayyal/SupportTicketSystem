using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SupportTicket.Application.Abstractions;
using SupportTicket.Application.Dtos;
using SupportTicket.Application.Exceptions;
using SupportTicket.Application.Queries;
using SupportTicket.Infrastructure.Extensions;
using SupportTicket.Infrastructure.Persistence.Identity;

namespace SupportTicket.Infrastructure.Repositories;

public class UserRepository(
    UserManager<ApplicationUser> userManager) : IUserRepository
{
    private const int PageSize = 10;

    private readonly UserManager<ApplicationUser> userManager = userManager;

    public async Task ChangeActivationAsync(string userId, bool isActive)
    {
        ApplicationUser user = (await userManager.FindByIdAsync(userId))!;
        user.IsActive = isActive;
    }

    public async Task CreateUserAsync(CreateUserDto dto)
    {
        ApplicationUser user = new(dto.FirstName, dto.LastName, dto.Username, dto.Email);
        IdentityResult result = await userManager.CreateAsync(user, dto.Password);
        result.ThrowIfDoesNotSucceed();
        result = await userManager.AddToRoleAsync(user, dto.Role);
        result.ThrowIfDoesNotSucceed();
    }

    public Task<bool> ExistsAsync(string userId)
    {
        return userManager.Users.AnyAsync(u => u.Id == userId);
    }

    public async Task<IEnumerable<UserSummaryDto>> GetAllAsync(GetUsersQuery query)
    {
        List<ApplicationUser> users = await userManager.Users
            .Skip(PageSize * Math.Max(query.PageNumber - 1, 0))
            .Take(PageSize)
            .ToListAsync();

        List<UserSummaryDto> result = [];
        foreach (ApplicationUser user in users)
        {
            IList<string> roles = await userManager.GetRolesAsync(user);
            result.Add(new(
                user.FirstName + " " + user.LastName,
                user.UserName,
                roles[0],
                user.IsActive));
        }
        return result;
    }

    public async Task<DetailedUserDto?> GetByUserIdAsync(string userId)
    {
        ApplicationUser? user = await userManager.Users.FirstOrDefaultAsync(u => u.Id == userId);
        return await ToDetailedUserDtoAsync(user);
    }

    public async Task<DetailedUserDto?> GetByUsernameAsync(string username)
    {
        ApplicationUser? user = await userManager.Users.FirstOrDefaultAsync(u => u.UserName == username);
        return await ToDetailedUserDtoAsync(user);
    }

    private async Task<DetailedUserDto?> ToDetailedUserDtoAsync(ApplicationUser? user)
    {
        if (user is null)
        {
            return null;
        }
        IList<string> roles = await userManager.GetRolesAsync(user);
        return new(
            user.Id,
            user.FirstName + " " + user.LastName,
            user.UserName,
            user.RegisteredAt,
            user.Email,
            roles[0],
            user.IsActive);
    }

    public async Task<bool> IsActiveAsync(string userId)
    {
        IQueryable<bool> query = userManager.Users.Where(u => u.Id == userId).Select(u => u.IsActive);
        if (!await query.AnyAsync())
        {
            throw new EntityNotFoundException("user", "id", userId);
        }
        return await query.FirstAsync();
    }
}
