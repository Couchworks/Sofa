using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Bindings;

namespace Sofa.Knowledge.Reading;

public static class KnowledgeEndpoints
{
    public static IEndpointRouteBuilder MapKnowledge(this IEndpointRouteBuilder endpoints)
    {
        var project = endpoints.MapGroup("/workspaces/{workspaceId:guid}/projects/{projectId:guid}/knowledge");
        project.MapGet("/glossary", Glossary);
        project.MapGet("/decisions", Decisions);
        project.MapGet("/decisions/{number:int}", Decision);
        return endpoints;
    }

    private static Task<IResult> Glossary(Guid workspaceId, Guid projectId, KnowledgeAtTheHead knowledge, CancellationToken cancellation) =>
        AnsweredAsync(workspaceId, projectId, knowledge, cancellation, (binding, read) =>
            Results.Ok(new GlossaryRead(binding.Repository, binding.GlossaryFile, read.Commit, read.Glossary)));

    private static Task<IResult> Decisions(Guid workspaceId, Guid projectId, KnowledgeAtTheHead knowledge, CancellationToken cancellation) =>
        AnsweredAsync(workspaceId, projectId, knowledge, cancellation, (binding, read) =>
            Results.Ok(new DecisionsRead(binding.Repository, binding.DecisionsFolder, read.Commit,
                DecisionRules.Summaries(binding.DecisionsFolder, read.Decisions))));

    private static Task<IResult> Decision(
        Guid workspaceId, Guid projectId, int number, KnowledgeAtTheHead knowledge, CancellationToken cancellation) =>
        AnsweredAsync(workspaceId, projectId, knowledge, cancellation, (binding, read) =>
            read.Decisions.FirstOrDefault(file => DecisionRules.NumberOf(file.Name) == number) is { } decision
                ? Results.Ok(new DecisionRead(binding.Repository, $"{binding.DecisionsFolder}{decision.Name}", read.Commit, number, decision.Text))
                : Results.Problem(statusCode: StatusCodes.Status404NotFound,
                    title: $"No decision numbered {number:D4} is in {binding.DecisionsFolder} of {binding.Repository} at its main branch's head."));

    private static async Task<IResult> AnsweredAsync(
        Guid workspaceId, Guid projectId, KnowledgeAtTheHead knowledge, CancellationToken cancellation, Func<KeptBinding, HeadRead, IResult> answer)
    {
        try
        {
            var (binding, read) = await knowledge.ReadAsync(workspaceId, projectId, cancellation);
            return read is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: KeepsNone(binding))
                : answer(binding!, read);
        }
        catch (HttpRequestException failed)
        {
            return Results.Problem(statusCode: StatusCodes.Status502BadGateway, title: $"Knowledge couldn't read the Project's Repository: {failed.Message}");
        }
    }

    private static string KeepsNone(KeptBinding? binding) =>
        $"{(binding is null ? "The Project" : $"Project {binding.ProjectKey}")} keeps no Knowledge: no User has set its Knowledge binding, so it has no decisions or glossary to read.";
}
