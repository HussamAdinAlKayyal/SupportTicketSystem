using SupportTicket.Application.Abstractions;
using SupportTicket.Infrastructure.Persistence;

namespace SupportTicket.Infrastructure;

public class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync()
    {
        return context.SaveChangesAsync();
    }
}
