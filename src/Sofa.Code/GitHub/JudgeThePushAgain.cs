namespace Sofa.Code.GitHub;

public sealed record JudgeThePushAgain(Guid WorkspaceId, Guid ConnectionId, Pushed Pushed, int Asked);
