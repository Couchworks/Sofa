using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.Contracts.Identity;
using Wolverine;

namespace Sofa.AppGateway.Identity;

public static class WorkspaceUserEndpoints
{
    public static RouteGroupBuilder MapWorkspaceUsers(this RouteGroupBuilder workspace)
    {
        workspace.MapPost("/users", AddByGitHubLogin)
            .WithName("AddUserByGitHubLogin")
            .WithSummary("Adds someone to the Workspace by their GitHub login; they sign in with GitHub to join.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return workspace;
    }

    private static async Task<Results<Created<UserAdded>, ProblemHttpResult>> AddByGitHubLogin(
        NewUser added, SignedInAdmin admin, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<UserAnswer>(
            new AddUserByGitHubLogin(admin.WorkspaceId, added.GitHubLogin ?? ""), cancellation, IdentityAnswers.Within);
        return answer.Added is { } user
            ? TypedResults.Created((string?)null, user)
            : IdentityAnswers.ProblemOf(answer.Refusal, answer.Problem);
    }
}
