using Sofa.Contracts.Intake;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;

namespace Sofa.Intake.Reports;

public static class SplitReportHandler
{
    public static async Task Handle(
        PostSplitReport report,
        IntakeDb db,
        IRequestReporter reporter,
        SofaAddress sofa,
        ILogger<PostSplitReport> logger,
        CancellationToken cancellation)
    {
        if (await db.Requests.FindAsync([report.RequestId], cancellation) is not { } request)
        {
            logger.LogWarning("Posted no Split Report for {Key}: Intake has no Request {RequestId}", report.WorkItemKey, report.RequestId);
            return;
        }

        var body = CommentBodies.SplitReport(report.WorkItemKey, report.Children, sofa.OfWorkItem(request.ProjectKey, report.WorkItemKey));
        if (request.SplitReportCommentId is { } commentId && await reporter.UpdateAsync(new CommentRef(request.Issue, commentId), body, cancellation))
        {
            logger.LogInformation("Updated {Key}'s Split Report on {Repository}#{Number}", report.WorkItemKey, request.Repository, request.Number);
            return;
        }

        request.SplitReportCommentId = (await reporter.PostAsync(request.Issue, body, cancellation)).CommentId;
        await db.SaveChangesAsync(cancellation);
        logger.LogInformation("Posted {Key}'s Split Report on {Repository}#{Number}", report.WorkItemKey, request.Repository, request.Number);
    }
}
