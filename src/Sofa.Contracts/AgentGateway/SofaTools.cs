using Sofa.Contracts.Flow;

namespace Sofa.Contracts.AgentGateway;

public static class SofaTools
{
    public const string Server = "sofa";
    public const string McpPath = "/mcp";
    public const string ReadWorkItemName = "read_work_item";
    public const string AskName = "ask";
    public const string FinishName = "finish";
    public const string ReadGlossaryName = "read_glossary";
    public const string ListDecisionsName = "list_decisions";
    public const string ReadDecisionName = "read_decision";

    public static readonly SofaTool ReadWorkItem = new(
        ReadWorkItemName,
        "reads this Run's Work Item: its Request as it is now on the issue, the Contributions of earlier Runs, and its Questions with their answers; call it first, and read every part of a Work Item that reads in parts");

    public static readonly SofaTool Ask = new(
        AskName,
        "ends this Run with a Question for a User, when you can't go on without their answer; a new Run reads the answer, so stop once it's asked");

    public static readonly SofaTool Finish = new(
        FinishName,
        "ends this Run with one of its Phase's Outcomes and your Contribution in Markdown, with files from your working directory attached, such as screenshots; call it once, last, and stop");

    public static readonly SofaTool ReadGlossary = new(
        ReadGlossaryName,
        "reads the Project's glossary as it is on the main branch: its Terms, each with its definition and the words to avoid");

    public static readonly SofaTool ListDecisions = new(
        ListDecisionsName,
        "lists the Project's decisions as they are on the main branch: each one's number, title and whether a later one supersedes it");

    public static readonly SofaTool ReadDecision = new(
        ReadDecisionName,
        "reads one of the Project's decisions, by its number, as it is on the main branch");

    public static IReadOnlyList<SofaTool> Knowledge { get; } = [ReadGlossary, ListDecisions, ReadDecision];

    public static IReadOnlyList<SofaTool> All { get; } = [ReadWorkItem, Ask, Finish, .. Knowledge];

    public static IReadOnlyList<SofaTool> AllowedIn(Sandbox sandbox) => [.. ListedInEveryBrief(sandbox), .. Knowledge];

    public static IReadOnlyList<SofaTool> ListedInEveryBrief(Sandbox sandbox) => sandbox switch
    {
        Sandbox.ReadOnly or Sandbox.OwnBranch or Sandbox.IntegrationBranch or Sandbox.ReadOnlyOnItsBranch or Sandbox.Showcase => [ReadWorkItem, Ask, Finish],
        _ => throw new ArgumentOutOfRangeException(nameof(sandbox), sandbox, "Sofa knows no such Sandbox."),
    };
}
