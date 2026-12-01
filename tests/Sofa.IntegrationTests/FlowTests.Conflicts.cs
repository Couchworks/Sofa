using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Flow;

namespace Sofa.IntegrationTests;

public partial class FlowTests
{
    private const int TrackChangesAtOnce = 12;

    [Fact]
    public async Task Track_changes_racing_on_one_Work_Item_are_retried_after_their_conflict_and_each_tells_of_its_change_once()
    {
        const long issue = 370;
        var (dee, _) = await UserWithARunnerAsync(FakeGitHub.Dee, "Dee's key");
        var project = await ProjectAsync("RACE", "sofa-race", new()
        {
            ["Triage"] = "STUB: outcome full",
            ["Spec"] = $"STUB: ask once {TheQuestion}",
        });
        await using var live = await LiveUpdates.ConnectAsync(sofa, dee, (await sofa.SetUp).FirstUser.WorkspaceId, Cancellation);
        sofa.GitHub.Write(Demo, issue, "Add a dark mode toggle", "A toggle in the header.");
        await GitHubWebhooks.LabeledAsync(sofa, Demo, issue, "Add a dark mode toggle", "sofa-race", FakeGitHub.Dee);
        await WorkItemUntilAsync(dee, project, "RACE-1", w => w.State == "AwaitsAnswer");
        await EventuallyAsync(() => Task.FromResult(sofa.GitHub.CommentsOn(Demo, issue)
            .SingleOrDefault(c => c.Body.StartsWith("### Question from Spec · RACE-1", StringComparison.Ordinal))));
        var heardBefore = ChangesHeardOf(live, "RACE-1");

        var changes = await Task.WhenAll(Enumerable.Range(0, TrackChangesAtOnce).Select(async change =>
        {
            using var changing = await dee.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/RACE/work-items/RACE-1/track",
                new { track = change % 2 == 0 ? "Small" : "Full" }, Cancellation);
            return changing.StatusCode;
        }));
        var conflict = await _runs.LoggedByAsync(SofaServices.Flow,
            line => line.Contains($"Failed to process message {typeof(ChangeTrack).FullName}", StringComparison.Ordinal));
        using var lastChange = await dee.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/RACE/work-items/RACE-1/track",
            new { track = "Small" }, Cancellation);
        var heard = await EventuallyAsync(() => Task.FromResult(
            ChangesHeardOf(live, "RACE-1") - heardBefore is var count and > TrackChangesAtOnce ? (int?)count : null));
        var changed = await WorkItemUntilAsync(dee, project, "RACE-1", w => w.Track == "Small");

        Assert.All(changes, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.NotEmpty(conflict);
        Assert.Equal(TrackChangesAtOnce + 1, heard);
        Assert.True(changed.TrackChosenByAUser);
    }

    private static int ChangesHeardOf(LiveUpdates live, string workItemKey) =>
        live.Heard.Count(h => h.Message == "workItemChanged" && h.Said.GetProperty("workItemKey").GetString() == workItemKey);
}
