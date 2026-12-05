using Sofa.Contracts.Intake;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;

namespace Sofa.Intake.Reports;

public static class ValidationReportHandler
{
    public static async Task Handle(
        PostValidationReport report,
        IntakeDb db,
        GitHubIssues reporter,
        IdentityUsers identity,
        SofaAddress sofa,
        ILogger<PostValidationReport> logger,
        CancellationToken cancellation)
    {
        if (await db.Requests.FindAsync([report.RequestId], cancellation) is not { } request)
        {
            logger.LogWarning("Posted no {Kind} Report for {Key}: Intake has no Request {RequestId}", report.Kind, report.WorkItemKey, report.RequestId);
            return;
        }

        var by = await identity.NamedAsync(report.ByUserId, report.ByGitHubLogin, cancellation);
        var body = CommentBodies.ValidationReport(report.WorkItemKey, report.Kind, report.Head, by, sofa.OfValidationGuide(report.WorkItemKey), report.With,
            report.AfterItsMerge);
        await reporter.PostAsync(request.Issue, body, cancellation);
        logger.LogInformation("Posted {Key}'s {Kind} Report on {Repository}#{Number}", report.WorkItemKey, report.Kind, request.Repository, request.Number);
    }
}
