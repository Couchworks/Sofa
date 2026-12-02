using Wolverine;

namespace Sofa.Flow.Data;

public abstract class FlowWorkOnStart(IServiceScopeFactory scopes) : BackgroundService
{
    protected sealed override async Task ExecuteAsync(CancellationToken stopping)
    {
        await using var scope = scopes.CreateAsyncScope();
        await WorkAsync(scope.ServiceProvider.GetRequiredService<FlowDb>(), scope.ServiceProvider.GetRequiredService<IMessageBus>(), stopping);
    }

    protected abstract Task WorkAsync(FlowDb db, IMessageBus bus, CancellationToken stopping);
}
