using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class ValidationHandler
{
    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(AcceptWorkItem command, WorkItemMoves moves, ILogger<AcceptWorkItem> logger, CancellationToken cancellation)
    {
        var taken = await moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, _) => workItem.Validate.AcceptAt(command.Head, command.ByUserId, moves.Now), cancellation);
        if (taken.Item1.Refusal is null)
        {
            logger.LogInformation("User {UserId} accepted {Key} at {Head}", command.ByUserId, command.WorkItemKey, command.Head);
        }

        return taken;
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(WithdrawAccept command, WorkItemMoves moves, ILogger<WithdrawAccept> logger, CancellationToken cancellation)
    {
        var taken = await moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Validate.Withdraw(command.ByUserId, flow, moves.Now), cancellation);
        if (taken.Item1.Refusal is null)
        {
            logger.LogInformation("User {UserId} withdrew the Accept of {Key}", command.ByUserId, command.WorkItemKey);
        }

        return taken;
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        FileACorrection command, WorkItemMoves moves, ILogger<FileACorrection> logger, CancellationToken cancellation)
    {
        var taken = await moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, _) => workItem.Validate.Correct(command.WhatToChange, command.FailedChecks, command.ByUserId), cancellation);
        if (taken.Item1.Refusal is null)
        {
            logger.LogInformation("User {UserId} filed a Correction of {Key}", command.ByUserId, command.WorkItemKey);
        }

        return taken;
    }

    public static Task<(FlowAnswer, OutgoingMessages)> Handle(ChooseValidationMode command, WorkItemMoves moves, CancellationToken cancellation) =>
        moves.DecideAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey,
            (workItem, flow) => workItem.Validate.Choose(command.Mode, flow, moves.Now), cancellation);

    public static async Task<OutgoingMessages> Handle(
        ValidationModeLabelled labelled, WorkItemMoves moves, ILogger<ValidationModeLabelled> logger, CancellationToken cancellation)
    {
        if (await moves.RootOfAsync(labelled.WorkspaceId, labelled.RequestId, cancellation) is not { } root)
        {
            return [];
        }

        var steps = root.Validate.HearLabelled(labelled.Mode, labelled.Removed, await moves.FlowOfAsync(root.ProjectId, cancellation), moves.Now);
        logger.LogInformation("{Key}'s issue was {Labelled} {Mode}: it follows {Chosen}", root.Key, labelled.Removed ? "unlabelled" : "labelled",
            labelled.Mode, root.ValidationModeChosen?.ToString() ?? "its Project's mode");
        return await moves.MessagesForAsync(root, steps, cancellation);
    }

    public static async Task<OutgoingMessages> Handle(MergeStarted started, WorkItemMoves moves, CancellationToken cancellation)
    {
        var pull = started.PullRequest;
        if (await moves.FindAsync(pull.WorkspaceId, pull.ProjectKey, pull.WorkItemKey, cancellation) is not { } workItem || workItem.ProjectId != pull.ProjectId)
        {
            return [];
        }

        return await moves.MessagesForAsync(workItem, workItem.Validate.HearMergeStarted(moves.Now), cancellation);
    }
}
