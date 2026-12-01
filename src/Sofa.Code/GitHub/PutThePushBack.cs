namespace Sofa.Code.GitHub;

public sealed record PutThePushBack(
    Guid WorkspaceId,
    Guid ProjectId,
    Guid ConnectionId,
    Pushed Pushed,
    Guid UndoingId,
    IReadOnlyList<Guid> RunsThatCouldHavePushed,
    string Why);
