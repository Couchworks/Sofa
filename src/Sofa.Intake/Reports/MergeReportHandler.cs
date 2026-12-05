using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;

namespace Sofa.Intake.Reports;

public static class MergeReportHandler
{
    public static async Task Handle(
        PostMergeReport report,
        IntakeDb db,
        GitHubIssues reporter,
        SofaAddress sofa,
        IdentityUsers identity,
        ILogger<PostMergeReport> logger,
        CancellationToken cancellation)
    {
        if (await db.Requests.FindAsync([report.RequestId], cancellation) is not { } request)
        {
            logger.LogWarning("Posted no merge Report for {Key}: Intake has no Request {RequestId}", report.WorkItemKey, report.RequestId);
            return;
        }

        var acceptedBy = report.Standing == ValidationStanding.Accepted
            ? await identity.NamedAsync(report.AcceptedByUserId, report.AcceptedByGitHubLogin, cancellation)
            : null;
        var body = CommentBodies.MergeReport(report.WorkItemKey, report.PullRequestUrl, report.Standing, acceptedBy, sofa.OfWorkItem(report.WorkItemKey));
        if (report.OfAFollowUp)
        {
            await reporter.PostAsync(request.Issue, body, cancellation);
            logger.LogInformation("Posted {Key}'s merge Report on {Repository}#{Number}", report.WorkItemKey, request.Repository, request.Number);
            return;
        }

        if (request.MergeReportCommentId is { } commentId && await reporter.UpdateAsync(new CommentRef(request.Issue, commentId), body, cancellation))
        {
            logger.LogInformation("Updated {Key}'s merge Report on {Repository}#{Number}", report.WorkItemKey, request.Repository, request.Number);
            return;
        }

        request.MergeReportCommentId = (await reporter.PostAsync(request.Issue, body, cancellation)).CommentId;
        logger.LogInformation("Posted {Key}'s merge Report on {Repository}#{Number}", report.WorkItemKey, request.Repository, request.Number);
    }
}
