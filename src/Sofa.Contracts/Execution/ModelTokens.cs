namespace Sofa.Contracts.Execution;

public sealed record ModelTokens(string Model, long Input, long Output, long CacheRead, long CacheWritten);
