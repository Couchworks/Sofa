namespace Sofa.Contracts.Execution;

public sealed record RunnerOwner(RunnerOwnerKind Kind, Guid Id)
{
    public static RunnerOwner User(Guid userId) => new(RunnerOwnerKind.User, userId);

    public static RunnerOwner Team(Guid teamId) => new(RunnerOwnerKind.Team, teamId);

    public string? WhyTheyMayNotChange(Guid userId, bool isAdmin) =>
        Kind switch
        {
            RunnerOwnerKind.User when Id != userId => "Only its own User changes a personal Runner.",
            RunnerOwnerKind.Team when !isAdmin => "Only an Admin changes a team Runner.",
            _ => null,
        };
}
