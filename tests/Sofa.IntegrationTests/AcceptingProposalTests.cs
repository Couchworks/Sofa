using System.Net;
using System.Net.Http.Json;
using Sofa.IntegrationTests.Flow;
using static Sofa.IntegrationTests.Flow.TestFlows;
using static Sofa.IntegrationTests.TestProposals;

namespace Sofa.IntegrationTests;

public class AcceptingProposalTests(SofaApp sofa)
{
    private const string Demo = TestProjects.DemoRepository;
    private const string StoredInTheBrowser = "Saved filters live in the browser's storage";
    private const string NamedByTheUser = "A saved filter is named by the User";

    private readonly TestFlows _flows = new(sofa);
    private readonly TestProposals _proposals = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Approving_the_plan_accepts_what_was_left_ticked_and_the_rest_wait_in_the_Inbox_to_be_accepted_edited_or_rejected()
    {
        const long issue = 2601;
        var (ivy, ivyId) = await _flows.UserWithARunnerAsync(FakeGitHub.Ivy, "Ivy's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("ACCEPT", "sofa-accept", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = "STUB: propose term Saved filter",
            ["Plan"] = $"STUB: propose decision {StoredInTheBrowser}\nSTUB: propose decision {NamedByTheUser}\nSTUB: drop the proposals",
        }, specGate: "Auto");
        await _proposals.KeepingKnowledgeAsync(project);
        sofa.GitHub.Write(Demo, issue, "Let a User save a filter and pick it again", "Save the filter, name it, pick it later.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Let a User save a filter and pick it again", "sofa-accept", FakeGitHub.Ivy);
        await _flows.WorkItemUntilAsync(ivy, project, "ACCEPT-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var atTheGate = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(ivy, "ACCEPT", "ACCEPT-1") is { Count: 3 } all && all.Count(p => p.WaitsAtTheGate) == 2 ? all : null);
        var term = atTheGate.Single(p => p.Term is not null);
        var stored = atTheGate.Single(p => p.Decision?.Title == StoredInTheBrowser);
        var named = atTheGate.Single(p => p.Decision?.Title == NamedByTheUser);
        var termInTheInbox = await _flows.InboxUntilAsync(ivy, items => items.SingleOrDefault(i => i is { Kind: "Proposal", WorkItemKey: "ACCEPT-1" }));

        using var approving = await _flows.DecideAsync(ivy, project, "ACCEPT-1", "phases/Plan/approval", new { heldBack = new[] { named.Id } });
        var heldBackInTheInbox = await _flows.InboxUntilAsync(ivy, items =>
            items.Where(i => i is { Kind: "Proposal", WorkItemKey: "ACCEPT-1" }).ToList() is { Count: 2 } both ? both : null);
        var afterTheGate = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(ivy, "ACCEPT", "ACCEPT-1") is { } all && all.Single(p => p.Id == stored.Id).State == "Accepted" ? all : null);

        Assert.False(term.WaitsAtTheGate);
        Assert.Equal(("Proposal from ACCEPT-1", "Term: Saved filter", "/work-items/ACCEPT-1"), (termInTheInbox.Title, termInTheInbox.Detail, termInTheInbox.Url));
        Assert.Equal(HttpStatusCode.OK, approving.StatusCode);
        Assert.Equal(["Decision: A saved filter is named by the User", "Term: Saved filter"], heldBackInTheInbox.Select(i => i.Detail).Order());
        Assert.Equal(("Accepted", (Guid?)ivyId, false, false), Settled(afterTheGate, stored.Id));
        Assert.Equal(("Proposed", (Guid?)null, false, false), Settled(afterTheGate, named.Id));
        Assert.Equal(("Proposed", (Guid?)null, false, false), Settled(afterTheGate, term.Id));

        var openFirst = await _proposals.OfAProjectAsync(ivy, "ACCEPT");
        using var editedAndAccepted = await _proposals.AcceptAsync(ivy, term.Id,
            new { term = term.Term! with { Definition = "A Filter a User named, kept to pick again." } });
        using var rejectedWithoutAReason = await _proposals.RejectAsync(ivy, named.Id, " ");
        using var rejected = await _proposals.RejectAsync(ivy, named.Id, "A name is asked only once two are saved.");
        using var acceptedAgain = await _proposals.AcceptAsync(ivy, named.Id, new { });
        var inboxOnceSettled = await _flows.InboxUntilAsync(ivy, items =>
            items.Any(i => i is { Kind: "Proposal", WorkItemKey: "ACCEPT-1" }) ? null : items);
        var settled = await _proposals.OfAProjectAsync(ivy, "ACCEPT");

        Assert.Equal(["Proposed", "Proposed", "Accepted"], openFirst.Select(p => p.State));
        Assert.Equal(HttpStatusCode.OK, editedAndAccepted.StatusCode);
        var edited = (await editedAndAccepted.Content.ReadFromJsonAsync<Proposal>(Cancellation))!;
        Assert.Equal(("Accepted", true, "A Filter a User named, kept to pick again."), (edited.State, edited.Edited, edited.Term!.Definition));
        Assert.Equal(HttpStatusCode.BadRequest, rejectedWithoutAReason.StatusCode);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, acceptedAgain.StatusCode);
        Assert.DoesNotContain(inboxOnceSettled, i => i.WorkItemKey == "ACCEPT-1" && i.Kind == "Proposal");
        Assert.Equal([("Accepted", "Saved filter"), ("Accepted", StoredInTheBrowser), ("Rejected", NamedByTheUser)],
            settled.Select(p => (p.State, p.Title)).OrderBy(p => p.State).ThenBy(p => p.Title, StringComparer.Ordinal));
        Assert.Equal("A name is asked only once two are saved.", settled.Single(p => p.Id == named.Id).Reason);
        Assert.Equal("Rejected", settled[^1].State);
    }

    [Fact]
    public async Task A_plan_sent_back_leaves_its_proposals_proposed_in_the_Inbox_and_the_next_plan_proposes_again()
    {
        const long issue = 2602;
        var (jem, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Jem, "Jem's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("RESEND", "sofa-resend", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Plan"] = $"STUB: propose decision {StoredInTheBrowser}\nSTUB: drop the proposals",
        }, specGate: "Auto");
        await _proposals.KeepingKnowledgeAsync(project);
        sofa.GitHub.Write(Demo, issue, "Let a User save a filter", "Save the filter to pick it later.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Let a User save a filter", "sofa-resend", FakeGitHub.Jem);
        var first = await _flows.WorkItemUntilAsync(jem, project, "RESEND-1", w => w is { State: "AwaitsApproval", Phase: "Plan" });
        var firstPlan = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(jem, "RESEND", "RESEND-1") is [{ WaitsAtTheGate: true } proposed] ? proposed : null);
        using var sendingBack = await _flows.DecideAsync(jem, project, "RESEND-1", "phases/Plan/sending-back", new { comment = "Keep the filter in the address." });
        var inTheInbox = await _flows.InboxUntilAsync(jem, items => items.SingleOrDefault(i => i is { Kind: "Proposal", WorkItemKey: "RESEND-1" }));
        await _flows.WorkItemUntilAsync(jem, project, "RESEND-1", w => w is { State: "AwaitsApproval", Phase: "Plan" } && w.Waiting!.WaitId != first.Waiting!.WaitId);
        var twoPlans = await EventuallyAsync(async () =>
            await _proposals.OfAWorkItemAsync(jem, "RESEND", "RESEND-1") is { Count: 2 } both ? both : null);

        Assert.Equal(HttpStatusCode.OK, sendingBack.StatusCode);
        Assert.Equal((firstPlan.Id, "Decision: Saved filters live in the browser's storage"), (inTheInbox.SubjectId, inTheInbox.Detail));
        Assert.Equal(("Proposed", false), (twoPlans[0].State, twoPlans[0].WaitsAtTheGate));
        Assert.Equal(("Proposed", true, StoredInTheBrowser), (twoPlans[1].State, twoPlans[1].WaitsAtTheGate, twoPlans[1].Title));
        Assert.Equal(firstPlan.Id, twoPlans[0].Id);
    }

    [Fact]
    public async Task A_plan_whose_Gate_isnt_Approve_goes_on_and_its_proposals_wait_in_the_Inbox()
    {
        const long issue = 2603;
        var (kes, _) = await _flows.UserWithARunnerAsync(FakeGitHub.Kes, "Kes's key", runsAtOnce: 3);
        var project = await _flows.ProjectAsync("SMALLPROP", "sofa-smallprop", new()
        {
            ["Triage"] = "STUB: outcome small",
            ["Plan"] = $"STUB: propose decision {StoredInTheBrowser}",
        });
        await _proposals.KeepingKnowledgeAsync(project);
        sofa.GitHub.Write(Demo, issue, "Remember the last filter", "Pick the last filter again.");

        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Remember the last filter", "sofa-smallprop", FakeGitHub.Kes);
        var inTheInbox = await _flows.InboxUntilAsync(kes, items => items.SingleOrDefault(i => i is { Kind: "Proposal", WorkItemKey: "SMALLPROP-1" }));
        var proposed = Assert.Single(await _proposals.OfAWorkItemAsync(kes, "SMALLPROP", "SMALLPROP-1"));

        Assert.Equal("Proposal from SMALLPROP-1", inTheInbox.Title);
        Assert.Equal(("Proposed", false, "Plan"), (proposed.State, proposed.WaitsAtTheGate, proposed.Phase));
    }

    private static (string State, Guid? DecidedBy, bool WaitsAtTheGate, bool Edited) Settled(List<Proposal> proposals, Guid id)
    {
        var proposal = proposals.Single(p => p.Id == id);
        return (proposal.State, proposal.DecidedByUserId, proposal.WaitsAtTheGate, proposal.Edited);
    }
}
