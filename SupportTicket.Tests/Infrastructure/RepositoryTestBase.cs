using Microsoft.Extensions.DependencyInjection;
using SupportTicket.Infrastructure.Persistence;

namespace SupportTicket.Tests.Infrastructure;

public abstract class RepositoryTestBase : IDisposable
{
    private readonly IServiceScope scope;

    protected RepositoryTestBase(InfrastructureTestFixture fixture)
    {
        Fixture = fixture;
        fixture.ResetAsync().GetAwaiter().GetResult();
        scope = fixture.CreateScope();
        Context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    protected InfrastructureTestFixture Fixture { get; }

    protected ApplicationDbContext Context { get; }

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected IServiceProvider Services => scope.ServiceProvider;

    public void Dispose()
    {
        scope.Dispose();
        GC.SuppressFinalize(this);
    }
}
