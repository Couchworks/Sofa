using System.Text.Json.Serialization;

namespace Sofa.Contracts.Flow;

public sealed record RequestProviderBinding(Guid ConnectionId, string Repository, string Label, bool KeepsIssueState = false);

public sealed record CodeProviderBinding(Guid ConnectionId, IReadOnlyList<string> Repositories);

public sealed record CreateProject(
    Guid ProjectId,
    Guid WorkspaceId,
    string Key,
    string Name,
    Guid AgentsOwnedByTeamId,
    RequestProviderBinding Requests,
    CodeProviderBinding Code);

public sealed record BindProject(Guid WorkspaceId, string Key, RequestProviderBinding Requests, CodeProviderBinding Code);

public sealed record ConfigureAgent(
    Guid WorkspaceId, string Key, Guid AgentId, AgentRole Role, string Instructions, Vendor Vendor, string Model);

public sealed record RegisterAgentAgain(Guid WorkspaceId, string Key, Guid AgentId);

public sealed record SetPackageHosts(Guid WorkspaceId, string Key, IReadOnlyList<string> Hosts);

public sealed record ConfigurePhase(
    Guid WorkspaceId,
    string Key,
    PhaseName Phase,
    Guid CastAgentId,
    Gate Gate,
    Sandbox Sandbox,
    string? Instructions = null,
    IReadOnlyList<Guid>? Panel = null,
    int? DiscussionRounds = null,
    int? FixRounds = null);

public sealed record ProjectBound(
    Guid ProjectId, Guid WorkspaceId, string Key, RequestProviderBinding? Requests, CodeProviderBinding? Code, long Version);

public sealed record FlowAnswer(FlowRefusal? Refusal, string? Problem)
{
    public static FlowAnswer Done { get; } = new(null, null);

    public static FlowAnswer Refused(FlowRefusal refusal, string problem) => new(refusal, problem);
}

[JsonConverter(typeof(JsonStringEnumConverter<FlowRefusal>))]
public enum FlowRefusal
{
    Invalid,
    NotFound,
    Taken,
}

public sealed record ProjectSummary(Guid Id, string Key, string Name, string RequestRepository, string RequestLabel);

public sealed record ProjectDetails(
    Guid Id,
    string Key,
    string Name,
    RequestProviderBinding Requests,
    CodeProviderBinding Code,
    IReadOnlyList<PhaseDetails> Phases,
    IReadOnlyList<AgentDetails> Agents,
    IReadOnlyList<string> PackageHosts);

public sealed record PhaseDetails(
    PhaseName Name,
    int Position,
    Pattern Pattern,
    Guid CastAgentId,
    Gate Gate,
    Sandbox Sandbox,
    string Instructions,
    IReadOnlyList<Guid> Panel,
    int? DiscussionRounds,
    int? FixRounds);

public sealed record AgentDetails(
    Guid Id,
    string Name,
    AgentRole Role,
    string Instructions,
    Vendor Vendor,
    string Model,
    AgentRegistrationState Registration,
    string? RegistrationRefusedBecause);

[JsonConverter(typeof(JsonStringEnumConverter<AgentRegistrationState>))]
public enum AgentRegistrationState
{
    Pending,
    Registered,
    Refused,
}

[JsonConverter(typeof(JsonStringEnumConverter<PhaseName>))]
public enum PhaseName
{
    Triage,
    Spec,
    Plan,
    Implement,
    Review,
    Integrate,
}

[JsonConverter(typeof(JsonStringEnumConverter<Pattern>))]
public enum Pattern
{
    Solo,
    Panel,
    ReviewAndTriage,
}

[JsonConverter(typeof(JsonStringEnumConverter<PatternStep>))]
public enum PatternStep
{
    Solo,
    Panel,
    Synthesis,
    Comment,
    Revision,
    Triage,
}

[JsonConverter(typeof(JsonStringEnumConverter<Gate>))]
public enum Gate
{
    Auto,
    Approve,
    ReviewAfterwards,
}

[JsonConverter(typeof(JsonStringEnumConverter<Sandbox>))]
public enum Sandbox
{
    ReadOnly,
    OwnBranch,
    IntegrationBranch,
    ReadOnlyOnItsBranch,
}

[JsonConverter(typeof(JsonStringEnumConverter<AgentRole>))]
public enum AgentRole
{
    Triager,
    Lead,
    Builder,
    Planner,
    Reviewer,
    Integrator,
}

[JsonConverter(typeof(JsonStringEnumConverter<Vendor>))]
public enum Vendor
{
    Anthropic,
}
