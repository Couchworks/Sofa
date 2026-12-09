namespace Sofa.Contracts.Notices;

public sealed record UsageFigures(
    int Runs,
    int RunsWithoutFigures,
    long DurationMs,
    long InputTokens,
    long OutputTokens,
    long CacheReadTokens,
    long CacheWrittenTokens,
    decimal Cost,
    int Screenshots,
    int PreviewsOpened,
    int RunsWithoutPrice = 0);
