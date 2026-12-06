using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Sofa.Contracts;
using Sofa.Contracts.Knowledge;

namespace Sofa.AgentGateway.Knowledge;

public sealed class KnowledgeReads(HttpClient knowledge)
{
    public static readonly Uri Address = new($"http://{SofaServices.Knowledge}");

    public Task<string> GlossaryAsync(Guid workspaceId, Guid projectId, CancellationToken cancellation) =>
        ReadAsync<GlossaryRead>(KnowledgeOf(workspaceId, projectId, "glossary"), KnowledgeText.Of, cancellation);

    public Task<string> DecisionsAsync(Guid workspaceId, Guid projectId, CancellationToken cancellation) =>
        ReadAsync<DecisionsRead>(KnowledgeOf(workspaceId, projectId, "decisions"), KnowledgeText.Of, cancellation);

    public Task<string> DecisionAsync(Guid workspaceId, Guid projectId, int number, CancellationToken cancellation) =>
        ReadAsync<DecisionRead>(KnowledgeOf(workspaceId, projectId, $"decisions/{number}"), KnowledgeText.Of, cancellation);

    private static string KnowledgeOf(Guid workspaceId, Guid projectId, string part) =>
        $"/workspaces/{workspaceId}/projects/{projectId}/knowledge/{part}";

    private async Task<string> ReadAsync<T>(string path, Func<T, string> asText, CancellationToken cancellation)
    {
        try
        {
            using var response = await knowledge.GetAsync(path, cancellation);
            if (response.IsSuccessStatusCode)
            {
                return asText((await response.Content.ReadFromJsonAsync<T>(cancellation))!);
            }

            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellation);
            return problem?.Title ?? $"Knowledge answered {(int)response.StatusCode}.";
        }
        catch (HttpRequestException failed)
        {
            return $"Knowledge couldn't be reached: {failed.Message}";
        }
    }
}
