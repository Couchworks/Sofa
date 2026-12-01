using Microsoft.EntityFrameworkCore;
using Sofa.Connections.Persistence;
using Sofa.Contracts.Connections;

namespace Sofa.Connections.GitHub;

public static class GitHubReturns
{
    public const string AlreadyUsed =
        "GitHub came back to Sofa with a return that was already used, or one that has expired. Start again from Sofa.";

    private static readonly string ClaimTheReturn = $$"""
        insert into {{ConnectionsDb.Schema}}.used_github_returns (nonce, expires_at) values ({0}, {1})
        on conflict (nonce) do nothing
        """;

    public static async Task<bool> UseOnce(GitHubReturn started, ConnectionsDb db, TimeProvider time, CancellationToken cancellation)
    {
        var now = time.GetUtcNow();
        if (started.ExpiresAt <= now)
        {
            return false;
        }

        await db.UsedGitHubReturns.Where(used => used.ExpiresAt < now).ExecuteDeleteAsync(cancellation);
        var claimed = await db.Database.ExecuteSqlRawAsync(ClaimTheReturn, [started.Nonce, started.ExpiresAt], cancellation);
        return claimed == 1;
    }
}
