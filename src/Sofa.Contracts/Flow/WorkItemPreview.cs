namespace Sofa.Contracts.Flow;

public sealed record WorkItemPreview(PreviewState State, string Commit, string? Address, string? Description, string? LogUrl);
