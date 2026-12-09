using Microsoft.EntityFrameworkCore;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Identity;
using Sofa.Flow.Data;
using Sofa.Flow.WorkItems;
using Wolverine;

namespace Sofa.Flow.Projects;

public static class ProjectHandler
{
    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        CreateProject command,
        FlowDb db,
        ConnectionsRepositories connections,
        IdentityTeams identity,
        TimeProvider time,
        ILogger<CreateProject> logger,
        CancellationToken cancellation)
    {
        var registrations = new OutgoingMessages();
        if (await db.Projects.FindAsync([command.ProjectId], cancellation) is { } existing)
        {
            if (existing.WorkspaceId != command.WorkspaceId)
            {
                return (FlowAnswer.Refused(FlowRefusal.Invalid, "Another Project has that id."), registrations);
            }

            registrations.AddRange(RegistrationsOf(await db.Agents.Where(a => a.ProjectId == existing.Id).ToListAsync(cancellation)));
            registrations.Add(existing.Bound);
            return (FlowAnswer.Done, registrations);
        }

        var key = ProjectRules.NormalizeKey(command.Key);
        if ((ProjectRules.KeyProblem(key)
             ?? ProjectRules.NameProblem(command.Name)
             ?? ProjectRules.BindingShapeProblem(command.Requests, command.Code)) is { } problem)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, problem), registrations);
        }

        if (await KeyIsTakenAsync(db, command.WorkspaceId, key, cancellation))
        {
            return (KeyTaken(key), registrations);
        }

        var (requests, code, refusal) = await AsTheConnectionsNameThemAsync(
            command.WorkspaceId, command.Requests, command.Code, connections, cancellation);
        if (refusal is not null)
        {
            return (refusal, registrations);
        }

        if (await identity.TheWorkspacesTeamAsync(command.WorkspaceId, cancellation) is not { } team)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, "The Workspace has no Team to own the Project's Agents."), registrations);
        }

        var now = time.GetUtcNow();
        var project = new Project
        {
            Id = command.ProjectId,
            WorkspaceId = command.WorkspaceId,
            Key = key,
            Name = command.Name.Trim(),
            RequestConnectionId = requests!.ConnectionId,
            RequestRepository = requests.Repository,
            RequestLabel = requests.Label,
            KeepsIssueState = requests.KeepsIssueState,
            CodeConnectionId = code!.ConnectionId,
            CodeRepositories = [.. code.Repositories],
            PreviewEnvironment = ProjectRules.NewProjectsPreviewEnvironment,
            CreatedAt = now,
        };
        var (agents, phases) = DefaultFlow.For(project.Id, project.WorkspaceId, team.Id, now);
        db.Projects.Add(project);
        db.Agents.AddRange(agents);
        db.Phases.AddRange(phases);

        logger.LogInformation("Created Project {Key} ({ProjectId}) in Workspace {WorkspaceId} with the default Flow",
            key, project.Id, project.WorkspaceId);
        registrations.AddRange(RegistrationsOf(agents));
        registrations.Add(project.Bound);
        return (FlowAnswer.Done, registrations);
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        BindProject command, FlowDb db, ConnectionsRepositories connections, CancellationToken cancellation)
    {
        var nothingToTell = new OutgoingMessages();
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return (NoSuchProject, nothingToTell);
        }

        if (ProjectRules.BindingShapeProblem(command.Requests, command.Code) is { } problem)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, problem), nothingToTell);
        }

        var (requests, code, refusal) = await AsTheConnectionsNameThemAsync(
            command.WorkspaceId, command.Requests, command.Code, connections, cancellation);
        if (refusal is not null)
        {
            return (refusal, nothingToTell);
        }

        project.BindTo(requests!, code!);
        return (FlowAnswer.Done, [project.Bound]);
    }

    public static async Task<FlowAnswer> Handle(ConfigureAgent command, FlowDb db, CancellationToken cancellation)
    {
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return NoSuchProject;
        }

        var agent = await db.Agents.SingleOrDefaultAsync(a => a.ProjectId == project.Id && a.Id == command.AgentId, cancellation);
        if (agent is null)
        {
            return FlowAnswer.Refused(FlowRefusal.NotFound, $"Project {project.Key} has no such Agent.");
        }

        if (ProjectRules.AgentProblem(command.Instructions, command.Level, command.PinnedVendor) is { } problem)
        {
            return FlowAnswer.Refused(FlowRefusal.Invalid, problem);
        }

        agent.Role = command.Role;
        agent.Instructions = command.Instructions.Trim();
        agent.Level = command.Level;
        agent.PinnedVendor = command.PinnedVendor;
        return FlowAnswer.Done;
    }

    public static async Task<FlowAnswer> Handle(SetVendorOrder command, FlowDb db, CancellationToken cancellation)
    {
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return NoSuchProject;
        }

        if (ProjectRules.VendorOrderProblem(command.Order) is { } problem)
        {
            return FlowAnswer.Refused(FlowRefusal.Invalid, problem);
        }

        project.VendorOrderNamed = [.. ProjectRules.VendorOrderOf(command.Order)];
        return FlowAnswer.Done;
    }

    public static async Task<FlowAnswer> Handle(SetPackageHosts command, FlowDb db, CancellationToken cancellation)
    {
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return NoSuchProject;
        }

        var (hosts, problem) = ProjectRules.PackageHostsOf(command.Hosts);
        if (problem is not null)
        {
            return FlowAnswer.Refused(FlowRefusal.Invalid, problem);
        }

        project.PackageHosts = [.. hosts];
        return FlowAnswer.Done;
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(SetPreviewEnvironment command, FlowDb db, CancellationToken cancellation)
    {
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return (NoSuchProject, []);
        }

        var (environment, problem) = ProjectRules.PreviewEnvironmentOf(command.Environment);
        if (problem is not null)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, problem), []);
        }

        if (environment == project.PreviewEnvironment)
        {
            return (FlowAnswer.Done, []);
        }

        project.PreviewIn(environment);
        return (FlowAnswer.Done, [project.Bound]);
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        SetKnowledge command, FlowDb db, ConnectionsRepositories connections, CancellationToken cancellation)
    {
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return (NoSuchProject, []);
        }

        var reached = command.Keeps
            ? await connections.ReachedByAsync(command.WorkspaceId, [project.CodeConnectionId], cancellation)
            : new RepositoriesReached(new Dictionary<Guid, IReadOnlyList<string>>(), null);
        if (reached.Problem is { } unreachable)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, unreachable), []);
        }

        var (knowledge, problem) = ProjectRules.KnowledgeOf(command, project.Code, reached.ByConnection.GetValueOrDefault(project.CodeConnectionId) ?? []);
        if (problem is not null)
        {
            return (FlowAnswer.Refused(FlowRefusal.Invalid, problem), []);
        }

        if (knowledge == project.Knowledge)
        {
            return (FlowAnswer.Done, []);
        }

        project.KeepKnowledgeIn(knowledge);
        return (FlowAnswer.Done, [project.Bound]);
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        SetValidationMode command, FlowDb db, WorkItemMoves moves, CancellationToken cancellation)
    {
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return (NoSuchProject, []);
        }

        project.ValidationMode = command.Mode;
        var flow = await moves.FlowOfAsync(project.Id, cancellation) with { ValidationMode = command.Mode };
        var waiting = await moves.RootsWaitingInValidateAsync(project.Id, cancellation);
        var outgoing = new OutgoingMessages();
        foreach (var root in waiting)
        {
            if (root.Validate.FollowTheMode(flow, moves.Now) is { Count: > 0 } steps)
            {
                outgoing.AddRange(await moves.MessagesForAsync(root, steps, cancellation));
            }
        }

        return (FlowAnswer.Done, outgoing);
    }

    public static async Task<FlowAnswer> Handle(ConfigurePhase command, FlowDb db, CancellationToken cancellation)
    {
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return NoSuchProject;
        }

        var phase = await db.Phases.SingleOrDefaultAsync(p => p.ProjectId == project.Id && p.Name == command.Phase, cancellation);
        if (phase is null)
        {
            return FlowAnswer.Refused(FlowRefusal.NotFound, $"Project {project.Key}'s Flow has no {command.Phase} Phase.");
        }

        var projectsAgents = await db.Agents.Where(a => a.ProjectId == project.Id).Select(a => a.Id).ToListAsync(cancellation);
        if (ProjectRules.PhaseProblem(project.Key, phase.Pattern, command, projectsAgents) is { } problem)
        {
            return FlowAnswer.Refused(FlowRefusal.Invalid, problem);
        }

        phase.CastAgentId = command.CastAgentId;
        phase.Gate = command.Gate;
        phase.Sandbox = command.Sandbox;
        phase.Instructions = command.Instructions?.Trim() ?? phase.Instructions;
        phase.PanelAgentIds = phase.Pattern == Pattern.Solo ? phase.PanelAgentIds : [.. command.Panel ?? phase.PanelAgentIds];
        phase.DiscussionRounds = command.DiscussionRounds ?? phase.DiscussionRounds;
        phase.FixRounds = command.FixRounds ?? phase.FixRounds;
        return FlowAnswer.Done;
    }

    public static async Task<(FlowAnswer, OutgoingMessages)> Handle(
        RegisterAgentAgain command, FlowDb db, CancellationToken cancellation)
    {
        var registration = new OutgoingMessages();
        if (await FindAsync(db, command.WorkspaceId, command.Key, cancellation) is not { } project)
        {
            return (NoSuchProject, registration);
        }

        var agent = await db.Agents.SingleOrDefaultAsync(a => a.ProjectId == project.Id && a.Id == command.AgentId, cancellation);
        if (agent is null)
        {
            return (FlowAnswer.Refused(FlowRefusal.NotFound, $"Project {project.Key} has no such Agent."), registration);
        }

        agent.AskIdentityAgain();
        registration.AddRange(RegistrationsOf([agent]));
        return (FlowAnswer.Done, registration);
    }

    public static IEnumerable<RegisterAgent> RegistrationsOf(IEnumerable<Agent> agents) =>
        agents.Select(agent => new RegisterAgent(agent.Id, agent.WorkspaceId, agent.Name, AgentOwner.Team(agent.OwnerTeamId)));

    private static FlowAnswer NoSuchProject => FlowAnswer.Refused(FlowRefusal.NotFound, "The Workspace has no such Project.");

    private static FlowAnswer KeyTaken(string key) =>
        FlowAnswer.Refused(FlowRefusal.Taken, $"The Workspace already has a Project {key}; a key is never used twice.");

    private static Task<bool> KeyIsTakenAsync(FlowDb db, Guid workspaceId, string key, CancellationToken cancellation) =>
        db.Projects.AnyAsync(p => p.WorkspaceId == workspaceId && p.Key == key, cancellation);

    private static Task<Project?> FindAsync(FlowDb db, Guid workspaceId, string key, CancellationToken cancellation) =>
        db.Projects.OfKeyAsync(workspaceId, key, cancellation);

    private static async Task<(RequestProviderBinding? Requests, CodeProviderBinding? Code, FlowAnswer? Refusal)> AsTheConnectionsNameThemAsync(
        Guid workspaceId,
        RequestProviderBinding requests,
        CodeProviderBinding code,
        ConnectionsRepositories connections,
        CancellationToken cancellation)
    {
        var reached = await connections.ReachedByAsync(workspaceId, [requests.ConnectionId, code.ConnectionId], cancellation);
        if (reached.Problem is { } unreachable)
        {
            return (null, null, FlowAnswer.Refused(FlowRefusal.Invalid, unreachable));
        }

        var (named, namedCode, problem) = ProjectRules.AsTheConnectionsNameThem(requests, code, reached.ByConnection);
        return problem is null
            ? (named, namedCode, null)
            : (null, null, FlowAnswer.Refused(FlowRefusal.Invalid, problem));
    }
}
