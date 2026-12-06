using Sofa.Contracts.Flow;
using Sofa.Contracts.Intake;
using Sofa.Contracts.Knowledge;
using Sofa.Intake.IssueState;
using Sofa.Intake.Reports;

namespace Sofa.UnitTests.Intake.Reports;

public class CommentBodiesTests
{
    private static readonly Uri InSofa = new SofaAddress(new Uri("https://sofa.example.com/")).OfWorkItem("DEMO-1");

    [Fact]
    public void A_Report_is_its_summary_the_detail_collapsed_beneath_and_a_link_into_Sofa()
    {
        var body = CommentBodies.Report(PhaseName.Spec, "DEMO-1", " The toggle follows the system setting. ", "## Acceptance\n\n- it toggles", InSofa);

        Assert.Equal("""
            ### Spec · DEMO-1

            The toggle follows the system setting.

            <details>
            <summary>Detail</summary>

            ## Acceptance

            - it toggles

            </details>

            [See DEMO-1 in Sofa](https://sofa.example.com/work-items/DEMO-1)
            """, body);
    }

    [Fact]
    public void A_Corrections_issue_says_what_to_change_and_which_checks_failed_and_links_the_Request_it_corrects()
    {
        var body = CommentBodies.Correction(" The switch should remember the choice after a reload. ", ["The choice is kept after a reload."],
            "https://github.com/acme/demo/issues/12", "DEMO-1", InSofa);

        Assert.Equal("""
            The switch should remember the choice after a reload.

            The checks of its Validation guide that failed:

            - The choice is kept after a reload.

            ---

            A Correction of https://github.com/acme/demo/issues/12, DEMO-1, filed in Sofa by a User who didn't accept it. It builds on that work, which it waits for, and never reaches the main branch before it.

            [See DEMO-1 in Sofa](https://sofa.example.com/work-items/DEMO-1)
            """, body);
        Assert.Equal("Correction of DEMO-1: The switch should remember the choice after a reload.",
            CommentBodies.CorrectionTitle("DEMO-1", " The switch should remember the choice after a reload.\nAnd say so. "));
    }

    [Fact]
    public void The_merge_is_reported_in_a_comment_of_its_own_naming_the_pull_request()
    {
        var body = CommentBodies.MergeReport("DEMO-1", "https://github.com/acme/demo/pull/7", null, null, InSofa);

        Assert.Equal("""
            ### Merged · DEMO-1

            https://github.com/acme/demo/pull/7 is merged, so DEMO-1 is done.

            [See DEMO-1 in Sofa](https://sofa.example.com/work-items/DEMO-1)
            """, body);
    }

    [Fact]
    public void A_Publish_is_reported_naming_each_proposal_with_a_link_to_its_file()
    {
        var body = CommentBodies.PublishReport("DEMO-1", "https://github.com/acme/demo/pull/41",
        [
            new PublishedProposal("Decision: Saved filters live in the browser's storage", "docs/adr/0002-saved-filters.md",
                "https://github.com/acme/demo/blob/e0e0e0e/docs/adr/0002-saved-filters.md"),
            new PublishedProposal("Term: Saved filter", "CONTEXT.md", "https://github.com/acme/demo/blob/e0e0e0e/CONTEXT.md"),
        ], InSofa);

        Assert.Equal("""
            ### Published · DEMO-1

            What was accepted of DEMO-1's proposals is in the Project's Knowledge, merged with https://github.com/acme/demo/pull/41:

            - Decision: Saved filters live in the browser's storage, in [docs/adr/0002-saved-filters.md](https://github.com/acme/demo/blob/e0e0e0e/docs/adr/0002-saved-filters.md)
            - Term: Saved filter, in [CONTEXT.md](https://github.com/acme/demo/blob/e0e0e0e/CONTEXT.md)

            [See DEMO-1 in Sofa](https://sofa.example.com/work-items/DEMO-1)
            """, body);
    }

    [Fact]
    public void A_merge_by_Sofa_after_an_Accept_names_who_accepted_it()
    {
        var body = CommentBodies.MergeReport("DEMO-1", "https://github.com/acme/demo/pull/7", ValidationStanding.Accepted, "Ada", InSofa);

        Assert.Equal("""
            ### Merged · DEMO-1

            https://github.com/acme/demo/pull/7 is merged, so DEMO-1 is done, Accepted by Ada.

            [See DEMO-1 in Sofa](https://sofa.example.com/work-items/DEMO-1)
            """, body);
    }

    [Fact]
    public void A_merge_under_Autonomous_says_it_waits_Unverified_for_a_Users_Validation()
    {
        var body = CommentBodies.MergeReport("DEMO-1", "https://github.com/acme/demo/pull/7", ValidationStanding.Unverified, null, InSofa);

        Assert.Contains("is merged, so DEMO-1 is done, Unverified: it waits for a User to validate it in Sofa, and Accept it or file a Correction.", body);
    }

    [Theory]
    [InlineData(ValidationReportKind.Accepted, "Ada accepted DEMO-1 at abcdef1, so Sofa merges it into the main branch.")]
    [InlineData(ValidationReportKind.Withdrawn, "Ada withdrew the Accept of DEMO-1 at abcdef1 before its merge started.")]
    public void Accepting_and_withdrawing_are_reported_with_who_and_the_head_linking_the_Validation_guide(ValidationReportKind kind, string said)
    {
        var body = CommentBodies.ValidationReport("DEMO-1", kind, new string('a', 1) + "bcdef1234567", "Ada", new Uri("https://sofa.example.com/work-items/DEMO-1/validation"));

        Assert.Equal($"""
            ### {kind} · DEMO-1

            {said}

            [See DEMO-1's Validation guide in Sofa](https://sofa.example.com/work-items/DEMO-1/validation)
            """, body);
    }

    [Fact]
    public void Accepting_a_root_merged_Unverified_says_it_already_reached_the_main_branch()
    {
        var body = CommentBodies.ValidationReport("DEMO-1", ValidationReportKind.Accepted, "abcdef1234567", "Ada",
            new Uri("https://sofa.example.com/work-items/DEMO-1/validation"), afterItsMerge: true);

        Assert.Contains("Ada accepted DEMO-1 at abcdef1, which had already merged into the main branch Unverified.", body);
        Assert.DoesNotContain("so Sofa merges it", body);
    }

    [Theory]
    [InlineData(ValidationReportKind.Accepted,
        "Ada accepted DEMO-1 at abcdef1 with DEMO-2, above it in its Stack, so it reaches the main branch in the merge of DEMO-2's pull request.")]
    [InlineData(ValidationReportKind.Withdrawn,
        "The Accept of DEMO-1 at abcdef1 with DEMO-2, above it in its Stack, no longer stands, so DEMO-1 waits for Validation again.")]
    public void A_Request_accepted_with_the_one_above_it_in_its_Stack_is_reported_naming_it(ValidationReportKind kind, string said)
    {
        var body = CommentBodies.ValidationReport("DEMO-1", kind, "abcdef1234567", "Ada", new Uri("https://sofa.example.com/work-items/DEMO-1/validation"), "DEMO-2");

        Assert.Contains($"### {kind} · DEMO-1\n\n{said}\n", body);
    }

    [Fact]
    public void A_Report_without_detail_says_so_beneath_the_summary()
    {
        Assert.Contains($"<summary>Detail</summary>\n\n{CommentBodies.NoDetail}\n\n</details>",
            CommentBodies.Report(PhaseName.Plan, "DEMO-1", "Three steps.", "  ", InSofa));
    }

    [Fact]
    public void A_Question_says_how_to_answer_it()
    {
        var body = CommentBodies.Question(PhaseName.Spec, "DEMO-1", "Should the toggle follow the system setting by default?", InSofa);

        Assert.StartsWith("### Question from Spec · DEMO-1\n\nShould the toggle follow the system setting by default?", body);
        Assert.Contains("Reply on this issue to answer it.", body);
        Assert.EndsWith("[See DEMO-1 in Sofa](https://sofa.example.com/work-items/DEMO-1)", body);
    }

    [Fact]
    public void A_Question_answered_in_Sofa_quotes_the_answer_and_says_a_reply_no_longer_answers_it()
    {
        var body = CommentBodies.QuestionAnsweredInSofa(PhaseName.Spec, "DEMO-1", "Should the toggle follow the system setting by default?",
            "Yes.\n\nAnd remember the choice.", InSofa);

        Assert.StartsWith("### Question from Spec · DEMO-1\n\nShould the toggle follow the system setting by default?", body);
        Assert.Contains("**Answered in Sofa:**\n\n> Yes.\n>\n> And remember the choice.", body);
        Assert.Contains("A reply here no longer answers it.", body);
        Assert.DoesNotContain("Reply on this issue to answer it.", body);
    }

    [Theory]
    [InlineData(PhaseName.Triage, "sofa: triage")]
    [InlineData(PhaseName.Spec, "sofa: spec")]
    [InlineData(PhaseName.Plan, "sofa: plan")]
    [InlineData(PhaseName.Implement, "sofa: implement")]
    public void Each_Phase_has_its_label(PhaseName phase, string label)
    {
        Assert.Equal(label, PhaseLabels.For(phase));
    }

    [Fact]
    public void A_follow_up_is_the_Findings_text_then_a_link_to_the_Request_it_came_from_and_to_its_Work_Item_in_Sofa()
    {
        var body = CommentBodies.FollowUp(" A list item without a tag throws. ", "https://github.com/acme/demo/issues/12", "DEMO-1", InSofa);

        Assert.Equal("""
            A list item without a tag throws.

            ---

            A follow-up of https://github.com/acme/demo/issues/12, from the Review of DEMO-1. Sofa doesn't work on it until someone marks it for Sofa.

            [See DEMO-1 in Sofa](https://sofa.example.com/work-items/DEMO-1)
            """, body);
    }

    [Fact]
    public void The_Split_is_reported_listing_each_child_with_what_blocks_it_and_a_link_into_Sofa()
    {
        var body = CommentBodies.SplitReport("WEB-13",
        [
            new("WEB-14", "Settings page", []),
            new("WEB-15", "Theme switch", []),
            new("WEB-16", "Font size", ["WEB-14", "WEB-15"]),
        ], new SofaAddress(new Uri("https://sofa.example.com/")).OfWorkItem("WEB-13"));

        Assert.Equal("""
            ### Split · WEB-13

            The plan is approved, and WEB-13 is split into 3 child Work Items, each built and reviewed on its own:

            - **WEB-14** Settings page
            - **WEB-15** Theme switch
            - **WEB-16** Font size, once WEB-14 and WEB-15 are done

            [See WEB-13 in Sofa](https://sofa.example.com/work-items/WEB-13)
            """, body);
    }

    [Fact]
    public void The_roots_pull_request_is_reported_once_every_child_is_merged_into_the_Integration_branch()
    {
        var body = CommentBodies.IntegratedReport("WEB-13", "sofa/WEB-13", ["WEB-14", "WEB-15", "WEB-16"],
            "https://github.com/acme/web/pull/200", new SofaAddress(new Uri("https://sofa.example.com/")).OfWorkItem("WEB-13"));

        Assert.Equal("""
            ### Integrated · WEB-13

            Every child of WEB-13 is merged into its Integration branch, sofa/WEB-13: WEB-14, WEB-15 and WEB-16. Its pull request to the main branch reaches it through Validation:

            https://github.com/acme/web/pull/200

            [See WEB-13 in Sofa](https://sofa.example.com/work-items/WEB-13)
            """, body);
    }

    private static readonly Uri Guide = new SofaAddress(new Uri("https://sofa.example.com/")).OfValidationGuide("DEMO-1");

    [Fact]
    public void Showcases_Report_is_the_summary_the_Preview_each_check_with_its_screenshot_named_as_seen_in_Sofa_and_a_link_to_the_guide()
    {
        var guide = new ValidationGuide(Guid.NewGuid(), "7c3e1a9b5d2f4e6a8c0b1d3f5a7c9e2b4d6f8a0c", "https://7c3e1a9b.web.pages.dev",
        [
            new ShowcaseCheck("A switch in the header turns the page dark.", "https://7c3e1a9b.web.pages.dev", ["Click the switch."], "check-1.png"),
            new ShowcaseCheck("The page follows the system setting.", "https://7c3e1a9b.web.pages.dev", ["Set the system to dark."], "check-2.png"),
        ]);

        var body = CommentBodies.ShowcaseReport("DEMO-1", " The header has a theme switch. ", guide, new Dictionary<string, Uri>(), Guide);

        Assert.Equal("""
            ### Showcase · DEMO-1

            The header has a theme switch.

            Shown in the Preview of 7c3e1a9 at https://7c3e1a9b.web.pages.dev.

            1. **A switch in the header turns the page dark.**
               Its screenshot, check-1.png, is seen in Sofa.
            2. **The page follows the system setting.**
               Its screenshot, check-2.png, is seen in Sofa.

            [See DEMO-1's Validation guide in Sofa](https://sofa.example.com/work-items/DEMO-1/validation)
            """, body);
    }

    [Fact]
    public void A_screenshot_uploaded_to_GitHub_shows_inline_in_Showcases_Report()
    {
        var guide = new ValidationGuide(Guid.NewGuid(), null, "https://7c3e1a9b.web.pages.dev",
            [new ShowcaseCheck("The page turns dark.", null, ["Click the switch."], "dark.png")]);

        var body = CommentBodies.ShowcaseReport("DEMO-1", "A theme switch.", guide,
            new Dictionary<string, Uri> { ["dark.png"] = new("https://github.com/user-attachments/assets/1") }, Guide);

        Assert.Contains("1. **The page turns dark.**\n   ![dark.png](https://github.com/user-attachments/assets/1)\n", body);
    }

    [Fact]
    public void Showcases_Report_without_a_Preview_says_its_checks_come_from_the_code_alone()
    {
        var guide = new ValidationGuide(Guid.NewGuid(), "7c3e1a9b5d2f4e6a8c0b1d3f5a7c9e2b4d6f8a0c", null,
            [new ShowcaseCheck("The page turns dark.", null, ["Read src/theme.ts."])]);

        var body = CommentBodies.ShowcaseReport("DEMO-1", "A theme switch.", guide, new Dictionary<string, Uri>(), Guide);

        Assert.Contains("A theme switch.\n\nNo Preview of 7c3e1a9 was seen, so the checks are shown from the code alone.\n\n1. **The page turns dark.**\n\n[See", body);
    }
}
