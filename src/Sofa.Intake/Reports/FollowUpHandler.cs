using Sofa.Contracts.Intake;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;

namespace Sofa.Intake.Reports;

public static class FollowUpHandler
{
    public static async Task<FollowUpAnswer?> Handle(
        FileFollowUp followUp,
        IntakeDb db,
        IRequestReporter reporter,
        SofaAddress sofa,
        TimeProvider time,
        ILogger<FileFollowUp> logger,
        CancellationToken cancellation)
    {
        if (await db.FollowUpIssues.FindAsync([followUp.WorkItemId, followUp.Finding], cancellation) is { } filedBefore)
        {
            return new FollowUpAnswer(followUp.WorkspaceId, followUp.WorkItemId, followUp.Finding, filedBefore.Url);
        }

        if (await db.Requests.FindAsync([followUp.RequestId], cancellation) is not { } request)
        {
            logger.LogWarning("Filed no follow-up of {Key}'s Finding {Finding}: Intake has no Request {RequestId}",
                followUp.WorkItemKey, followUp.Finding, followUp.RequestId);
            return null;
        }

        var body = CommentBodies.FollowUp(followUp.Body, request.Url, followUp.WorkItemKey, sofa.OfWorkItem(request.ProjectKey, followUp.WorkItemKey));
        var filed = await reporter.FileAsync(request.ConnectionId, request.Repository, followUp.Title, body, cancellation);
        db.FollowUpIssues.Add(new FollowUpIssue
        {
            WorkItemId = followUp.WorkItemId,
            Finding = followUp.Finding,
            RequestId = request.Id,
            Repository = request.Repository,
            Number = filed.Number,
            Url = filed.Url,
            FiledAt = time.GetUtcNow(),
        });
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Filed {Key}'s Finding {Finding} as a follow-up, {Repository}#{Number}",
            followUp.WorkItemKey, followUp.Finding, request.Repository, filed.Number);
        return new FollowUpAnswer(followUp.WorkspaceId, followUp.WorkItemId, followUp.Finding, filed.Url);
    }
}
