using Sofa.Contracts.AgentGateway;
using Sofa.Contracts.Code;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Knowledge;
using Sofa.Flow.Projects;

namespace Sofa.Flow.Runs;

public static class Briefs
{
    public static string For(BriefOfARun run)
    {
        var (project, workItem, phase, agent, step, panel, resolvingConflictOf, discussion, review, part, integration, buildsOn, followUp) = run;
        return $"""
            You are the {agent.Name} of Project {project.Key}, on a Run of its {phase.Name} Phase on Work Item {workItem.Key}: {workItem.Title}.{TrackOf(workItem.Track)}

            Sofa takes each Work Item through its Project's Flow one Phase at a time. Each Run does its part of its Phase and ends; the next Run knows only what earlier Runs wrote in their Contributions, the Questions they asked with their answers, and the comments of Users who sent a Phase back. So write your reasoning into your Contribution, not only your conclusion. Read your Work Item with Sofa's read_work_item tool first, every part of it when it says it reads in parts. End the Run with Sofa's finish tool, or, if you can't go on without a User's answer, with Sofa's ask tool; then stop. Its key, {workItem.Key}, starts the title of any pull request you open.

            ## As the {agent.Name}

            {agent.Instructions.Trim()}

            ## In the {phase.Name} Phase

            {phase.Instructions.Trim()}{FollowingUp(followUp)}{PartOf(part)}{IntegrationBranchOf(phase.Name, part)}{StepOf(phase.Name, step, panel ?? [], review)}{DiscussionOf(step, discussion)}{ReviewOf(phase.Name, step, review)}{TheWorkItBuildsOn(phase.Name, workItem.Key, buildsOn)}{ResolvingTheConflictOf(resolvingConflictOf, part?.IntegrationBranch)}{TheConflictToResolve(integration, workItem.Key)}{SplittingTheWork(phase.Name, step)}{ThePreviewToShow(phase.Name, workItem)}{TheProjectsKnowledge(project)}{ProposingKnowledge(project, phase.Name, step)}
            """;
    }

    private static string TheProjectsKnowledge(Project project) =>
        project.Knowledge is not { } knowledge
            ? ""
            : $"""

              ## The Project's Knowledge

              Project {project.Key} keeps what it decided and the Terms it uses in {knowledge.Repository}: its decisions in `{knowledge.DecisionsFolder}`, each a numbered file, and its glossary in `{knowledge.GlossaryFile}`. Read them as they are on the main branch with Sofa's tools: {SofaTools.ReadGlossaryName} for the glossary, {SofaTools.ListDecisionsName} for each decision's number and title, and {SofaTools.ReadDecisionName} with a number for one decision. Read the glossary and the list before you write, and every decision touching your work; follow what is decided, and name things by the glossary's Terms, avoiding the words it says to avoid.
              """;

    private static string ProposingKnowledge(Project project, PhaseName phase, PatternStep step) =>
        project.Knowledge is null || !ProposalRules.MayPropose(phase, step)
            ? ""
            : """

              ## Proposing decisions and Terms

              Propose each new decision your work makes, and each new Term it names, in finish's `proposals`, not only in your Contribution: a decision with its title, context, what it decides, the options considered and its consequences, and in `supersedes` the number of a decision it replaces; a Term with its name, definition, the words to avoid and the glossary section it belongs in, and in `redefines` the name of a Term it replaces. Propose only what the Project's Knowledge doesn't already hold, and name your proposals in your Contribution too. A User accepts or rejects each; until then, nothing waits for them.
              """;

    private static string ThePreviewToShow(PhaseName phase, WorkItems.WorkItem workItem) => (phase, workItem.ShowcasingAddress) switch
    {
        (not PhaseName.Showcase, _) => "",
        (_, { } address) => $"""

            ## The Preview to show

            The Preview of {CommitOf(workItem.ShowcasingCommit)} is at {address}: the Project's software with this Work Item's change, deployed from its Integration branch. Open it with the browser's tools: navigate, click, type, press a key, wait, read the page with a snapshot, and take a screenshot, giving each screenshot a filename in your working directory. The browser reaches the Preview and nothing else beyond what every Run reaches, and nothing runs code in the page or on your container. For each check, take the steps a User would take to see its criterion met, and screenshot what they show. List every check in finish's `checks`, each with its criterion, the address its steps start from, the steps, and the path of its screenshot, which you also attach. When the Preview doesn't show what the plan says it should, it isn't yours to fix: ask a User with Sofa's ask tool, saying what you saw and where.
            """,
        _ => $"""

            ## No Preview to show

            No Preview of {CommitOf(workItem.ShowcasingCommit)} came, and a User chose to go on without one. Show the change from its code alone: list in finish's `checks` each criterion with the address and steps a User would take once a Preview exists, and no screenshots. Start your Contribution by saying that no Preview was seen.
            """,
    };

    private static string CommitOf(string? commit) => commit is { Length: > 7 } ? $"commit {commit[..7]}" : "the Integration branch's head";

    private static string FollowingUp(FollowUpInBrief? followUp) =>
        followUp is null
            ? ""
            : $"""

              ## A follow-up of {followUp.FollowsUpKey}

              This Work Item is a follow-up of Finding {followUp.Finding} of {followUp.FollowsUpKey}, which its Review raised and its triage settled as new work of the same Request. read_work_item shows the Request's issue, which {followUp.FollowsUpKey} built; its work reaches the main branch before this Work Item's branch starts from it. This Work Item does what the Finding asks and nothing else of the Request:

              ### {followUp.Title}

              {followUp.Detail.Trim()}{(followUp.Place is { } place ? $"\n\n**Where:** {place}" : "")}{(followUp.Reason is { } reason ? $"\n\n**Why it is a follow-up:** {reason}" : "")}
              """;

    private static string PartOf(PartOfASplit? part) =>
        part is null
            ? ""
            : $"""

              ## Its part of {part.RootKey}

              This Work Item is child {part.Place} of {part.RootKey}, {part.RootTitle}, whose approved plan split it into child Work Items, each built and reviewed on its own. Its spec and plan are {part.RootKey}'s, which read_work_item shows. This child covers:

              {part.Covers.Trim()}

              {CriteriaOf(part)}

              Its siblings cover the rest; leave their parts to them:

              {string.Join('\n', part.Siblings.Select(s => $"- {s.Key}, {s.Title}{(s.BlocksIt ? ", done before this one started" : "")}"))}
              """;

    private static string IntegrationBranchOf(PhaseName phase, PartOfASplit? part) =>
        part is not { IntegrationBranch: { } branch }
            ? ""
            : $"""

              ## Its Integration branch

              Its pull request goes into {part.RootKey}'s Integration branch, {branch}, not the main branch, and Sofa merges it there once its Review is done. {WorkingOnTheIntegrationBranch(phase, branch)}
              """;

    private static string WorkingOnTheIntegrationBranch(PhaseName phase, string branch) => phase switch
    {
        PhaseName.Implement =>
            $"Your own branch starts from {branch}, and you open its pull request into it with `gh pr create --base {branch} --title … --body …` in the clone.",
        PhaseName.Review =>
            $"So read its diff against the Integration branch with `git diff origin/{branch}...` or `gh pr diff`, not against the main branch.",
        _ => "",
    };

    private static string CriteriaOf(PartOfASplit part) =>
        part.Criteria.Count == 0
            ? "It meets none of the spec's acceptance criteria on its own."
            : $"It meets these acceptance criteria of the spec:\n\n{string.Join('\n', part.Criteria.Select(c => $"- {c.Trim()}"))}";

    private static string SplittingTheWork(PhaseName phase, PatternStep step) =>
        phase == PhaseName.Plan && step is PatternStep.Solo or PatternStep.Synthesis or PatternStep.Revision
            ? $"""

              ## Splitting the work into child Work Items

              When the work is too large for one pull request a Reviewer can read whole, the plan splits it into child Work Items, each one pull request's worth, and lists them in finish's `children`, in order: each with its title, what it covers, the spec's acceptance criteria it meets, and the children it is blocked by, by their place in the list, from 1. A child blocked by others starts only once each of them is done, so block one only by the children whose work it builds on; children blocked by nothing are built at once. No child may be blocked by itself, or by others in a cycle. Name the children in your Contribution too. When a User approves the plan, Sofa makes the children and takes each through Implement and Review on its own. List no children, or one, to have this Work Item built as it is.
              """
            : "";

    private static string StepOf(PhaseName phase, PatternStep step, IReadOnlyList<PanelRun> panel, ReviewInBrief? review) => step switch
    {
        PatternStep.Panel when review is not null => "",
        PatternStep.Panel => $"""

            ## On the {phase}'s Panel

            This Run is one of a Panel: {Together(panel.Select(r => $"the {r.AgentName}"))} each write a plan of their own at the same time, as you do. You don't read their plans, nor they yours, so plan as your own brief sees it rather than to agree. Once every Run of the Panel has ended, the Lead synthesises them into the one plan.
            """,
        PatternStep.Synthesis => $"""

            ## Synthesising the Panel's plans

            A Panel wrote its plans before this Run, each with a brief of its own:

            {string.Join('\n', panel.Select(PlanOf))}

            Read them among the Contributions of earlier Runs, and weigh them against each other and the code: keep, merge and discard their parts, giving your reasons for each, and say which plan each part of yours comes from. Your Contribution is the plan, written as the Phase asks, followed by what you kept, merged and discarded and why.
            """,
        _ => "",
    };

    private static string DiscussionOf(PatternStep step, DiscussionRound? discussion) => (step, discussion) switch
    {
        (PatternStep.Comment, { } round) => $"""

            ## Commenting on the plan, round {round.Round} of {round.Rounds}

            You wrote a plan on the Panel, and the Lead weighed the Panel's plans into one. You don't write the plan in this Run: you comment on it. The plan under discussion is the Lead's plan, the Contribution of Run {round.PlanRunId}; read it among the Contributions of earlier Runs, with the comments and revisions of earlier rounds. Comment on it from your own brief: what it gets right, and each objection you hold, saying why and what you would change. The other Planners comment at the same time, and you don't read their comments this round. End with `agrees` when you stand behind the plan as it is, or `objects` when it should change, naming every objection in your Contribution; then the Lead revises it or overrules you with a reason.
            """,
        (PatternStep.Revision, { } round) => $"""

            ## Revising the plan, round {round.Round} of {round.Rounds}

            The Planners commented on the plan under discussion, the Contribution of Run {round.PlanRunId}:

            {string.Join('\n', round.Comments.Select(CommentOf))}

            Read their comments among the Contributions of earlier Runs. For each objection, revise the plan or overrule the objection, giving your reason either way. Your Contribution is the whole plan as it now stands, written as the Phase asks, followed by how you answered each objection. End with `agreed` when the plan stands, every objection answered or overruled, or `revised` when you changed it for the Planners to comment on again.{LastRound(round)}
            """,
        _ => "",
    };

    private static string ReviewOf(PhaseName phase, PatternStep step, ReviewInBrief? review) => (phase, step, review) switch
    {
        (PhaseName.Review, PatternStep.Panel or PatternStep.Solo, { } round) => $"""

            ## On the Review's Panel, round {round.Round}

            This Run is one of a Panel: {Together(round.Reviewers.Select(name => $"the {name}"), "the other Reviewers")} each review the change at the same time, each from their own brief, and you don't read each other's Findings this round. {ThePullRequest(round)}Raise each issue in finish's `findings`; the Lead then settles every Finding of the round as a fix, a follow-up or dismissed.{EarlierFindings(round, "Raise no Finding again that was dismissed or made a follow-up, as the Lead settled it already; check that each fix holds, and raise it again only if it doesn't.")}
            """,
        (PhaseName.Review, PatternStep.Triage, { } round) => $"""

            ## Triaging the Review's Findings, round {round.Round}

            The Reviewers raised these Findings on the change this round. {ThePullRequest(round)}Read each against the code, and their Contributions among those of earlier Runs:

            {string.Join("\n\n", round.ThisRound.Select(f => FindingText(f, inThisRound: true)))}

            Settle every one of {Numbers(round.ThisRound)} in finish's `settlements`, each by its number as `{Settlements.Fix}` (the Builder fixes it on the Work Item's branch before the pull request goes on), `{Settlements.FollowUp}` (worth doing, but as new work: Sofa files it as a new issue on the Request's Repository) or `{Settlements.Dismiss}` (not worth doing, or not so), each with its reason. You may overrule a Reviewer's blocking, saying why. Any fix sends the Work Item to fix round {round.FixRound + 1} of {round.FixRounds}{(round.FixRound >= round.FixRounds ? ", past its limit, so a User decides whether it gets one" : "")}. Your Contribution says how you weighed them. Finish with `settled`.{EarlierFindings(round, "Weigh them against how earlier Findings were settled.")}
            """,
        (PhaseName.Implement, _, { FixRound: > 0 } round) => $"""

            ## Fixing the Review's Findings, fix round {round.FixRound} of {round.FixRounds}

            This Run is not the Phase's first: the change is built, and its pull request {round.PullRequestUrl ?? "is open"}. The Lead settled these Findings of its Review as fixes:

            {string.Join("\n\n", round.ThisRound.Select(f => FindingText(f, inThisRound: false)))}

            Make only these fixes, with tests, on your own branch, which the pull request already has: commit and push it. Open no new pull request. Finish with `implemented`, saying in your Contribution how you made each fix. The whole Review then runs again.
            """,
        _ => "",
    };

    private static string ThePullRequest(ReviewInBrief round) =>
        round.PullRequestUrl is { } url ? $"The change is the Work Item's pull request, {url}, on its branch. " : "The change is on the Work Item's branch. ";

    private static string EarlierFindings(ReviewInBrief round, string asking) =>
        round.Earlier.Count == 0
            ? ""
            : $"\n\n## Findings of earlier rounds\n\n{asking}\n\n{string.Join("\n\n", round.Earlier.Select(f => FindingText(f, inThisRound: false, namingItsFixRound: true)))}";

    private static string FindingText(FindingInBrief finding, bool inThisRound, bool namingItsFixRound = false)
    {
        var raised = inThisRound ? "Raised" : $"Raised in round {finding.Round}";
        var place = finding.Place is { } at ? $", at {at}" : "";
        var settled = finding.SettledAs switch
        {
            null => "",
            Settlements.Fix when finding.FixRound is { } fixRound && namingItsFixRound =>
                $"\n\nSettled as `{finding.SettledAs}`, made in fix round {fixRound}: {finding.Reason}",
            _ => $"\n\nSettled as `{finding.SettledAs}`: {finding.Reason}",
        };
        return $"### Finding {finding.Number}: {finding.Title}\n\n{raised} by the {finding.ReviewerName}, {(finding.Blocking ? "blocking" : "not blocking")}{place}.\n\n{finding.Detail.Trim()}{settled}";
    }

    private static string Numbers(IReadOnlyList<FindingInBrief> findings) =>
        findings.Count == 1 ? $"Finding {findings[0].Number}" : $"Findings {Together(findings.Select(f => f.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)), "")}";

    private static string LastRound(DiscussionRound round) =>
        round.Round >= round.Rounds
            ? " This is the Discussion's last round: the plan goes to its Gate either way, and after `revised` it goes marked as having run out of rounds, the objections beside it."
            : "";

    private static string CommentOf(PanelRun run) =>
        run is { RunId: { } runId, Outcome: { } outcome }
            ? $"- the {run.AgentName} {outcome}, in the Contribution of Run {runId}"
            : $"- the {run.AgentName}'s comment went wrong, and a User went on without it";

    private static string PlanOf(PanelRun run) =>
        run is { RunId: { } runId, Outcome: not null }
            ? $"- the {run.AgentName}'s plan, the Contribution of Run {runId}"
            : $"- the {run.AgentName}'s Run went wrong, and a User went on without it";

    private static string Together(IEnumerable<string> names, string whenNone = "the other Planners")
    {
        var all = names.ToList();
        return all.Count switch
        {
            0 => whenNone,
            1 => all[0],
            _ => $"{string.Join(", ", all[..^1])} and {all[^1]}",
        };
    }

    private static string ResolvingTheConflictOf(string? pullRequest, string? integrationBranch) =>
        pullRequest is null
            ? ""
            : $"""

              ## Resolving a conflict

              This Run is not the Phase's first: the work is done, and its pull request {pullRequest} conflicts with {(integrationBranch is null ? "the main branch" : $"its Integration branch {integrationBranch}")} since another merge. Find the branch it merges into with `gh pr view {pullRequest} --json baseRefName`, then `git fetch origin` and `git merge origin/<that branch>` into your own branch. Resolve the conflict so both changes keep working, run the Project's tests, commit the merge and push your own branch. Open no new pull request: the one you pushed to is the Work Item's. Finish with `implemented`, saying in your Contribution how you resolved it.
              """;

    private static string TheWorkItBuildsOn(PhaseName phase, string key, IReadOnlyList<string>? blockers) =>
        phase is not (PhaseName.Implement or PhaseName.Review) || blockers is not { Count: > 0 }
            ? ""
            : $"""

              ## The work it builds on

              {key} is Blocked by {Listed(blockers)}: its branch, {OwnBranches.Of(key, Guid.Empty)}, started from {Listed([.. blockers.Select(b => OwnBranches.Of(b, Guid.Empty))])}, so their work is in it already and reaches the main branch with them. Their work is theirs, built and reviewed with them, not this Work Item's to change or to judge: read what this Work Item changes with {string.Join(" and ", blockers.Select(b => $"`git diff origin/{OwnBranches.Of(b, Guid.Empty)}...HEAD`"))}.
              """;

    private static string Listed(IReadOnlyList<string> items) =>
        items.Count == 1 ? items[0] : $"{string.Join(", ", items.SkipLast(1))} and {items[^1]}";

    private static string TheConflictToResolve(IntegrationInBrief? integration, string key) => integration switch
    {
        null => "",
        { OnTheRoot: true, BlockingBranches: { Count: > 0 } blocking } => $"""

            ## The work to merge in

            {key} is Blocked by other Requests and builds on their Integration branches, {Listed(blocking)}. {WhyItMergesThemIn(integration)} Your own branch is the Integration branch, {integration.OwnBranch}, checked out as last pushed. Run `git fetch origin`, then {string.Join(", ", blocking.Select(b => $"`git merge origin/{b}`"))} and `git merge origin/HEAD`, which is the main branch, one at a time; resolve every conflict so all of their changes and this Request's keep working, run the Project's tests, commit each merge and push {integration.OwnBranch}. Never rebase or force-push, and open no pull request: once you finish with `integrated`, the Request goes on from where it was.
            """,
        { OnTheRoot: false } => $"""

            ## The conflict to resolve

            Its pull request {integration.PullRequestUrl} no longer merges into its Integration branch, {integration.MergesIn}, since another child merged there. Your own branch, {integration.OwnBranch}, is the pull request's, checked out as last pushed. Run `git fetch origin` and `git merge origin/{integration.MergesIn}`, resolve every conflict, run the Project's tests, commit the merge and push {integration.OwnBranch}. Never rebase or force-push, and open no pull request: once you finish with `integrated`, Sofa merges the pull request into {integration.MergesIn} without a new Review.
            """,
        _ => $"""

            ## The conflict to resolve

            Its pull request {integration.PullRequestUrl} no longer merges into the main branch, which moved since the Request's work reached the Integration branch. Your own branch is the Integration branch, {integration.OwnBranch}, checked out as last pushed: it carries all of the Request's work. Run `git fetch origin` and `git merge origin/{integration.MergesIn}`, which is the main branch, resolve every conflict, run the Project's tests, commit the merge and push {integration.OwnBranch}. Never rebase or force-push, and open no pull request: once you finish with `integrated`, the pull request waits for a User's merge again.
            """,
    };

    private static string WhyItMergesThemIn(IntegrationInBrief integration) =>
        integration.PullRequestUrl is null
            ? "Sofa made its Integration branch from the main branch, and merging theirs into it conflicted."
            : $"One of them moved since it last took them in, or its pull request {integration.PullRequestUrl} no longer merges into the main branch.";

    private static string TrackOf(Track? track) => track switch
    {
        Track.Small => " It is on the Small Track: it has no spec, and its plan is reviewed by a User afterwards.",
        Track.Full => " It is on the Full Track: a User approves its spec and its plan before the work goes on.",
        _ => "",
    };
}
