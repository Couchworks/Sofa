namespace Sofa.Execution.Workers;

public sealed record WorkerContainerSpec(
    string Name,
    string Image,
    WorkerVolume? Volume,
    IReadOnlyDictionary<string, string> Environment,
    IReadOnlyList<string> Command,
    IReadOnlyDictionary<string, string> Labels,
    WorkerNetwork Network,
    string? User = null);
