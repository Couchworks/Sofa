using Sofa.AgentGateway.WorkItems;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Contracts.Records;

namespace Sofa.UnitTests.AgentGateway;

public class WorkItemTextTests
{
    private static readonly DateTimeOffset Asked = new(2026, 11, 27, 14, 5, 0, TimeSpan.Zero);
    private static readonly Guid WorkspaceId = Guid.NewGuid();
    private static readonly RequestRef Issue = new("acme/demo", 12, "https://github.com/acme/demo/issues/12");

    private static RunDetails RunIn(PhaseName phase) => new(
        Guid.NewGuid(), WorkspaceId, Guid.NewGuid(), Guid.NewGuid(), phase, Guid.NewGuid(), "opus", Sandbox.ReadOnly, Guid.NewGuid(),
        Priority.None, RunState.Running, null, null, Guid.NewGuid(), 1, 2, null, null, false, null, null, Asked, Asked, null);

    private static WorkItemDetails WorkItem(params QuestionDetails[] questions) => new(
        Guid.NewGuid(), "DEMO-1", "Add a dark mode toggle", Guid.NewGuid(), Guid.NewGuid(), Issue, Guid.NewGuid(), Asked, questions,
        WorkItemState.Running, PhaseName.Spec, Track: null, TrackChosenByAUser: false, Waiting: null, Runs: [], PhaseEnds: [], PullRequest: null, DoneAt: null);

    private static RequestRead.Now IssueNow(string title, string body) =>
        new(new RequestNow(Guid.NewGuid(), Issue.Repository, Issue.Number, Issue.Url, title, body, "open"));

    [Fact]
    public void It_shows_the_Request_as_it_is_now_not_as_it_came_in()
    {
        var text = WorkItemText.Of(new WorkItemRead(
            RunIn(PhaseName.Spec), WorkItem(), IssueNow("Add a dark mode toggle that remembers", "Remember the choice."), []));

        Assert.StartsWith("# DEMO-1: Add a dark mode toggle\n", text);
        Assert.Contains("This Run is in the Spec Phase.", text);
        Assert.Contains("**Add a dark mode toggle that remembers** (open)\n\nRemember the choice.", text);
        Assert.Contains("No Run has asked a Question", text);
        Assert.Contains("No Run has made a Contribution", text);
    }

    [Fact]
    public void An_issue_Sofa_couldnt_read_falls_back_to_its_title_when_it_came_in()
    {
        var text = WorkItemText.Of(new WorkItemRead(
            RunIn(PhaseName.Spec), WorkItem(), new RequestRead.Unread("the issue is no longer on GitHub."), []));

        Assert.Contains("Sofa couldn't read the issue now: the issue is no longer on GitHub. Its title when it came in was \"Add a dark mode toggle\".", text);
    }

    [Fact]
    public void It_shows_each_Question_with_its_answer_or_that_it_waits_for_one()
    {
        var answered = new QuestionDetails(Guid.NewGuid(), Guid.NewGuid(), PhaseName.Spec, "Follow the system?\nOr not?", Asked,
            "Yes, follow it.", Guid.NewGuid(), Asked.AddHours(1));
        var open = new QuestionDetails(Guid.NewGuid(), Guid.NewGuid(), PhaseName.Spec, "Which icon?", Asked.AddHours(2), null, null, null);

        var text = WorkItemText.Of(new WorkItemRead(RunIn(PhaseName.Spec), WorkItem(answered, open), IssueNow("T", ""), []));

        Assert.Contains("### Asked in the Spec Phase, 2026-11-27 14:05 UTC\n\n> Follow the system?\n> Or not?\n\n**Answered 2026-11-27 15:05 UTC:**\n\nYes, follow it.", text);
        Assert.Contains("> Which icon?\n\n*Not answered yet.*", text);
        Assert.Contains("*The issue has no description.*", text);
    }

    [Fact]
    public void It_shows_earlier_Contributions_with_their_Outcome_and_attachments()
    {
        var contribution = new ContributionDetails(Guid.NewGuid(), Guid.NewGuid(), PhaseName.Triage, Guid.NewGuid(), "full",
            "Full Track: it touches every page.", [new AttachmentDetails(Guid.NewGuid(), "pages.png", "image/png", 2048)], Asked);

        var text = WorkItemText.Of(new WorkItemRead(RunIn(PhaseName.Spec), WorkItem(), IssueNow("T", "B"), [contribution]));

        Assert.Contains("### Triage, ended `full`, 2026-11-27 14:05 UTC\n\nFull Track: it touches every page.\n\nAttached: pages.png (image/png, 2048 bytes)", text);
    }

    [Fact]
    public void A_Run_of_a_Panel_doesnt_read_the_plans_of_the_Panels_other_Runs_while_the_Synthesis_reads_each_by_its_Planner()
    {
        var spec = Guid.NewGuid();
        var simplest = Guid.NewGuid();
        var robust = Guid.NewGuid();
        var synthesis = Guid.NewGuid();
        var workItem = WorkItem() with
        {
            Phase = PhaseName.Plan,
            Runs =
            [
                new WorkItemRunDetails(spec, PhaseName.Spec, Asked, null, "Finished: specified", Asked, PatternStep.Solo, Guid.NewGuid(), "Lead"),
                new WorkItemRunDetails(simplest, PhaseName.Plan, Asked, null, "Finished: planned", Asked, PatternStep.Panel, Guid.NewGuid(), "Simplest Planner"),
                new WorkItemRunDetails(robust, PhaseName.Plan, Asked, null, null, null, PatternStep.Panel, Guid.NewGuid(), "Robust Planner"),
                new WorkItemRunDetails(synthesis, PhaseName.Plan, Asked, null, null, null, PatternStep.Synthesis, Guid.NewGuid(), "Lead"),
            ],
        };
        ContributionDetails[] contributions =
        [
            new(spec, workItem.Id, PhaseName.Spec, Guid.NewGuid(), "specified", "The spec.", [], Asked),
            new(simplest, workItem.Id, PhaseName.Plan, Guid.NewGuid(), "planned", "The simplest plan.", [], Asked),
        ];

        var robustReads = WorkItemText.Of(new WorkItemRead(RunIn(PhaseName.Plan) with { Id = robust }, workItem, IssueNow("T", "B"), contributions));
        var synthesisReads = WorkItemText.Of(new WorkItemRead(RunIn(PhaseName.Plan) with { Id = synthesis }, workItem, IssueNow("T", "B"), contributions));

        Assert.Contains("### Spec, by the Lead, ended `specified`", robustReads);
        Assert.DoesNotContain("The simplest plan.", robustReads);
        Assert.Contains($"### Plan, on its Panel by the Simplest Planner (Run {simplest}), ended `planned`, 2026-11-27 14:05 UTC\n\nThe simplest plan.", synthesisReads);
    }

    [Fact]
    public void A_Planners_comment_reads_earlier_rounds_and_revisions_but_not_the_other_comments_of_its_own_round()
    {
        var (simplestOne, revisionOne, simplestTwo, robustTwo) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var workItem = WorkItem() with
        {
            Phase = PhaseName.Plan,
            Runs =
            [
                new WorkItemRunDetails(simplestOne, PhaseName.Plan, Asked, null, "Finished: objects", Asked, PatternStep.Comment, Guid.NewGuid(), "Simplest Planner", Round: 1),
                new WorkItemRunDetails(revisionOne, PhaseName.Plan, Asked, null, "Finished: revised", Asked, PatternStep.Revision, Guid.NewGuid(), "Lead", Round: 1),
                new WorkItemRunDetails(simplestTwo, PhaseName.Plan, Asked, null, "Finished: agrees", Asked, PatternStep.Comment, Guid.NewGuid(), "Simplest Planner", Round: 2),
                new WorkItemRunDetails(robustTwo, PhaseName.Plan, Asked, null, null, null, PatternStep.Comment, Guid.NewGuid(), "Robust Planner", Round: 2),
            ],
        };
        ContributionDetails[] contributions =
        [
            new(simplestOne, workItem.Id, PhaseName.Plan, Guid.NewGuid(), "objects", "Too much at once.", [], Asked),
            new(revisionOne, workItem.Id, PhaseName.Plan, Guid.NewGuid(), "revised", "The revised plan.", [], Asked),
            new(simplestTwo, workItem.Id, PhaseName.Plan, Guid.NewGuid(), "agrees", "Fine now.", [], Asked),
        ];

        var robustReads = WorkItemText.Of(new WorkItemRead(RunIn(PhaseName.Plan) with { Id = robustTwo }, workItem, IssueNow("T", "B"), contributions));

        Assert.Contains($"### Plan, commenting in round 1 by the Simplest Planner (Run {simplestOne}), ended `objects`", robustReads);
        Assert.Contains($"### Plan, the revision of round 1 by the Lead (Run {revisionOne}), ended `revised`", robustReads);
        Assert.DoesNotContain("Fine now.", robustReads);
    }

    [Fact]
    public void A_test_Run_on_no_Work_Item_is_told_so()
    {
        Assert.Contains("test Run of the Triage Phase", WorkItemText.NoWorkItem(RunIn(PhaseName.Triage)));
    }

    [Fact]
    public void It_shows_the_Track_and_what_a_User_said_sending_a_Phase_back()
    {
        var sentBack = new PhaseEndDetails(Guid.NewGuid(), PhaseName.Spec, "specified", Gate.Approve, PhaseEndStanding.SentBack, Asked,
            Guid.NewGuid(), "Say what the toggle remembers.", Asked.AddMinutes(5));
        var workItem = WorkItem() with { Track = Track.Full, PhaseEnds = [sentBack] };

        var text = WorkItemText.Of(new WorkItemRead(RunIn(PhaseName.Spec), workItem, IssueNow("Add a dark mode toggle", ""), []));

        Assert.Contains("The Work Item is on the Full Track.", text);
        Assert.Contains("## What Users decided at the Gates\n\n### Spec sent back, 2026-11-27 14:10 UTC\n\n> Say what the toggle remembers.", text);
    }

    [Fact]
    public void It_lists_the_Findings_of_the_Review_with_their_Reviewer_place_and_settlement_and_names_the_triage()
    {
        var triage = Guid.NewGuid();
        var nullCheck = new FindingDetails(1, 1, Guid.NewGuid(), Guid.NewGuid(), "Correctness Reviewer", "The filter forgets a null tag",
            "It throws.", Blocking: true, "src/list.ts", 12, 18, Asked, Settlement.Fix, "It crashes the page.", triage, null, Asked, FixRound: 1, null);
        var rename = new FindingDetails(2, 1, Guid.NewGuid(), Guid.NewGuid(), "Standards Reviewer", "Rename the helper", "`doIt` says nothing.",
            Blocking: false, null, null, null, Asked, Settlement.FollowUp, "Later.", triage, null, Asked, null, "https://github.com/acme/demo/issues/40");
        var open = new FindingDetails(3, 2, Guid.NewGuid(), Guid.NewGuid(), "Standards Reviewer", "Tests skip the empty list", "None covers it.",
            Blocking: false, null, null, null, Asked, null, null, null, null, null, null, null);
        var workItem = WorkItem() with
        {
            Runs = [new WorkItemRunDetails(triage, PhaseName.Review, Asked, null, "Finished: settled", Asked, PatternStep.Triage, Guid.NewGuid(), "Lead", Round: 1)],
            Findings = [nullCheck, rename, open],
        };
        var contribution = new ContributionDetails(triage, Guid.NewGuid(), PhaseName.Review, Guid.NewGuid(), "settled", "Weighed them.", [], Asked);

        var text = WorkItemText.Of(new WorkItemRead(RunIn(PhaseName.Review), workItem, IssueNow("T", "B"), [contribution]));

        Assert.Contains("## Findings of its Reviews", text);
        Assert.Contains("### Finding 1: The filter forgets a null tag\n\nRaised in round 1 by the Correctness Reviewer, blocking, at src/list.ts, lines 12 to 18.\n\nIt throws.\n\nSettled as `fix`, made in fix round 1: It crashes the page.", text);
        Assert.Contains("Settled as `follow-up`, filed as https://github.com/acme/demo/issues/40: Later.", text);
        Assert.Contains("Raised in round 2 by the Standards Reviewer, not blocking.\n\nNone covers it.\n\n*Not settled yet.*", text);
        Assert.Contains($"### Review, the triage of round 1 by the Lead (Run {triage}), ended `settled`", text);
    }
}
