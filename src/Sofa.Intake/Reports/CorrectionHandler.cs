using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;
using Sofa.Intake.Requests;
using Wolverine;

namespace Sofa.Intake.Reports;

public static class CorrectionHandler
{
    public const string Queue = "corrections";

    public static async Task<OutgoingMessages> Handle(
        FileCorrection filing,
        IntakeDb db,
        GitHubIssues issues,
        SofaAddress sofa,
        TimeProvider time,
        ILogger<FileCorrection> logger,
        CancellationToken cancellation)
    {
        if (await db.Requests.FindAsync([filing.CorrectedRequestId], cancellation) is not { } corrected
            || await db.RequestBindings.AsNoTracking().SingleOrDefaultAsync(b => b.ProjectId == corrected.ProjectId && !b.Removed, cancellation)
                is not { } binding)
        {
            logger.LogWarning("Filed no Correction of {Key}: Intake has no Request {RequestId} of a bound Project", filing.CorrectedKey,
                filing.CorrectedRequestId);
            return [];
        }

        var title = RequestRules.TitleOf(CommentBodies.CorrectionTitle(filing.CorrectedKey, filing.WhatToChange));
        var body = CommentBodies.Correction(filing.WhatToChange, filing.FailedChecks, corrected.Url, filing.CorrectedKey,
            sofa.OfWorkItem(filing.CorrectedKey));
        var filed = await issues.FileAsync(corrected.ConnectionId, corrected.Repository, title, body, cancellation);
        var correction = new Request
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = corrected.WorkspaceId,
            ProjectId = corrected.ProjectId,
            ProjectKey = corrected.ProjectKey,
            ConnectionId = corrected.ConnectionId,
            Repository = corrected.Repository,
            Number = filed.Number,
            Title = title,
            Url = filed.Url,
            MarkedByGitHubAccountId = 0,
            MarkedByGitHubLogin = "",
            DelegatingUserId = filing.ByUserId,
            MarkedAt = time.GetUtcNow(),
            CorrectsRequestId = corrected.Id,
        };
        db.Requests.Add(correction);
        logger.LogInformation("Filed a Correction of {Key} as {Repository}#{Number}, delegated by {UserId}",
            filing.CorrectedKey, correction.Repository, correction.Number, filing.ByUserId);
        return
        [
            new LabelTheCorrection(correction.ConnectionId, correction.Repository, correction.Number, binding.Label),
            new OpenWorkItem(correction.Id, correction.WorkspaceId, correction.ProjectId, correction.Title, correction.Ref, correction.DelegatingUserId,
                Corrects: corrected.Id),
        ];
    }

    public static async Task Handle(LabelTheCorrection labelling, GitHubIssues issues, ILogger<LabelTheCorrection> logger, CancellationToken cancellation)
    {
        await issues.LabelAsync(new IssueRef(labelling.ConnectionId, labelling.Repository, labelling.Number), labelling.Label, cancellation);
        logger.LogInformation("Labelled the Correction {Repository}#{Number} {Label}", labelling.Repository, labelling.Number, labelling.Label);
    }
}
