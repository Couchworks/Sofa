using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.Flow.WorkItems;

public static class ValidationHandler
{
    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(AcceptWorkItem command, WorkItemMoves moves, ILogger<AcceptWorkItem> logger, CancellationToken cancellation)
    {
        if (await moves.FindAsync(command.WorkspaceId, command.ProjectKey, command.WorkItemKey, cancellation) is not { } upper)
        {
            return WorkItemMoves.NoSuchWorkItem;
        }

        var below = upper.IsAChild ? [] : await moves.StackBelowAsync(upper, cancellation);
        var decision = StackAccept.Accept(upper, below, command.Head, command.ByUserId, moves.Now);
        if (decision.Refusal is { } refusal)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, refusal), []);
        }

        var outgoing = new OutgoingMessages();
        foreach (var taken in decision.Taken)
        {
            outgoing.AddRange(await moves.MessagesForAsync(taken.WorkItem, taken.Steps, cancellation));
        }

        logger.LogInformation("User {UserId} accepted {Key} at {Head}{With}", command.ByUserId, upper.Key, command.Head,
            decision.Taken.Count > 1 ? $", and with it {string.Join(", ", decision.Taken.Skip(1).Select(t => t.WorkItem.Key))} below it in its Stack" : "");
        return (FlowAnswer.Done, outgoing);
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
        var outgoing = new OutgoingMessages();
        foreach (var root in await moves.RootsOfAsync(labelled.WorkspaceId, labelled.RequestId, cancellation))
        {
            var steps = root.Validate.HearLabelled(labelled.Mode, labelled.Removed, await moves.FlowOfAsync(root.ProjectId, cancellation), moves.Now);
            logger.LogInformation("{Key}'s issue was {Labelled} {Mode}: it follows {Chosen}", root.Key, labelled.Removed ? "unlabelled" : "labelled",
                labelled.Mode, root.ValidationModeChosen?.ToString() ?? "its Project's mode");
            outgoing.AddRange(await moves.MessagesForAsync(root, steps, cancellation));
        }

        return outgoing;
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
