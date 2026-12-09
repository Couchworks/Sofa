using Sofa.Contracts.Execution;
using Sofa.Execution.Data;

namespace Sofa.Execution.Levels;

public static class LevelMappingHandler
{
    public static async Task<MapLevelAnswer> Handle(
        MapLevel command, ExecutionDb db, TimeProvider time, ILogger<MapLevel> logger, CancellationToken cancellation)
    {
        if (LevelMapping.ProblemWith(command) is { } problem)
        {
            return new MapLevelAnswer(problem);
        }

        var mapped = await db.MappedLevels.FindAsync([command.WorkspaceId, command.Vendor, command.Level], cancellation);
        if (mapped is null)
        {
            mapped = new MappedLevel { WorkspaceId = command.WorkspaceId, Vendor = command.Vendor, Level = command.Level, Model = command.Model };
            db.MappedLevels.Add(mapped);
        }

        mapped.Model = command.Model;
        mapped.ReasoningEffort = command.ReasoningEffort;
        mapped.ChangedAt = time.GetUtcNow();
        logger.LogInformation("Workspace {WorkspaceId} maps {Vendor}'s {Level} to {Model} at {Effort} effort",
            command.WorkspaceId, command.Vendor, command.Level, command.Model, command.ReasoningEffort?.ToString() ?? "the model's own");
        return MapLevelAnswer.Done;
    }
}
