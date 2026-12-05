using Sofa.Contracts.Flow;
using Sofa.Flow.Reports;
using Sofa.Flow.WorkItems;

namespace Sofa.UnitTests.Flow.Reports;

public class ReviewReportsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Correctness = Guid.NewGuid();
    private static readonly Guid Standards = Guid.NewGuid();
    private static readonly Dictionary<Guid, string> Names = new() { [Correctness] = "Correctness Reviewer", [Standards] = "Standards Reviewer" };

    private static Finding Raised(int number, Guid reviewer, string title, bool blocking = false, string? file = null, int? from = null, int? to = null) => new()
    {
        WorkItemId = Guid.NewGuid(),
        Number = number,
        Round = 1,
        RaisedByRunId = Guid.NewGuid(),
        ReviewerId = reviewer,
        Title = title,
        Detail = $"Why {title.ToLowerInvariant()} matters.",
        Blocking = blocking,
        File = file,
        FromLine = from,
        ToLine = to,
        RaisedAt = Now,
    };

    private static Finding Settled(Finding finding, Settlement settlement, string reason)
    {
        finding.SettleByTheTriage(settlement, reason, Guid.NewGuid(), Now);
        return finding;
    }

    [Theory]
    [InlineData("src/list.ts", 12, 18, "src/list.ts, lines 12 to 18")]
    [InlineData("src/list.ts", 12, 12, "src/list.ts, line 12")]
    [InlineData("src/list.ts", null, null, "src/list.ts")]
    [InlineData(null, null, null, null)]
    public void A_Findings_place_is_its_file_and_its_lines(string? file, int? from, int? to, string? place)
    {
        Assert.Equal(place, Raised(1, Correctness, "A", file: file, from: from, to: to).Place);
    }

    [Fact]
    public void A_follow_up_is_filed_under_its_Findings_title_with_its_detail_place_Reviewer_and_the_triages_reason()
    {
        var finding = Settled(Raised(2, Correctness, "Rename the helper", file: "src/list.ts", from: 3, to: 3), Settlement.FollowUp,
            "Worth doing, but not in this change.");

        var followUp = ReviewReports.FollowUpOf(finding, "Correctness Reviewer", "DEMO-1");

        Assert.Equal("Rename the helper", followUp.Title);
        Assert.Equal(
            """
            Why rename the helper matters.

            **Where:** `src/list.ts`, line 3

            Raised by the Correctness Reviewer in the Review of DEMO-1, whose triage made it a follow-up: Worth doing, but not in this change.
            """, followUp.Body);
    }

    [Fact]
    public void Reviews_Report_names_each_follow_up_filed_and_lists_every_Finding_with_its_settlement()
    {
        var followUp = Settled(Raised(2, Correctness, "Rename the helper"), Settlement.FollowUp, "Later.");
        followUp.FollowUpUrl = "https://github.com/acme/demo/issues/40";
        Finding[] findings =
        [
            Settled(Raised(1, Correctness, "The filter forgets a null tag", blocking: true, "src/list.ts", 12, 18), Settlement.Fix, "It crashes."),
            followUp,
            Settled(Raised(3, Standards, "Tests not in the Project's style"), Settlement.Dismiss, "They are."),
        ];
        findings[0].FixRound = 1;

        var (summary, detail) = ReviewReports.Of(findings, Names, waitingBecause: null);

        Assert.Equal("Review made 1 Finding a follow-up, filed as https://github.com/acme/demo/issues/40.", summary);
        Assert.Equal(
            """
            - **Finding 1: The filter forgets a null tag** (round 1, by the Correctness Reviewer, blocking, at src/list.ts, lines 12 to 18): fix, made in fix round 1. It crashes.
            - **Finding 2: Rename the helper** (round 1, by the Correctness Reviewer): follow-up, https://github.com/acme/demo/issues/40. Later.
            - **Finding 3: Tests not in the Project's style** (round 1, by the Standards Reviewer): dismissed. They are.
            """, detail);
    }

    [Fact]
    public void Reviews_Report_under_Autonomous_names_each_follow_up_made_a_Work_Item_of_the_Request()
    {
        var rename = Settled(Raised(1, Correctness, "Rename the helper"), Settlement.FollowUp, "Later.");
        var tests = Settled(Raised(2, Standards, "Tests not in the Project's style"), Settlement.FollowUp, "Another change.");
        rename.FollowUpKey = "DEMO-2";
        tests.FollowUpKey = "DEMO-3";

        var (summary, detail) = ReviewReports.Of([rename, tests], Names, waitingBecause: null);

        Assert.Equal("Review made 2 Findings follow-ups, made Work Items DEMO-2 and DEMO-3 of this Request.", summary);
        Assert.Equal(
            """
            - **Finding 1: Rename the helper** (round 1, by the Correctness Reviewer): follow-up, Work Item DEMO-2. Later.
            - **Finding 2: Tests not in the Project's style** (round 1, by the Standards Reviewer): follow-up, Work Item DEMO-3. Another change.
            """, detail);
    }

    [Fact]
    public void Reviews_Report_while_its_Work_Item_waits_for_a_User_says_why()
    {
        var fix = Settled(Raised(1, Correctness, "Still broken", blocking: true), Settlement.Fix, "It crashes.");

        var (summary, _) = ReviewReports.Of([fix], Names,
            waitingBecause: "Its Review left 1 fix open after 2 fix rounds, its limit: give it one more round, or leave it as is as a follow-up.");

        Assert.Equal(
            "Review waits for a User: its Review left 1 fix open after 2 fix rounds, its limit: give it one more round, or leave it as is as a follow-up.",
            summary);
    }
}
