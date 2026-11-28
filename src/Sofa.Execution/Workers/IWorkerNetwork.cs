namespace Sofa.Execution.Workers;

public sealed record WorkerNetwork(string Name, IReadOnlyDictionary<string, string> HostsAt);

public sealed record WorkerPlacement(WorkerNetwork Network, Uri AgentGateway);

public interface IWorkerNetwork
{
    Task<WorkerPlacement> PlaceAsync(IReadOnlyList<string> registries, CancellationToken cancellation);

    Task LetThroughAsync(string container, IReadOnlyList<string> registries, CancellationToken cancellation);

    Task StopLettingThroughAsync(string container, CancellationToken cancellation);

    Task RemoveAsync(CancellationToken cancellation);
}
