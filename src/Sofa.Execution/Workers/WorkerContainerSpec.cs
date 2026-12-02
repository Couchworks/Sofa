namespace Sofa.Execution.Workers;

public sealed record WorkerContainerSpec(
    string Name,
    string Image,
    WorkerVolume? Volume,
    IReadOnlyDictionary<string, string> Environment,
    IReadOnlyList<string> Command,
    IReadOnlyDictionary<string, string> Labels,
    WorkerNetwork Network);

public sealed record WorkerVolume(string Name, string MountedAt);

public sealed record WorkerExit(int ExitCode, string LastErrors);

public sealed record OutputInside(int ExitCode, byte[] Output, bool CutShort);
