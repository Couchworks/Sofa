using Sofa.Code.Bindings;
using Sofa.Contracts.Code;

namespace Sofa.Code.Repositories;

public static class RepositoryTokenRules
{
    public static RepositoryTokenAsking Judge(RepositoryTokenAsked asked)
    {
        if (SandboxAccess.For(asked.Sandbox) is not { } access)
        {
            return new RepositoryTokenAsking.Refused(RepositoryTokenRefusal.NotHandedOut,
                $"Code hands out no Repository token for the {asked.Sandbox} Sandbox yet.");
        }

        var alsoPushes = (asked.AlsoPushes ?? []).Where(branch => branch != asked.OwnBranch).Distinct().ToList();
        return (SandboxAccess.ProblemWithTheBranch(asked.OwnBranch) ?? SandboxAccess.ProblemWithTheBranchesBeyondItsOwn(asked.Sandbox, alsoPushes))
            is { } problem
                ? new RepositoryTokenAsking.Refused(RepositoryTokenRefusal.NotHandedOut, problem)
                : new RepositoryTokenAsking.Allowed(access, alsoPushes);
    }

    public static RepositoryTokenAsking.Refused? RefusalIssuing(RepositoryGrant? granted, CodeBinding? binding) =>
        granted is { RunEndedAt: not null }
            ? new(RepositoryTokenRefusal.RunEnded, "The Run has ended, so Code hands it no Repository token.")
            : binding is null || binding.Removed || binding.Repositories.Count == 0
                ? new(RepositoryTokenRefusal.NoRepositories, "Code knows no Repositories of the Run's Project.")
                : null;

    public static RepositoryGrant Grant(
        Guid runId,
        RepositoryTokenAsked asked,
        RepositoryTokenAsking.Allowed allowed,
        RepositoryGrant? granted,
        CodeBinding binding,
        DateTimeOffset now,
        DateTimeOffset expiresAt)
    {
        if (granted is not null)
        {
            granted.ExpiresAt = expiresAt;
            return granted;
        }

        return new RepositoryGrant
        {
            RunId = runId,
            WorkspaceId = asked.WorkspaceId,
            ProjectId = asked.ProjectId,
            Repositories = [.. binding.Repositories],
            Access = allowed.Access.Access,
            OwnBranch = asked.OwnBranch,
            AlsoPushes = [.. allowed.AlsoPushes],
            IssuedAt = now,
            ExpiresAt = expiresAt,
        };
    }

    public static RepositoryToken TokenOf(RepositoryGrant grant, IReadOnlyList<string> repositories, AccessForASandbox access, string token)
    {
        var pushesTo = access.Access == RepositoryAccess.PushItsOwnBranch ? grant.OwnBranch : null;
        IReadOnlyList<string> alsoPushesTo = pushesTo is null ? [] : grant.AlsoPushes;
        return new RepositoryToken(token, grant.ExpiresAt, repositories, access.Access, pushesTo,
            access.ChecksOutItsBranch ? grant.OwnBranch : null, alsoPushesTo.Count > 0 ? alsoPushesTo : null);
    }
}
