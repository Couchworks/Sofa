namespace Sofa.Contracts.Identity;

public sealed record GitHubLinkAnswer(GitHubLinkStarted? Started, IdentityRefusal? Refusal, string? Problem)
{
    public static GitHubLinkAnswer Done(GitHubLinkStarted started) => new(started, null, null);

    public static GitHubLinkAnswer Refused(IdentityRefusal refusal, string problem) => new(null, refusal, problem);
}
