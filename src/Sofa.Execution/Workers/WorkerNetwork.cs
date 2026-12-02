namespace Sofa.Execution.Workers;

public sealed record WorkerNetwork(string Name, IReadOnlyDictionary<string, string> HostsAt);
