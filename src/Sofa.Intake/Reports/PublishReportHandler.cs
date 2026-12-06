using Sofa.Contracts.Intake;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;

namespace Sofa.Intake.Reports;

public static class PublishReportHandler
{
    public static async Task Handle(
        PostPublishReport report, IntakeDb db, GitHubIssues reporter, SofaAddress sofa, ILogger<PostPublishReport> logger, CancellationToken cancellation)
    {
        if (await db.Requests.FindAsync([report.RequestId], cancellation) is not { } request)
        {
            logger.LogWarning("Posted no Publish Report for {Key}: Intake has no Request {RequestId}", report.WorkItemKey, report.RequestId);
            return;
        }

        await reporter.PostAsync(request.Issue, CommentBodies.PublishReport(report.WorkItemKey, report.PullRequestUrl, report.Proposals,
            sofa.OfWorkItem(report.WorkItemKey)), cancellation);
        logger.LogInformation("Posted {Key}'s Publish Report on {Repository}#{Number}: {Paths}",
            report.WorkItemKey, request.Repository, request.Number, string.Join(", ", report.Proposals.Select(p => p.Path)));
    }
}
