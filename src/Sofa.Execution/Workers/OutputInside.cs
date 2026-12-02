namespace Sofa.Execution.Workers;

public sealed record OutputInside(int ExitCode, byte[] Output, bool CutShort);
