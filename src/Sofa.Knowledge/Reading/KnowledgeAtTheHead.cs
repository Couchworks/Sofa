using Microsoft.EntityFrameworkCore;
using Sofa.Knowledge.Bindings;
using Sofa.Knowledge.Data;
using Sofa.Knowledge.GitHub;

namespace Sofa.Knowledge.Reading;

public sealed class KnowledgeAtTheHead(KnowledgeDb db, GitHubContents gitHub, TimeProvider time, ILogger<KnowledgeAtTheHead> logger)
{
    public async Task<(KeptBinding? Binding, HeadRead? Read)> ReadAsync(Guid workspaceId, Guid projectId, CancellationToken cancellation)
    {
        var binding = await db.Bindings.AsNoTracking()
            .SingleOrDefaultAsync(b => b.ProjectId == projectId && b.WorkspaceId == workspaceId, cancellation);
        if (binding is not { Keeps: true })
        {
            return (binding, null);
        }

        var read = await db.Reads.FindAsync([projectId], cancellation);
        if (ReadRules.IsCurrent(read, binding))
        {
            return (binding, read);
        }

        var known = read is not null && ReadRules.ReadsTheSameFiles(read, binding) ? read.Commit : null;
        var onGitHub = await gitHub.ReadAsync(binding, known, cancellation);
        if (read is null)
        {
            read = new HeadRead
            {
                ProjectId = projectId, Repository = binding.Repository, DecisionsFolder = binding.DecisionsFolder,
                GlossaryFile = binding.GlossaryFile, Commit = onGitHub.Commit,
            };
            db.Reads.Add(read);
        }

        Keep(read, binding, onGitHub);
        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException)
        {
            logger.LogInformation("Another read of Project {Key}'s Knowledge was kept first", binding.ProjectKey);
        }

        logger.LogInformation("Project {Key}'s Knowledge in {Repository} is read at {Commit}: {Decisions} decisions and {Glossary}",
            binding.ProjectKey, binding.Repository, read.Commit, read.Decisions.Count, read.Glossary is null ? "no glossary" : "its glossary");
        return (binding, read);
    }

    private void Keep(HeadRead read, KeptBinding binding, KnowledgeOnGitHub onGitHub)
    {
        read.Repository = binding.Repository;
        read.DecisionsFolder = binding.DecisionsFolder;
        read.GlossaryFile = binding.GlossaryFile;
        read.Commit = onGitHub.Commit;
        read.ReadAtPush = binding.PushesSeen;
        read.ReadAt = time.GetUtcNow();
        if (onGitHub.Read)
        {
            read.Glossary = onGitHub.Glossary;
            read.Decisions = [.. onGitHub.Decisions];
        }
    }
}
