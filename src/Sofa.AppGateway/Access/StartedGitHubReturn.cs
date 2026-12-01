using Sofa.Contracts.Connections;

namespace Sofa.AppGateway.Access;

public sealed record StartedGitHubReturn(GitHubReturn Return)
{
    public static ValueTask<StartedGitHubReturn?> BindAsync(HttpContext context) =>
        ValueTask.FromResult(context.Features.Get<StartedGitHubReturn>());
}
