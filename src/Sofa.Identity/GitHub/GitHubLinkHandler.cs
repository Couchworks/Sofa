using Sofa.Contracts.Identity;
using Sofa.Identity.Data;

namespace Sofa.Identity.GitHub;

public static class GitHubLinkHandler
{
    public static async Task<GitHubLinkAnswer> Handle(
        StartGitHubLink command, IdentityDb db, GitHubAuthorizations authorizations, CancellationToken cancellation)
    {
        var user = await db.Users.FindAsync([command.UserId], cancellation);
        if (user is null)
        {
            return GitHubLinkAnswer.Refused(IdentityRefusal.NotFound, "No such User.");
        }

        if (user.GitHubLogin is { } login && user.GitHubAccountId is not null)
        {
            return GitHubLinkAnswer.Refused(IdentityRefusal.Taken, $"Your GitHub account {login} is already linked.");
        }

        var started = await authorizations.StartAsync(command.UserId, returnUrl: null, cancellation);
        return started is null
            ? GitHubLinkAnswer.Refused(IdentityRefusal.Taken, "Sofa's GitHub App hasn't been created yet.")
            : GitHubLinkAnswer.Done(new GitHubLinkStarted(started.AuthorizeUrl, started.State));
    }
}
