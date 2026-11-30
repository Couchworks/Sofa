using System.Globalization;
using System.Text;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Records;

namespace Sofa.AgentGateway.WorkItems;

public sealed record RootRead(string Key, IReadOnlyList<ContributionDetails> SpecAndPlan);

public sealed record WorkItemRead(
    RunDetails Run, WorkItemDetails WorkItem, RequestRead Request, IReadOnlyList<ContributionDetails> Contributions, RootRead? Root = null);

public static class WorkItemText
{
    public static string NoWorkItem(RunDetails run) =>
        $"Sofa has no Work Item for this Run: it is a test Run of the {run.Phase} Phase. Do what its Brief asks, then end it.";

    public const int LargestPart = 30_000;

    private const int RoomForSayingWhichPart = 400;

    public static string Of(WorkItemRead read) => string.Concat(SectionsOf(read)).TrimEnd() + "\n";

    public static string Part(WorkItemRead read, int part, int largestPart = LargestPart)
    {
        var parts = PartsOf(read, largestPart);
        return part >= 1 && part <= parts.Count
            ? parts[part - 1]
            : $"{read.WorkItem.Key} reads in {PartsSaid(parts.Count)}; there is no part {part}.";
    }

    public static IReadOnlyList<string> PartsOf(WorkItemRead read, int largestPart = LargestPart)
    {
        var whole = Of(read);
        if (Encoding.UTF8.GetByteCount(whole) <= largestPart)
        {
            return [whole];
        }

        var room = largestPart - RoomForSayingWhichPart;
        var contents = new List<StringBuilder> { new() };
        foreach (var piece in SectionsOf(read).SelectMany(section => PiecesOf(section, room)))
        {
            var bytes = Encoding.UTF8.GetByteCount(piece);
            if (contents[^1].Length > 0 && Encoding.UTF8.GetByteCount(contents[^1].ToString()) + bytes > room)
            {
                contents.Add(new StringBuilder());
            }

            contents[^1].Append(piece);
        }

        var key = read.WorkItem.Key;
        var count = contents.Count;
        return [.. contents.Select((content, at) =>
        {
            var part = at + 1;
            var goingOn = part > 1 ? $"*Part {part} of {count} of {key}, going on from part {part - 1}.*\n\n" : "";
            var next = part < count
                ? $"\n\n*This is part {part} of {count} of {key}. Read part {part + 1} with read_work_item's `part` set to {part + 1}.*"
                : "";
            return goingOn + content.ToString().Trim() + next + "\n";
        })];
    }

    private static string PartsSaid(int parts) => parts == 1 ? "1 part" : $"{parts} parts";

    private static IEnumerable<string> PiecesOf(string section, int room)
    {
        if (Encoding.UTF8.GetByteCount(section) <= room)
        {
            yield return section;
            yield break;
        }

        foreach (var line in section.Split('\n').Select(line => line + "\n"))
        {
            var rest = line;
            while (Encoding.UTF8.GetByteCount(rest) > room)
            {
                var cut = LongestStartWithin(rest, room);
                yield return rest[..cut];
                rest = rest[cut..];
            }

            yield return rest;
        }
    }

    private static int LongestStartWithin(string line, int room)
    {
        var fits = 0;
        var bytes = 0;
        while (fits < line.Length)
        {
            var width = char.IsHighSurrogate(line[fits]) && fits + 1 < line.Length ? 2 : 1;
            var widthInBytes = Encoding.UTF8.GetByteCount(line.AsSpan(fits, width));
            if (bytes + widthInBytes > room)
            {
                break;
            }

            bytes += widthInBytes;
            fits += width;
        }

        var lastSpace = line.LastIndexOf(' ', Math.Max(fits - 1, 0));
        return lastSpace > 0 ? lastSpace + 1 : Math.Max(fits, 1);
    }

    private static List<string> SectionsOf(WorkItemRead read)
    {
        var (run, workItem, request, contributions, root) = read;
        var sections = new List<string>();
        var text = new StringBuilder();
        text.AppendLine($"# {workItem.Key}: {workItem.Title}");
        text.AppendLine();
        text.AppendLine($"This Run is in the {run.Phase} Phase. The Request is {workItem.Request.Repository}#{workItem.Request.Number}, {workItem.Request.Url}."
            + (workItem.Track is { } track ? $" The Work Item is on the {track} Track." : ""));
        text.AppendLine();
        if (workItem is { Root: { } itsRoot, Part: { } part })
        {
            text.AppendLine(PartText(workItem.Key, itsRoot, part));
            text.AppendLine();
        }

        text.AppendLine("## The Request, as it is now on its issue");
        text.AppendLine();
        switch (request)
        {
            case RequestRead.Now { Request: var now }:
                text.AppendLine($"**{now.Title.Trim()}** ({now.State})");
                text.AppendLine();
                text.AppendLine(string.IsNullOrWhiteSpace(now.Body) ? "*The issue has no description.*" : now.Body.Trim());
                break;
            case RequestRead.Unread { Why: var why }:
                text.AppendLine($"*Sofa couldn't read the issue now: {why} Its title when it came in was \"{workItem.Title}\".*");
                break;
        }

        text.AppendLine();
        text.AppendLine("## Questions asked and their answers");
        text.AppendLine();
        if (workItem.Questions.Count == 0)
        {
            text.AppendLine("*No Run has asked a Question on this Work Item yet.*");
        }

        foreach (var question in workItem.Questions)
        {
            text.AppendLine($"### Asked in the {question.Phase} Phase, {When(question.AskedAt)}");
            text.AppendLine();
            text.AppendLine(Quoted(question.Text));
            text.AppendLine();
            text.AppendLine(question.Answer is { } answer
                ? $"**Answered {When(question.AnsweredAt!.Value)}:**\n\n{answer.Trim()}"
                : "*Not answered yet.*");
            text.AppendLine();
        }

        var decided = workItem.PhaseEnds.Where(end => end.DecidedAt is not null).ToList();
        if (decided.Count > 0)
        {
            text.AppendLine("## What Users decided at the Gates");
            text.AppendLine();
            foreach (var end in decided)
            {
                text.AppendLine(end.Standing switch
                {
                    PhaseEndStanding.SentBack => $"### {end.Phase} sent back, {When(end.DecidedAt!.Value)}\n\n{Quoted(end.Comment ?? "")}",
                    _ => $"### {end.Phase} {end.Standing.ToString().ToLowerInvariant()}, {When(end.DecidedAt!.Value)}",
                });
                text.AppendLine();
            }
        }

        if (workItem.Findings is { Count: > 0 } findings)
        {
            text.AppendLine("## Findings of its Reviews");
            text.AppendLine();
            foreach (var finding in findings.OrderBy(f => f.Number))
            {
                text.AppendLine(FindingText(finding));
                text.AppendLine();
            }
        }

        if (root is { SpecAndPlan.Count: > 0 })
        {
            text.AppendLine($"## {root.Key}'s spec and approved plan");
            text.AppendLine();
            foreach (var contribution in root.SpecAndPlan)
            {
                sections.Add(text.ToString());
                text.Clear();
                AppendContribution(text, contribution, "");
            }
        }

        var runs = workItem.Runs.ToDictionary(r => r.RunId);
        var readable = contributions.Where(c => !IsOfTheSamePanel(runs.GetValueOrDefault(run.Id), runs.GetValueOrDefault(c.RunId))).ToList();
        text.AppendLine("## Contributions of earlier Runs");
        text.AppendLine();
        if (readable.Count == 0)
        {
            text.AppendLine("*No Run has made a Contribution to this Work Item yet.*");
        }

        foreach (var contribution in readable)
        {
            sections.Add(text.ToString());
            text.Clear();
            AppendContribution(text, contribution, MadeBy(runs.GetValueOrDefault(contribution.RunId)));
        }

        sections.Add(text.ToString());
        return sections;
    }

    private static void AppendContribution(StringBuilder text, ContributionDetails contribution, string madeBy)
    {
        text.AppendLine($"### {contribution.Phase}, {madeBy}ended `{contribution.Outcome}`, {When(contribution.MadeAt)}");
        text.AppendLine();
        text.AppendLine(contribution.Markdown.Trim());
        if (contribution.Attachments.Count > 0)
        {
            text.AppendLine();
            text.AppendLine($"Attached: {string.Join(", ", contribution.Attachments.Select(a => $"{a.Name} ({a.ContentType}, {a.Size} bytes)"))}");
        }

        text.AppendLine();
    }

    private static string PartText(string key, WorkItemRef root, PartOfItsRoot part)
    {
        var criteria = part.AcceptanceCriteria.Count == 0
            ? "It meets none of the spec's acceptance criteria on its own."
            : $"It meets these acceptance criteria of the spec:\n\n{string.Join('\n', part.AcceptanceCriteria.Select(c => $"- {c}"))}";
        var blocked = part.BlockedBy.Count == 0
            ? "Nothing blocked it."
            : $"It started once {Together(part.BlockedBy)} {(part.BlockedBy.Count == 1 ? "was" : "were")} done.";
        return $"## Its part of {root.Key}\n\n{key} is child {part.Place} of {root.Key}, {root.Title}, built and reviewed on its own. It covers:\n\n"
            + $"{part.Covers.Trim()}\n\n{criteria}\n\n{blocked}";
    }

    private static string Together(IReadOnlyList<string> keys) =>
        keys.Count == 1 ? keys[0] : $"{string.Join(", ", keys.Take(keys.Count - 1))} and {keys[^1]}";

    private static bool IsOfTheSamePanel(WorkItemRunDetails? reading, WorkItemRunDetails? made) =>
        reading is { Step: PatternStep.Panel or PatternStep.Comment }
        && made is not null
        && made.Step == reading.Step
        && made.Round == reading.Round
        && made.Phase == reading.Phase
        && made.RunId != reading.RunId;

    private static string MadeBy(WorkItemRunDetails? run) => run switch
    {
        { Step: PatternStep.Panel, AgentName: { } name } => $"on its Panel by the {name} (Run {run.RunId}), ",
        { Step: PatternStep.Synthesis, AgentName: { } name } => $"the Synthesis by the {name} (Run {run.RunId}), ",
        { Step: PatternStep.Comment, AgentName: { } name } => $"commenting in round {run.Round} by the {name} (Run {run.RunId}), ",
        { Step: PatternStep.Revision, AgentName: { } name } => $"the revision of round {run.Round} by the {name} (Run {run.RunId}), ",
        { Step: PatternStep.Triage, AgentName: { } name } => $"the triage of round {run.Round} by the {name} (Run {run.RunId}), ",
        { AgentName: { } name } => $"by the {name}, ",
        _ => "",
    };

    private static string FindingText(FindingDetails finding)
    {
        var place = finding.File switch
        {
            null => "",
            { } file when finding is { FromLine: { } from, ToLine: { } to } && to > from => $", at {file}, lines {from} to {to}",
            { } file when finding.FromLine is { } line => $", at {file}, line {line}",
            { } file => $", at {file}",
        };
        var settled = finding switch
        {
            { SettledAs: null } => "*Not settled yet.*",
            { SettledAs: Settlement.Fix, FixRound: { } fixRound } => $"Settled as `fix`, made in fix round {fixRound}: {finding.Reason}",
            { SettledAs: Settlement.FollowUp, FollowUpUrl: { } url } => $"Settled as `follow-up`, filed as {url}: {finding.Reason}",
            { SettledAs: { } settledAs } => $"Settled as `{Settlements.NameOf(settledAs)}`: {finding.Reason}",
        };
        return $"### Finding {finding.Number}: {finding.Title}\n\nRaised in round {finding.Round} by the {finding.ReviewerName ?? "Reviewer"}, "
            + $"{(finding.Blocking ? "blocking" : "not blocking")}{place}.\n\n{finding.Detail.Trim()}\n\n{settled}";
    }

    private static string When(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

    private static string Quoted(string text) =>
        string.Join('\n', text.Trim().ReplaceLineEndings("\n").Split('\n').Select(line => $"> {line}"));
}
