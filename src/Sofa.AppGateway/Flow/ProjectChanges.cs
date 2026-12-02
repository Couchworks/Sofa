using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.AppGateway.Flow;

public static class ProjectChanges
{
    public static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> ChangeAsync(
        object command, Guid workspaceId, string key, FlowClient flow, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<FlowAnswer>(command, cancellation, FlowClient.AnswersWithin);
        if (Refused(answer) is { } refused)
        {
            return refused;
        }

        return TypedResults.Ok((await flow.ProjectAsync(workspaceId, key, cancellation))!);
    }

    public static ProblemHttpResult? Refused(FlowAnswer answer) =>
        answer.Refusal switch
        {
            null => null,
            FlowRefusal.NotFound => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: answer.Problem),
            FlowRefusal.Taken => TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: answer.Problem),
            _ => TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: answer.Problem),
        };
}
