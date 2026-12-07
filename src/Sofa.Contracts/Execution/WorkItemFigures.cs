namespace Sofa.Contracts.Execution;

public sealed record WorkItemFigures(int Runs, int RunsWithoutFigures, RunFigures? Total);
