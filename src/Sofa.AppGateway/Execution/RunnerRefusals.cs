using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.Contracts.Execution;

namespace Sofa.AppGateway.Execution;

public static class RunnerRefusals
{
    public static ProblemHttpResult? ProblemOf(RunnerAnswer answer) =>
        answer.Refusal switch
        {
            null => null,
            RunnerRefusal.NotFound => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: answer.Problem),
            RunnerRefusal.NotTheirs => TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden, title: answer.Problem),
            _ => TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: answer.Problem),
        };
}
