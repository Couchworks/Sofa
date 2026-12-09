using System.Text.RegularExpressions;
using Sofa.Contracts.Flow;
using Sofa.Flow.WorkItems;

namespace Sofa.Flow.Projects;

public static partial class ProjectRules
{
    public const int LongestKey = 10;
    public const int LongestName = 100;
    public const int LongestLabel = 50;
    public const int LongestRepository = 140;
    public const int LongestInstructions = 20_000;
    public const int MostPackageHosts = 20;
    public const int LongestHostName = 253;
    public const int LongestEnvironment = 255;
    public const string NewProjectsPreviewEnvironment = "preview";
    public const string DefaultDecisionsFolder = "docs/adr/";
    public const string DefaultGlossaryFile = "CONTEXT.md";
    public const int LongestPath = 255;
    public const int LargestPanel = 5;
    public const int MostDiscussionRounds = 3;
    public const int MostFixRounds = 3;

    public static string NormalizeKey(string? key) => (key ?? "").Trim().ToUpperInvariant();

    public static (IReadOnlyList<string> Hosts, string? Problem) PackageHostsOf(IReadOnlyList<string>? hosts)
    {
        var normalized = (hosts ?? []).Select(host => (host ?? "").Trim().ToLowerInvariant()).Distinct().ToList();
        if (normalized.Count > MostPackageHosts)
        {
            return ([], $"A Project lists at most {MostPackageHosts} package hosts.");
        }

        return normalized.FirstOrDefault(host => !IsHostName(host)) is { } wrong
            ? ([], $"'{wrong}' is no host name: a package host is named exactly, such as npm.pkg.github.com, with no wildcard, port, scheme or address.")
            : (normalized, null);
    }

    public static (string? Environment, string? Problem) PreviewEnvironmentOf(string? environment) =>
        environment?.Trim() switch
        {
            null or "" => (null, null),
            { Length: > LongestEnvironment } => (null, $"A Preview environment is named in at most {LongestEnvironment} characters, as on GitHub."),
            var named => (named, null),
        };

    public static (KnowledgeBinding? Knowledge, string? Problem) KnowledgeOf(
        SetKnowledge command, CodeProviderBinding code, IReadOnlyList<string> repositoriesTheConnectionReaches)
    {
        if (!command.Keeps)
        {
            return (null, null);
        }

        var repository = string.IsNullOrWhiteSpace(command.Repository) ? code.Repositories[0] : command.Repository.Trim();
        if (!IsRepository(repository))
        {
            return (null, "Knowledge lives in one Repository, named as owner/name.");
        }

        if (repositoriesTheConnectionReaches.FirstOrDefault(name => name.Equals(repository, StringComparison.OrdinalIgnoreCase)) is not { } reached)
        {
            return (null, $"The Connection doesn't reach {repository}.");
        }

        var folder = string.IsNullOrWhiteSpace(command.DecisionsFolder) ? DefaultDecisionsFolder : command.DecisionsFolder.Trim();
        if (!IsPathInARepository(folder.TrimEnd('/')))
        {
            return (null, $"The decisions folder is a folder inside the Repository, such as {DefaultDecisionsFolder}.");
        }

        var glossary = string.IsNullOrWhiteSpace(command.GlossaryFile) ? DefaultGlossaryFile : command.GlossaryFile.Trim();
        return IsPathInARepository(glossary)
            ? (new KnowledgeBinding(code.ConnectionId, reached, $"{folder.TrimEnd('/')}/", glossary), null)
            : (null, $"The glossary file is a file inside the Repository, such as {DefaultGlossaryFile}.");
    }

    private static bool IsPathInARepository(string path) =>
        path.Length is > 0 and <= LongestPath && path.Split('/').All(segment => PathSegment().IsMatch(segment) && segment is not ("." or ".."));

    private static bool IsHostName(string host) =>
        host.Length <= LongestHostName && HostName().IsMatch(host) && !host.Split('.')[^1].All(char.IsAsciiDigit);

    public static string? KeyProblem(string normalizedKey) =>
        Key().IsMatch(normalizedKey)
            ? null
            : $"A Project's key is 2 to {LongestKey} letters and digits, starting with a letter, such as DEMO.";

    public static string? NameProblem(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "A Project needs a name."
        : name.Trim().Length > LongestName ? $"A Project's name has at most {LongestName} characters."
        : null;

    public static string? BindingShapeProblem(RequestProviderBinding? requests, CodeProviderBinding? code)
    {
        if (requests is null || code is null)
        {
            return "A Project is bound to a Request Provider and a Code Provider.";
        }

        if (string.IsNullOrWhiteSpace(requests.Label) || requests.Label.Trim().Length > LongestLabel)
        {
            return $"The label that marks issues for Sofa has 1 to {LongestLabel} characters.";
        }

        if (!IsRepository(requests.Repository))
        {
            return "Requests come from one Repository, named as owner/name.";
        }

        if (code.Repositories is not { Count: > 0 } || !code.Repositories.All(IsRepository))
        {
            return "Code lives in one or more Repositories, each named as owner/name.";
        }

        return code.Repositories.Distinct(StringComparer.OrdinalIgnoreCase).Count() == code.Repositories.Count
            ? null
            : "Each Repository of the Code Provider is named once.";
    }

    public static (RequestProviderBinding? Requests, CodeProviderBinding? Code, string? Problem) AsTheConnectionsNameThem(
        RequestProviderBinding requests,
        CodeProviderBinding code,
        IReadOnlyDictionary<Guid, IReadOnlyList<string>> repositoriesEachConnectionReaches)
    {
        string? Reached(Guid connectionId, string repository) =>
            repositoriesEachConnectionReaches.TryGetValue(connectionId, out var reached)
                ? reached.FirstOrDefault(name => name.Equals(repository.Trim(), StringComparison.OrdinalIgnoreCase))
                : null;

        if (Reached(requests.ConnectionId, requests.Repository) is not { } requestRepository)
        {
            return (null, null, $"The Connection doesn't reach {requests.Repository.Trim()}.");
        }

        var codeRepositories = new List<string>();
        foreach (var repository in code.Repositories)
        {
            if (Reached(code.ConnectionId, repository) is not { } reached)
            {
                return (null, null, $"The Connection doesn't reach {repository.Trim()}.");
            }

            codeRepositories.Add(reached);
        }

        return (requests with { Repository = requestRepository, Label = requests.Label.Trim() },
            code with { Repositories = codeRepositories },
            null);
    }

    public static string? AgentProblem(string? instructions, Level level, Vendor? pinnedVendor) =>
        instructions is null || instructions.Length > LongestInstructions
            ? $"An Agent's instructions have at most {LongestInstructions} characters."
            : !Enum.IsDefined(level) ? "An Agent's Level is Easy, Medium or Hard."
            : pinnedVendor is { } vendor && !Enum.IsDefined(vendor) ? $"Sofa knows no such vendor; it knows {VendorsKnown}."
            : null;

    public static IReadOnlyList<Vendor> VendorOrderOf(IReadOnlyList<Vendor> named) =>
        [.. named.Concat(Enum.GetValues<Vendor>()).Distinct()];

    public static string? VendorOrderProblem(IReadOnlyList<Vendor> order) =>
        order.Any(vendor => !Enum.IsDefined(vendor))
            ? $"Sofa knows no such vendor; it knows {VendorsKnown}."
            : order.Distinct().Count() < order.Count ? "A Project's vendor order names each vendor once."
            : null;

    private static string VendorsKnown => string.Join(" and ", Enum.GetValues<Vendor>());

    public static string? InstructionsProblem(string instructions) =>
        instructions.Length > LongestInstructions ? $"A Phase's instructions have at most {LongestInstructions} characters." : null;

    public static string? PhaseProblem(
        string projectKey, Pattern pattern, ConfigurePhase command, IReadOnlyCollection<Guid> projectsAgents)
    {
        if (command.Phase == PhaseName.Validate)
        {
            return "Validate has no Runs to configure; a Project's Validation mode decides how its work reaches the main branch.";
        }

        var panel = command.Panel ?? [];
        if (!panel.Append(command.CastAgentId).All(projectsAgents.Contains))
        {
            return $"Only Project {projectKey}'s own Agents are cast in its Phases.";
        }

        if (command.Instructions is { } instructions && InstructionsProblem(instructions) is { } instructionsProblem)
        {
            return instructionsProblem;
        }

        if (pattern == Pattern.Solo && panel.Count > 0)
        {
            return $"{command.Phase} runs Solo: it has no Panel.";
        }

        if (pattern != Pattern.Solo && command.Panel is not null && PanelProblem(panel) is { } panelProblem)
        {
            return panelProblem;
        }

        return DiscussionRoundsProblem(command.Phase, command.DiscussionRounds) ?? FixRoundsProblem(command.Phase, command.FixRounds);
    }

    private static string? PanelProblem(IReadOnlyList<Guid> panel) =>
        panel.Count < FlowOfAProject.SmallestPanel ? "A Panel keeps at least two Agents."
        : panel.Count > LargestPanel ? "A Panel has at most five Agents."
        : panel.Distinct().Count() != panel.Count ? "An Agent sits in a Panel once."
        : null;

    private static string? DiscussionRoundsProblem(PhaseName phase, int? rounds) =>
        rounds is not { } given ? null
        : phase != PhaseName.Plan ? "Only Plan has Discussion rounds."
        : given is < 0 or > MostDiscussionRounds ? $"Plan's Discussion runs 0 to {MostDiscussionRounds} rounds."
        : null;

    private static string? FixRoundsProblem(PhaseName phase, int? rounds) =>
        rounds is not { } given ? null
        : phase != PhaseName.Review ? "Only Review has fix rounds."
        : given is < 0 or > MostFixRounds ? $"Review gives 0 to {MostFixRounds} fix rounds."
        : null;

    private static bool IsRepository(string? repository) =>
        repository is not null && repository.Trim().Length <= LongestRepository && Repository().IsMatch(repository.Trim());

    [GeneratedRegex("^[A-Z][A-Z0-9]{1,9}$")]
    private static partial Regex Key();

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9-]*/[A-Za-z0-9._-]+$")]
    private static partial Regex Repository();

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex PathSegment();

    [GeneratedRegex("^([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\\.)+[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$")]
    private static partial Regex HostName();
}
