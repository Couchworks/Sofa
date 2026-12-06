using System.Net.Http.Json;
using System.Text.Json;

namespace Sofa.IntegrationTests;

public sealed class TestProposals(SofaApp sofa)
{
    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async Task KeepingKnowledgeAsync(JsonElement project)
    {
        using var ada = await sofa.AdaSignedInAsync(Cancellation);
        using var set = await ada.SendAsync(HttpMethod.Put, $"{await _runs.WorkspaceApiAsync()}/projects/{project.GetProperty("key").GetString()}/knowledge",
            new { keeps = true }, Cancellation);
        set.EnsureSuccessStatusCode();
    }

    public async Task<List<Proposal>> OfARunAsync(WebClientSignIn user, Guid runId) =>
        await ReadAsync<List<Proposal>>(user, $"runs/{runId}/proposals");

    public async Task<List<Proposal>> OfAWorkItemAsync(WebClientSignIn user, string projectKey, string workItemKey) =>
        await ReadAsync<List<Proposal>>(user, $"projects/{projectKey}/work-items/{workItemKey}/proposals");

    public async Task<List<Proposal>> OfAProjectAsync(WebClientSignIn user, string projectKey) =>
        await ReadAsync<List<Proposal>>(user, $"projects/{projectKey}/proposals");

    public async Task<HttpResponseMessage> AcceptAsync(WebClientSignIn user, Guid proposalId, object edit) =>
        await user.PostAsJsonAsync($"{await _runs.WorkspaceApiAsync()}/proposals/{proposalId}/acceptance", edit, Cancellation);

    public async Task<HttpResponseMessage> RejectAsync(WebClientSignIn user, Guid proposalId, string reason) =>
        await user.PostAsJsonAsync($"{await _runs.WorkspaceApiAsync()}/proposals/{proposalId}/rejection", new { reason }, Cancellation);

    private async Task<T> ReadAsync<T>(WebClientSignIn user, string path)
    {
        using var response = await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/{path}", Cancellation);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Cancellation))!;
    }

    public sealed record Proposal(
        Guid Id,
        Guid WorkItemId,
        string? WorkItemKey,
        Guid RunId,
        string Phase,
        int Place,
        ProposedDecision? Decision,
        ProposedTerm? Term,
        string State,
        string? Reason,
        string Title,
        bool WaitsAtTheGate,
        bool Edited,
        Guid? DecidedByUserId,
        string? PullRequestUrl = null);

    public sealed record ProposedDecision(string Title, string Context, string Decision, string ConsideredOptions, string Consequences, int? Supersedes);

    public sealed record ProposedTerm(string Name, string Definition, List<string>? Avoid, string Section, string? Redefines);
}
