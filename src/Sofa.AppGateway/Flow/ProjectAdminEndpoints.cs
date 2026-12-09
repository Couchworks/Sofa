using Microsoft.AspNetCore.Http.HttpResults;
using Sofa.AppGateway.Access;
using Sofa.Contracts.Flow;
using Wolverine;

namespace Sofa.AppGateway.Flow;

public static class ProjectAdminEndpoints
{
    public static RouteGroupBuilder MapProjectsForAdmins(this RouteGroupBuilder workspace)
    {
        workspace.MapPost("/projects", CreateProject)
            .WithName("CreateProject")
            .WithSummary("Creates a Project bound to its Providers through a Connection, with milestone 1's Flow and default Agents.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        workspace.MapPut("/projects/{key}/binding", BindProject)
            .WithName("BindProject")
            .WithSummary("Binds the Project to its Request Provider and Code Provider through a Connection.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/package-hosts", SetPackageHosts)
            .WithName("SetPackageHosts")
            .WithSummary("Sets the hosts beyond npm's, NuGet's and PyPI's registries that the Project's Implement Runs may download packages from.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/vendor-order", SetVendorOrder)
            .WithName("SetVendorOrder")
            .WithSummary("Orders the vendors whose Runners the Project's unpinned Runs may spend: each Run takes the first its delegating User may spend a Runner of. Vendors left out follow in Sofa's order.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/preview-environment", SetPreviewEnvironment)
            .WithName("SetPreviewEnvironment")
            .WithSummary("Names the GitHub environment the Project's Previews deploy to, or none for a Project without Previews.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/knowledge", SetKnowledge)
            .WithName("SetKnowledge")
            .WithSummary("Turns the Project's Knowledge on, naming the Repository its Connection reaches, its decisions folder and its glossary file, each its code Repository, docs/adr/ and CONTEXT.md when left empty; or off.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        workspace.MapPut("/projects/{key}/validation-mode", SetValidationMode)
            .WithName("SetValidationMode")
            .WithSummary("Sets how the Project's finished work reaches its main branch: Gated, waiting for a User's Accept, or Autonomous, merging when its Flow ends. Roots waiting in Validate that don't choose their own follow it at once.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return workspace;
    }

    private static async Task<Results<Created<ProjectDetails>, ProblemHttpResult>> CreateProject(
        NewProject project,
        SignedInAdmin admin,
        FlowClient flow,
        IMessageBus bus,
        CancellationToken cancellation)
    {
        var command = new CreateProject(Guid.CreateVersion7(), admin.WorkspaceId, project.Key ?? "", project.Name ?? "",
            ProjectBinding.RequestsOf(project.Binding), ProjectBinding.CodeOf(project.Binding));
        var answer = await bus.InvokeAsync<FlowAnswer>(command, cancellation, FlowClient.AnswersWithin);
        if (ProjectChanges.Refused(answer) is { } refused)
        {
            return refused;
        }

        var created = await flow.ProjectAsync(admin.WorkspaceId, ProjectKey(project.Key), cancellation);
        return TypedResults.Created($"/api/workspaces/{admin.WorkspaceId}/projects/{created!.Key}", created);
    }

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> BindProject(
        string key, ProjectBinding binding, SignedInAdmin admin, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(new BindProject(admin.WorkspaceId, key, ProjectBinding.RequestsOf(binding), ProjectBinding.CodeOf(binding)),
            admin.WorkspaceId, key, flow, bus, cancellation);

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> SetPackageHosts(
        string key, PackageHosts hosts, SignedInAdmin admin, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(new SetPackageHosts(admin.WorkspaceId, key, hosts.Hosts ?? []), admin.WorkspaceId, key, flow, bus, cancellation);

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> SetVendorOrder(
        string key, ProjectsVendorOrder order, SignedInAdmin admin, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(new SetVendorOrder(admin.WorkspaceId, key, order.Order ?? []), admin.WorkspaceId, key, flow, bus, cancellation);

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> SetPreviewEnvironment(
        string key, PreviewEnvironment preview, SignedInAdmin admin, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(new SetPreviewEnvironment(admin.WorkspaceId, key, preview.Environment), admin.WorkspaceId, key, flow, bus,
            cancellation);

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> SetKnowledge(
        string key, ProjectsKnowledge knowledge, SignedInAdmin admin, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(
            new SetKnowledge(admin.WorkspaceId, key, knowledge.Keeps, knowledge.Repository, knowledge.DecisionsFolder, knowledge.GlossaryFile),
            admin.WorkspaceId, key, flow, bus, cancellation);

    private static async Task<Results<Ok<ProjectDetails>, ProblemHttpResult>> SetValidationMode(
        string key, ProjectsValidationMode mode, SignedInAdmin admin, FlowClient flow, IMessageBus bus, CancellationToken cancellation) =>
        await ProjectChanges.ChangeAsync(new SetValidationMode(admin.WorkspaceId, key, mode.Mode), admin.WorkspaceId, key, flow, bus, cancellation);

    private static string ProjectKey(string? key) => (key ?? "").Trim().ToUpperInvariant();
}
