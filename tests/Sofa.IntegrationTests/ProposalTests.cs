using System.Net.Http.Json;
using Sofa.IntegrationTests.Flow;
using static Sofa.IntegrationTests.Flow.TestFlows;

namespace Sofa.IntegrationTests;

public class ProposalTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;
    private const string OnlyASpecOrThePlanProposes =
        "stub_finish_refused: Only a Spec or a Run writing the plan proposes decisions and Terms; finish this Run without `proposals`.";

    private readonly TestRuns _runs = new(sofa);
    private readonly TestFlows _flows = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_Spec_proposes_a_Term_and_the_plans_Synthesis_two_decisions_while_each_Planners_proposals_are_refused()
    {
        const long issue = 2501;
        var (gia, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Gia, "Gia's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("PROPOSE", "sofa-propose", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = "STUB: propose term Saved filter",
            ["Plan"] = "STUB: propose decision Saved filters live in the browser's storage\nSTUB: propose decision A saved filter is named by the User\nSTUB: drop the proposals",
        }, specGate: "Auto");
        await KeepingKnowledgeAsync(project);
        sofa.GitHub.Write(Demo, issue, "Let a User save a filter and pick it again", "Save the filter, name it, pick it later.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Let a User save a filter and pick it again", "sofa-propose", FakeGitHub.Gia);
        var planned = await _flows.WorkItemUntilAsync(gia, project, "PROPOSE-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var spec = planned.Runs.Single(r => r.Phase == "Spec");
        var planners = planned.Runs.Where(r => r is { Phase: "Plan", Step: "Panel" }).ToList();
        var synthesis = planned.Runs.Single(r => r is { Phase: "Plan", Step: "Synthesis" });
        var specProposals = await EventuallyAsync(async () => await ProposalsOfAsync(gia, spec.RunId) is { Count: > 0 } kept ? kept : null);
        var planProposals = await EventuallyAsync(async () => await ProposalsOfAsync(gia, synthesis.RunId) is { Count: > 0 } kept ? kept : null);
        var refusals = new List<string>();
        foreach (var planner in planners)
        {
            refusals.AddRange((await _runs.WholeTranscriptAsync(gia, planner.RunId))
                .Where(e => e.Role == "System" && e.Text?.StartsWith("stub_finish_refused: ", StringComparison.Ordinal) == true).Select(e => e.Text!));
        }

        var synthesisRead = WorkItemReadIn(await _runs.WholeTranscriptAsync(gia, synthesis.RunId));
        var synthesisBrief = await _flows.BriefOfAsync(gia, synthesis.RunId);
        var plannersBrief = await _flows.BriefOfAsync(gia, planners[0].RunId);

        var term = Assert.Single(specProposals);
        Assert.Equal(("Saved filter", "Proposed", "Spec", "PROPOSE-1"), (term.Term!.Name, term.State, term.Phase, term.WorkItemKey));
        Assert.Equal("Language", term.Term.Section);
        Assert.Null(term.Decision);
        Assert.Equal(["Saved filters live in the browser's storage", "A saved filter is named by the User"], planProposals.Select(p => p.Decision!.Title));
        Assert.All(planProposals, p => Assert.Equal(("Proposed", "Plan", planned.Id), (p.State, p.Phase, p.WorkItemId)));

        Assert.Equal(3, planners.Count);
        Assert.All(planners, planner => Assert.Equal("Finished: planned", planner.EndedAs));
        Assert.Equal(Enumerable.Repeat(OnlyASpecOrThePlanProposes, 3), refusals);
        Assert.Empty(await ProposalsOfAsync(gia, planners[0].RunId));

        Assert.Contains("## Proposing decisions and Terms", synthesisBrief);
        Assert.DoesNotContain("## Proposing decisions and Terms", plannersBrief);
        Assert.Contains($"### Term \"Saved filter\", proposed in the Spec Phase by Run {spec.RunId}", synthesisRead);
        Assert.Contains("*Proposed: no User has accepted or rejected it yet.*", synthesisRead);
    }

    [Fact]
    public async Task A_Run_of_a_Project_keeping_no_Knowledge_has_its_proposals_refused()
    {
        var (hap, hapId) = await _runs.UserOfTheirOwnAsync(FakeGitHub.Hap);
        await _runs.AddRunnerAsync(hap, "api-key", new { name = "Hap's key", apiKey = "sk-ant-api03-hap-gh", runsAtOnce = 1, forTheTeam = false });

        var runId = await _runs.StartAsync(hapId, "Spec", "STUB: propose term Saved filter\nSTUB: drop the proposals\n");
        var run = await _runs.UntilAsync(hap, runId, r => r.State == "Finished");
        var refused = (await _runs.WholeTranscriptAsync(hap, runId))
            .Single(e => e.Role == "System" && e.Text?.StartsWith("stub_finish_refused: ", StringComparison.Ordinal) == true).Text;

        Assert.Equal("specified", run.Outcome);
        Assert.Equal("stub_finish_refused: The Project keeps no Knowledge, so there is nowhere to propose decisions and Terms to; finish this Run without `proposals`.",
            refused);
        Assert.Empty(await ProposalsOfAsync(hap, runId));
    }

    private async Task KeepingKnowledgeAsync(System.Text.Json.JsonElement project)
    {
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var set = await ada.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/knowledge",
            new { keeps = true }, Cancellation);
        set.EnsureSuccessStatusCode();
    }

    private async Task<List<Proposal>> ProposalsOfAsync(WebClientSignIn user, Guid runId)
    {
        using var response = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/runs/{runId}/proposals", Cancellation);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<Proposal>>(Cancellation))!;
    }

    private sealed record Proposal(
        Guid Id, Guid WorkItemId, string? WorkItemKey, Guid RunId, string Phase, int Place, ProposedDecision? Decision, ProposedTerm? Term, string State, string? Reason, string Title);

    private sealed record ProposedDecision(string Title, string Context, string Decision, int? Supersedes);

    private sealed record ProposedTerm(string Name, string Definition, List<string>? Avoid, string Section, string? Redefines);
}
