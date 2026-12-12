namespace SupportTicket.Application.Abstractions;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync();
}
