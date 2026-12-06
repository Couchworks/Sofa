using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Intake;
using Sofa.Contracts.Knowledge;
using Sofa.Flow.Data;

namespace Sofa.Flow.Reports;

public static class PublishReportHandler
{
    public static async Task<PostPublishReport?> Handle(
        KnowledgePublished published, FlowDb db, ILogger<KnowledgePublished> logger, CancellationToken cancellation)
    {
        var requestId = await db.WorkItems.AsNoTracking()
            .Where(w => w.Id == published.WorkItemId && w.WorkspaceId == published.WorkspaceId)
            .Select(w => (Guid?)w.RequestId)
            .SingleOrDefaultAsync(cancellation);
        if (requestId is null)
        {
            logger.LogWarning("Flow has no Work Item {Key} to report its Publish {PublishId} on", published.WorkItemKey, published.PublishId);
            return null;
        }

        return new PostPublishReport(requestId.Value, published.WorkItemKey, published.PullRequestUrl, published.Proposals);
    }
}
