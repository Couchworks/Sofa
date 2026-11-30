using Sofa.Contracts.Intake;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;

namespace Sofa.Intake.Reports;

public static class IntegratedReportHandler
{
    public static async Task Handle(
        PostIntegratedReport report,
        IntakeDb db,
        IRequestReporter reporter,
        SofaAddress sofa,
        ILogger<PostIntegratedReport> logger,
        CancellationToken cancellation)
    {
        if (await db.Requests.FindAsync([report.RequestId], cancellation) is not { } request)
        {
            logger.LogWarning("Posted no Integrated Report for {Key}: Intake has no Request {RequestId}", report.WorkItemKey, report.RequestId);
            return;
        }

        var body = CommentBodies.IntegratedReport(report.WorkItemKey, report.IntegrationBranch, report.Children, report.PullRequestUrl,
            sofa.OfWorkItem(request.ProjectKey, report.WorkItemKey));
        if (request.IntegratedReportCommentId is { } commentId && await reporter.UpdateAsync(new CommentRef(request.Issue, commentId), body, cancellation))
        {
            logger.LogInformation("Updated {Key}'s Integrated Report on {Repository}#{Number}", report.WorkItemKey, request.Repository, request.Number);
            return;
        }

        request.IntegratedReportCommentId = (await reporter.PostAsync(request.Issue, body, cancellation)).CommentId;
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Posted {Key}'s Integrated Report on {Repository}#{Number}", report.WorkItemKey, request.Repository, request.Number);
    }
}
