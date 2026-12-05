using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Connections;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Intake.Bindings;
using Sofa.Intake.Data;
using Sofa.Intake.GitHub;
using Wolverine;

namespace Sofa.Intake.Requests;

public static class RequestHandler
{
    public static async Task<OutgoingMessages> Handle(
        GitHubEventReceived received,
        IntakeDb db,
        IdentityGitHubAccounts identity,
        TimeProvider time,
        ILogger<GitHubEventReceived> logger,
        CancellationToken cancellation)
    {
        logger.LogInformation(
            "Intake read GitHub {GitHubEvent} delivery {DeliveryId} for Connection {ConnectionId} of Workspace {WorkspaceId}",
            received.Name, received.DeliveryId, received.ConnectionId, received.WorkspaceId);
        if (received is not { Name: GitHubPayloads.Labeled or GitHubPayloads.Unlabeled, ConnectionId: { } connectionId, WorkspaceId: { } workspaceId }
            || GitHubPayloads.ReadLabeled(received.Payload) is not { } labeled)
        {
            return [];
        }

        return ValidationModeLabels.ModeOf(labeled.Label) is { } mode
            ? await ValidationModeLabelledAsync(labeled, mode, removed: received.Name == GitHubPayloads.Unlabeled, workspaceId, connectionId, db, cancellation)
            : received.Name == GitHubPayloads.Labeled
                ? await TakeInAsync(labeled, workspaceId, connectionId, db, identity, time, logger, cancellation)
                : [];
    }

    private static async Task<OutgoingMessages> ValidationModeLabelledAsync(
        IssueLabeled labeled, ValidationMode mode, bool removed, Guid workspaceId, Guid connectionId, IntakeDb db, CancellationToken cancellation)
    {
        var requests = await db.Requests.AsNoTracking()
            .Where(r => r.WorkspaceId == workspaceId && r.ConnectionId == connectionId && r.Repository.ToLower() == labeled.Repository.ToLower()
                && r.Number == labeled.Number)
            .ToListAsync(cancellation);
        var messages = new OutgoingMessages();
        messages.AddRange(requests.Select(r => new ValidationModeLabelled(r.WorkspaceId, r.Id, mode, removed)));
        return messages;
    }

    private static async Task<OutgoingMessages> TakeInAsync(
        IssueLabeled labeled,
        Guid workspaceId,
        Guid connectionId,
        IntakeDb db,
        IdentityGitHubAccounts identity,
        TimeProvider time,
        ILogger<GitHubEventReceived> logger,
        CancellationToken cancellation)
    {
        var bindings = (await db.RequestBindings.AsNoTracking().Where(b => b.ConnectionId == connectionId).ToListAsync(cancellation))
            .Where(b => BindingRules.Marks(b, workspaceId, connectionId, labeled.Repository, labeled.Label))
            .ToList();
        if (bindings.Count == 0)
        {
            logger.LogInformation("Intake took in no Request from {Repository}#{Number}: no Project takes Requests labelled {Label} there",
                labeled.Repository, labeled.Number, labeled.Label);
        }

        var messages = new OutgoingMessages();
        foreach (var binding in bindings)
        {
            var request = await KeptOrNewAsync(binding, labeled, db, identity, time, cancellation);
            messages.Add(new OpenWorkItem(request.Id, request.WorkspaceId, request.ProjectId, request.Title, request.Ref, request.DelegatingUserId,
                ValidationModeLabels.ModeAmong(labeled.Labels ?? []), request.CorrectsRequestId));
            if (request.DelegatingUserId is null)
            {
                logger.LogInformation(
                    "{Repository}#{Number} was labelled for Project {Key} by {Login}, linked to no User of the Workspace: it waits for its Admins",
                    request.Repository, request.Number, request.ProjectKey, request.MarkedByGitHubLogin);
                messages.Add(new RequestAwaitingDelegation(request.Id, request.WorkspaceId, request.ProjectId, request.ProjectKey,
                    request.Title, request.Ref, request.MarkedByGitHubLogin, request.MarkedAt));
            }
        }

        return messages;
    }

    private static async Task<Request> KeptOrNewAsync(
        RequestBinding binding,
        IssueLabeled labeled,
        IntakeDb db,
        IdentityGitHubAccounts identity,
        TimeProvider time,
        CancellationToken cancellation)
    {
        if (await FindAsync(db, binding.ProjectId, labeled, cancellation) is { } kept)
        {
            return kept;
        }

        var delegating = labeled.By.IsBot
            ? null
            : await identity.HolderInWorkspaceAsync(binding.WorkspaceId, labeled.By.Id, cancellation);
        var request = new Request
        {
            Id = Guid.CreateVersion7(),
            WorkspaceId = binding.WorkspaceId,
            ProjectId = binding.ProjectId,
            ProjectKey = binding.ProjectKey,
            ConnectionId = binding.ConnectionId,
            Repository = binding.Repository,
            Number = labeled.Number,
            Title = RequestRules.TitleOf(labeled.Title),
            Url = labeled.Url,
            MarkedByGitHubAccountId = labeled.By.Id,
            MarkedByGitHubLogin = labeled.By.Login,
            DelegatingUserId = delegating?.UserId,
            MarkedAt = time.GetUtcNow(),
        };
        db.Requests.Add(request);
        return request;
    }

    private static Task<Request?> FindAsync(IntakeDb db, Guid projectId, IssueLabeled labeled, CancellationToken cancellation) =>
        db.Requests.AsNoTracking().SingleOrDefaultAsync(
            r => r.ProjectId == projectId && r.Repository.ToLower() == labeled.Repository.ToLower() && r.Number == labeled.Number,
            cancellation);
}
