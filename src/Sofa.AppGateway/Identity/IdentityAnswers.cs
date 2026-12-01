using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.Contracts.Identity;

namespace Sofa.AppGateway.Identity;

public static class IdentityAnswers
{
    public static readonly TimeSpan Within = TimeSpan.FromSeconds(30);

    public static ProblemHttpResult ProblemOf(IdentityRefusal? refusal, string? problem) =>
        TypedResults.Problem(title: problem, statusCode: refusal switch
        {
            IdentityRefusal.NotFound => StatusCodes.Status404NotFound,
            IdentityRefusal.Taken => StatusCodes.Status409Conflict,
            IdentityRefusal.GitHubDidNotAnswer => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status400BadRequest,
        });
}
