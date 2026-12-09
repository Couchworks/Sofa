using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.AppGateway.Execution;

public static class LevelMappingAdminEndpoints
{
    public static RouteGroupBuilder MapLevelMappingForAdmins(this RouteGroupBuilder workspace)
    {
        workspace.MapPut("/level-mapping/{vendor}/{level}", MapLevel)
            .WithName("MapLevel")
            .WithSummary("Maps a Level of a vendor to a model and a reasoning effort, or the model's own when none; Runs started afterwards take it.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        return workspace;
    }

    private static async Task<Results<Ok<List<MappedModel>>, ProblemHttpResult>> MapLevel(
        Vendor vendor, Level level, LevelModel model, SignedInAdmin admin, ExecutionClient execution, IMessageBus bus, CancellationToken cancellation)
    {
        var answer = await bus.InvokeAsync<MapLevelAnswer>(
            new MapLevel(admin.WorkspaceId, vendor, level, model.Model?.Trim() ?? "", model.ReasoningEffort), cancellation, ExecutionClient.AnswersWithin);
        return answer.Problem is { } problem
            ? TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, title: problem)
            : TypedResults.Ok(await execution.MappingOf(admin.WorkspaceId, cancellation));
    }
}
