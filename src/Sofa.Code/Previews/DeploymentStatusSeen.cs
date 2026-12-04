namespace Sofa.Code.Previews;

public sealed record DeploymentStatusSeen(
    string Repository,
    string Environment,
    string Commit,
    long StatusId,
    string State,
    string? Address,
    string? LogUrl,
    string? Description,
    DateTimeOffset At)
{
    public static DeploymentStatusSeen Of(
        string repository, string environment, string commit, long statusId, string state,
        string? environmentUrl, string? logUrl, string? targetUrl, string? description, DateTimeOffset? at) =>
        new(repository, environment, commit, statusId, state, Given(environmentUrl), Given(logUrl) ?? Given(targetUrl), Given(description),
            at ?? DateTimeOffset.UnixEpoch);

    private static string? Given(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
