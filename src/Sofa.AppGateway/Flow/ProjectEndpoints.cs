using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.AppGateway.Flow;

public static class ProjectEndpoints
{
    public static RouteGroupBuilder MapProjects(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/projects", (SignedInWorkspaceUser user, FlowClient flow, CancellationToken cancellation) =>
                flow.ProjectsOf(user.WorkspaceId, cancellation))
            .WithName("GetProjects")
            .WithSummary("The Workspace's Projects.");

        workspace.MapGet("/projects/{key}", GetProject)
            .WithName("GetProject")
            .WithSummary("A Project with its bindings, its Flow and its Agents.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/agents/{agentId:guid}", ConfigureAgent)
            .WithName("ConfigureAgent")
            .WithSummary("Changes an Agent's role, instructions, vendor and model.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPost("/projects/{key}/agents/{agentId:guid}/registration", RegisterAgentAgain)
            .WithName("RegisterAgentAgain")
            .WithSummary("Asks Identity again to register an Agent it refused or hasn't answered for.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/phases/{phase}", ConfigurePhase)
            .WithName("ConfigurePhase")
            .WithSummary("Changes a Phase's cast, Gate and Sandbox, and its instructions, Panel and round limit when given; a Panel keeps at least two Agents.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> GetProject(
        string key, SignedInWorkspaceUser user, FlowClient flow, CancellationToken cancellation) =>
        await flow.ProjectAsync(user.WorkspaceId, key, cancellation) is { } project
            ? TypedResults.Ok(project)
            : TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "The Workspace has no such Project.");

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> ConfigureAgent(
        string key,
        Guid agentId,
        AgentConfiguration agent,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(
            new ConfigureAgent(user.WorkspaceId, key, agentId, agent.Role, agent.Instructions ?? "", agent.Vendor, agent.Model ?? ""),
            user.WorkspaceId, key, flow, bus, cancellation);

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> RegisterAgentAgain(
        string key, Guid agentId, SignedInWorkspaceUser user, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(new RegisterAgentAgain(user.WorkspaceId, key, agentId), user.WorkspaceId, key, flow, bus, cancellation);

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> ConfigurePhase(
        string key,
        PhaseName phase,
        PhaseConfiguration configuration,
        SignedInWorkspaceUser user,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(
            new ConfigurePhase(user.WorkspaceId, key, phase, configuration.CastAgentId, configuration.Gate, configuration.Sandbox,
                configuration.Instructions, configuration.Panel, configuration.DiscussionRounds, configuration.FixRounds),
            user.WorkspaceId, key, flow, bus, cancellation);
}

public sealed record PackageHosts(IReadOnlyList<string>? Hosts);

public sealed record NewProject(string? Key, string? Name, ProjectBinding? Binding);

public sealed record ProjectBinding(
    Guid ConnectionId, string? RequestRepository, string? Label, IReadOnlyList<string>? CodeRepositories, bool? KeepsIssueState = null)
{
    public static RequestProviderBinding RequestsOf(ProjectBinding? binding) =>
        new(binding?.ConnectionId ?? Guid.Empty, binding?.RequestRepository ?? "", binding?.Label ?? "", binding?.KeepsIssueState ?? false);

    public static CodeProviderBinding CodeOf(ProjectBinding? binding) =>
        new(binding?.ConnectionId ?? Guid.Empty, binding?.CodeRepositories ?? []);
}

public sealed record AgentConfiguration(AgentRole Role, string? Instructions, Vendor Vendor, string? Model);

public sealed record PhaseConfiguration(
    Guid CastAgentId,
    Gate Gate,
    Sandbox Sandbox,
    string? Instructions = null,
    IReadOnlyList<Guid>? Panel = null,
    int? DiscussionRounds = null,
    int? FixRounds = null);
