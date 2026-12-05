using Sofa.Code.GitHub;
using Sofa.Code.MergeQueue;
using Sofa.Code.Pushes;
using Sofa.Code.Repositories;
using Sofa.Contracts.Code;

namespace Sofa.UnitTests.Code.Pushes;

public class PushRulesTests
{
    private const string Before = "1111111111111111111111111111111111111111";
    private const string After = "2222222222222222222222222222222222222222";
    private static readonly DateTimeOffset Now = new(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);

    private static Pushed PushTo(string gitRef, bool created = false, bool deleted = false) =>
        new("acme/demo", gitRef, created ? GitHubRepositories.NoCommit : Before, deleted ? GitHubRepositories.NoCommit : After,
            created, deleted, "sofa-acme[bot]");

    private static RepositoryGrant Grant(RepositoryAccess access, string branch = "sofa/DEMO-1", DateTimeOffset? endedAt = null,
        string repository = "acme/demo", int expiresInMinutes = 60, List<string>? alsoPushes = null) => new()
    {
        AlsoPushes = alsoPushes ?? [],
        RunId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Repositories = [repository],
        Access = access,
        OwnBranch = branch,
        IssuedAt = Now.AddMinutes(-5),
        ExpiresAt = Now.AddMinutes(expiresInMinutes),
        RunEndedAt = endedAt,
    };

    [Fact]
    public void A_push_to_the_own_branch_of_a_running_Run_that_may_push_is_allowed()
    {
        Assert.True(PushRules.Judge(PushTo("refs/heads/sofa/DEMO-1"), [Grant(RepositoryAccess.PushItsOwnBranch)], Now).Allowed);
        Assert.True(PushRules.Judge(PushTo("refs/heads/sofa/DEMO-1", created: true), [Grant(RepositoryAccess.PushItsOwnBranch)], Now).Allowed);
    }

    [Fact]
    public void A_push_to_another_branch_is_caught_naming_every_running_Run_that_could_push_there()
    {
        var pusher = Grant(RepositoryAccess.PushItsOwnBranch);
        var reader = Grant(RepositoryAccess.Read);
        var elsewhere = Grant(RepositoryAccess.PushItsOwnBranch, repository: "acme/other");

        var verdict = PushRules.Judge(PushTo("refs/heads/main"), [pusher, reader, elsewhere], Now);

        Assert.False(verdict.Allowed);
        Assert.Equal([pusher.RunId], verdict.RunsThatCouldHavePushed);
        Assert.Contains("pushed to refs/heads/main in acme/demo", verdict.Why);
    }

    [Theory]
    [InlineData("refs/heads/sofa/WEB-13")]
    [InlineData("refs/heads/sofa/WEB-14")]
    [InlineData("refs/heads/sofa/WEB-15")]
    public void An_Integrators_push_to_its_Integration_branch_or_any_child_of_its_Request_is_allowed(string gitRef)
    {
        var integrator = Grant(RepositoryAccess.PushItsOwnBranch, branch: "sofa/WEB-14", alsoPushes: ["sofa/WEB-13", "sofa/WEB-15"]);

        Assert.True(PushRules.Judge(PushTo(gitRef), [integrator], Now).Allowed);
    }

    [Theory]
    [InlineData("refs/heads/main")]
    [InlineData("refs/heads/sofa/WEB-16")]
    [InlineData("refs/heads/sofa/WEB-1")]
    [InlineData("refs/tags/sofa/WEB-13")]
    public void An_Integrators_push_anywhere_else_is_caught_naming_it(string gitRef)
    {
        var integrator = Grant(RepositoryAccess.PushItsOwnBranch, branch: "sofa/WEB-14", alsoPushes: ["sofa/WEB-13", "sofa/WEB-15"]);

        var verdict = PushRules.Judge(PushTo(gitRef), [integrator], Now);

        Assert.False(verdict.Allowed);
        Assert.Equal([integrator.RunId], verdict.RunsThatCouldHavePushed);
    }

    [Fact]
    public void A_Builders_push_to_its_Integration_branch_is_still_caught_while_an_Integrator_runs_elsewhere()
    {
        var builder = Grant(RepositoryAccess.PushItsOwnBranch, branch: "sofa/WEB-16");
        var otherRequestsIntegrator = Grant(RepositoryAccess.PushItsOwnBranch, branch: "sofa/WEB-21", alsoPushes: ["sofa/WEB-20"]);

        var verdict = PushRules.Judge(PushTo("refs/heads/sofa/WEB-13"), [builder, otherRequestsIntegrator], Now);

        Assert.False(verdict.Allowed);
        Assert.Equal([builder.RunId, otherRequestsIntegrator.RunId], verdict.RunsThatCouldHavePushed);
    }

    [Fact]
    public void An_ended_Integrators_branches_are_no_longer_allowed()
    {
        var ended = Grant(RepositoryAccess.PushItsOwnBranch, branch: "sofa/WEB-14", endedAt: Now, alsoPushes: ["sofa/WEB-13"]);

        Assert.False(PushRules.Judge(PushTo("refs/heads/sofa/WEB-13"), [ended], Now).Allowed);
    }

    [Fact]
    public void A_branch_is_no_longer_a_Runs_own_once_the_Run_ended_or_its_token_expired()
    {
        Assert.False(PushRules.Judge(PushTo("refs/heads/sofa/DEMO-1"), [Grant(RepositoryAccess.PushItsOwnBranch, endedAt: Now)], Now).Allowed);
        Assert.False(PushRules.Judge(PushTo("refs/heads/sofa/DEMO-1"), [Grant(RepositoryAccess.PushItsOwnBranch, expiresInMinutes: -1)], Now).Allowed);
    }

    [Fact]
    public void A_tag_is_never_a_Runs_own_branch()
    {
        Assert.False(PushRules.Judge(PushTo("refs/tags/sofa/DEMO-1"), [Grant(RepositoryAccess.PushItsOwnBranch)], Now).Allowed);
    }

    [Fact]
    public void Undoing_deletes_a_new_ref_creates_a_deleted_one_again_and_puts_a_moved_one_back()
    {
        Assert.Equal((Undoing.DeleteTheRef, GitHubRepositories.NoCommit),
            (PushRules.UndoingOf(PushTo("refs/heads/x", created: true)), PushRules.PutBackTo(PushTo("refs/heads/x", created: true))));
        Assert.Equal((Undoing.CreateTheRefAgain, Before),
            (PushRules.UndoingOf(PushTo("refs/heads/x", deleted: true)), PushRules.PutBackTo(PushTo("refs/heads/x", deleted: true))));
        Assert.Equal((Undoing.PutTheRefBack, Before), (PushRules.UndoingOf(PushTo("refs/heads/main")), PushRules.PutBackTo(PushTo("refs/heads/main"))));
    }

    [Fact]
    public void The_push_GitHub_sends_for_Codes_own_undoing_is_known_as_such()
    {
        var undone = PushByCode.Leaving("acme/demo", "refs/heads/main", Before, CodesPush.Undoing, Now);
        var theUndoing = new Pushed("ACME/demo", "refs/heads/main", After, Before, false, false, "sofa-acme[bot]");

        Assert.True(PushRules.IsMadeByCode(undone, theUndoing));
        Assert.False(PushRules.IsMadeByCode(undone, PushTo("refs/heads/main")));
    }

    [Fact]
    public void The_push_making_an_Integration_branch_and_the_one_merging_a_child_into_it_are_Codes_own_and_never_judged_as_a_Runs()
    {
        var made = PushByCode.Leaving("acme/demo", "refs/heads/sofa/DEMO-1", Before, CodesPush.IntegrationBranch, Now);
        var merged = PushByCode.Leaving("acme/demo", "refs/heads/sofa/DEMO-1", After, CodesPush.Merge, Now);

        Assert.True(PushRules.IsMadeByCode(made, PushTo("refs/heads/sofa/DEMO-1", created: true) with { After = Before }));
        Assert.True(PushRules.IsMadeByCode(merged, PushTo("refs/heads/sofa/DEMO-1")));
        Assert.False(PushRules.IsMadeByCode(merged, PushTo("refs/heads/sofa/DEMO-1") with { After = "3333333333333333333333333333333333333333" }));
    }

    [Fact]
    public void The_push_merging_a_root_into_the_main_branch_is_Codes_own_while_any_other_push_there_by_the_App_is_caught()
    {
        var merged = PushByCode.Leaving("acme/demo", "refs/heads/main", After, CodesPush.Merge, Now);
        var merging = MergeQueue.MergeQueueRulesTests.Queued("main", mergingSince: Now.AddSeconds(-2));

        Assert.True(PushRules.IsMadeByCode(merged, PushTo("refs/heads/main")));
        Assert.True(PushRules.AwaitsAMergeInto(PushTo("refs/heads/main"), [merging]));
        Assert.False(PushRules.IsMadeByCode(merged, PushTo("refs/heads/main") with { After = "3333333333333333333333333333333333333333" }));
        Assert.False(PushRules.Judge(PushTo("refs/heads/main"), [Grant(RepositoryAccess.PushItsOwnBranch)], Now).Allowed);
    }

    [Fact]
    public void A_push_to_an_Integration_branch_that_Code_did_not_make_is_caught_as_any_other_even_with_a_childs_Run_under_way()
    {
        var builder = Grant(RepositoryAccess.PushItsOwnBranch, branch: "sofa/DEMO-2");

        var verdict = PushRules.Judge(PushTo("refs/heads/sofa/DEMO-1"), [builder], Now);

        Assert.False(verdict.Allowed);
        Assert.Equal([builder.RunId], verdict.RunsThatCouldHavePushed);
    }

    [Fact]
    public void A_push_by_the_App_to_a_branch_Code_is_merging_into_waits_until_Code_knows_the_merges_commit()
    {
        var merging = MergeQueue.MergeQueueRulesTests.Queued("sofa/DEMO-1", mergingSince: Now.AddSeconds(-2));
        var waiting = MergeQueue.MergeQueueRulesTests.Queued("sofa/DEMO-1");
        var elsewhere = MergeQueue.MergeQueueRulesTests.Queued("sofa/DEMO-9", mergingSince: Now.AddSeconds(-2));

        Assert.True(PushRules.AwaitsAMergeInto(PushTo("refs/heads/sofa/DEMO-1"), [merging]));
        Assert.False(PushRules.AwaitsAMergeInto(PushTo("refs/heads/sofa/DEMO-1"), [waiting, elsewhere]));
        Assert.False(PushRules.AwaitsAMergeInto(PushTo("refs/heads/sofa/DEMO-1") with { Repository = "acme/other" }, [merging]));
    }

    [Fact]
    public void An_Integrators_push_of_a_blocking_Requests_branch_merged_into_the_blocked_Integration_branch_is_allowed_while_one_to_the_blocking_branch_is_caught()
    {
        var integrator = Grant(RepositoryAccess.PushItsOwnBranch, branch: "sofa/WEB-21");

        var intoTheBlocked = PushRules.Judge(PushTo("refs/heads/sofa/WEB-21"), [integrator], Now);
        var toTheBlocking = PushRules.Judge(PushTo("refs/heads/sofa/WEB-20"), [integrator], Now);

        Assert.True(intoTheBlocked.Allowed);
        Assert.False(toTheBlocking.Allowed);
        Assert.Equal([integrator.RunId], toTheBlocking.RunsThatCouldHavePushed);
    }

    [Fact]
    public void A_push_by_the_App_to_an_Integration_branch_Code_makes_by_merging_its_blockers_waits_until_Code_knows_the_merges_commits()
    {
        var making = IntegrationBranchUnderMerge.Of("acme/demo", "sofa/WEB-21", Now);

        Assert.True(PushRules.AwaitsCodesMergesInto(PushTo("refs/heads/sofa/WEB-21"), [making]));
        Assert.False(PushRules.AwaitsCodesMergesInto(PushTo("refs/heads/sofa/WEB-20"), [making]));
        Assert.False(PushRules.AwaitsCodesMergesInto(PushTo("refs/heads/sofa/WEB-21") with { Repository = "acme/other" }, [making]));
    }

    [Fact]
    public void Only_pushes_by_Sofas_own_GitHub_App_are_judged()
    {
        Assert.True(PushRules.IsByTheApp(PushTo("refs/heads/main"), "sofa-acme[bot]"));
        Assert.False(PushRules.IsByTheApp(PushTo("refs/heads/main") with { By = "ada-gh" }, "sofa-acme[bot]"));
        Assert.False(PushRules.IsByTheApp(PushTo("refs/heads/main"), null));
    }
}
