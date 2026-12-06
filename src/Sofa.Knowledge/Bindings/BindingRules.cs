using Sofa.Contracts.Flow;

namespace Sofa.Knowledge.Bindings;

public static class BindingRules
{
    public static bool IsNewerThanKept(KeptBinding? kept, ProjectBound bound) => kept is null || bound.Version > kept.Version;

    public static KeptBinding Keep(KeptBinding? kept, ProjectBound bound)
    {
        var binding = kept ?? new KeptBinding { ProjectId = bound.ProjectId, WorkspaceId = bound.WorkspaceId, ProjectKey = bound.Key };
        binding.Version = bound.Version;
        binding.Keeps = bound.Knowledge is not null;
        if (bound.Knowledge is { } knowledge)
        {
            binding.ConnectionId = knowledge.ConnectionId;
            binding.Repository = knowledge.Repository;
            binding.DecisionsFolder = knowledge.DecisionsFolder;
            binding.GlossaryFile = knowledge.GlossaryFile;
        }

        return binding;
    }

    public static bool IsPushedBy(KeptBinding binding, Guid workspaceId, Guid connectionId, string repository) =>
        binding.Keeps
        && binding.WorkspaceId == workspaceId
        && binding.ConnectionId == connectionId
        && binding.Repository.Equals(repository, StringComparison.OrdinalIgnoreCase);
}
