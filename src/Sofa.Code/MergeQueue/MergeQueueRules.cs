using System.Text.Json;
using Sofa.Code.GitHub;
using Sofa.Contracts.Code;

namespace Sofa.Code.MergeQueue;

public static class MergeQueueRules
{
    public const int MostChecks = 20;

    public static readonly TimeSpan ChecksEvery = TimeSpan.FromSeconds(3);

    public static QueuedMerge? NextToMerge(IEnumerable<QueuedMerge> ofOneBranch)
    {
        var queued = ofOneBranch.ToList();
        return queued.Any(q => q.MergingSince is not null) ? null : queued.OrderBy(q => q.QueuedAt).ThenBy(q => q.Id).FirstOrDefault();
    }

    public static string? ProblemQueueing(string into, PullRequestOnGitHub read) =>
        read.State != "open" ? "It is no longer open."
        : read.Base?.Ref != into ? $"It goes into {read.Base?.Ref}, not {into}."
        : null;

    public static MergeOutcome OutcomeOf(QueuedMerge merging, PullRequestOnGitHub? read, int checks) => read switch
    {
        null => MergeOutcome.NotMerged,
        { Merged: true } => MergeOutcome.Merged,
        _ when ProblemQueueing(merging.IntoBranch, read) is not null => MergeOutcome.NotMerged,
        { Head.Sha: { } head } when merging.ExpectedHead is { } expected && head != expected => MergeOutcome.HeadMoved,
        { Mergeable: false } => MergeOutcome.Conflicting,
        _ when checks >= MostChecks => MergeOutcome.NotMerged,
        _ => MergeOutcome.StillMerging,
    };

    public static string WhyNotMerged(QueuedMerge merging, PullRequestOnGitHub? read, string? refusal) => read switch
    {
        null => "GitHub no longer has it.",
        { Head.Sha: { } head } when merging.ExpectedHead is { } expected && head != expected => HeadMoved(expected, head),
        { Mergeable: false } => $"It no longer merges into {merging.IntoBranch}.",
        _ when ProblemQueueing(merging.IntoBranch, read) is { } problem => problem,
        _ => refusal ?? $"GitHub neither merged nor refused it after {MostChecks} checks.",
    };

    public static MergeConcluded? WhatAChangeConcludes(QueuedMerge queued, PullRequestChanged changed) => changed switch
    {
        { Merged: true } => new(MergeOutcome.Merged, "", changed.MergeCommitSha),
        { Open: false } => new(MergeOutcome.NotMerged, "It was closed.", null),
        { HeadSha: { } head } when queued.ExpectedHead is { } expected && head != expected =>
            new(MergeOutcome.HeadMoved, HeadMoved(expected, head), null, head),
        _ => null,
    };

    public static MergeRefusal? RefusalOf(MergeOutcome outcome) => outcome switch
    {
        MergeOutcome.Merged or MergeOutcome.StillMerging => null,
        MergeOutcome.HeadMoved => MergeRefusal.HeadMoved,
        MergeOutcome.Conflicting => MergeRefusal.Conflicting,
        _ => MergeRefusal.NotMerged,
    };

    private static string HeadMoved(string expected, string head) =>
        $"Its head moved from {expected[..Math.Min(7, expected.Length)]} to {head[..Math.Min(7, head.Length)]} since it was queued to merge.";

    public static string WhyGitHubRefused(int status, string answer) =>
        $"GitHub answered {status} to merging it: {MessageIn(answer) ?? answer}";

    private static string? MessageIn(string answer)
    {
        try
        {
            using var read = JsonDocument.Parse(answer);
            return read.RootElement.ValueKind == JsonValueKind.Object && read.RootElement.TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.String
                    ? message.GetString()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? MainBranchMovedSince(QueuedMerge merging, string? mainHead) =>
        merging.MainBranchAt is { } at && mainHead != at
            ? $"The main branch moved from {Short(at)} to {(mainHead is null ? "none" : Short(mainHead))} since the Publish was written, so it is written again."
            : null;

    private static string Short(string commit) => commit[..Math.Min(7, commit.Length)];

    public static string? HeadMovedBeforeQueueing(string? expectedHead, PullRequestOnGitHub read) =>
        expectedHead is not null && read.Head?.Sha is { } head && head != expectedHead
            ? $"Its head moved from {expectedHead[..Math.Min(7, expectedHead.Length)]} to {head[..Math.Min(7, head.Length)]} before it was queued to merge."
            : null;
}
