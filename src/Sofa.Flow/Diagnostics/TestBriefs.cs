using Sofa.Contracts.Flow;
using Sofa.Flow.Projects;

namespace Sofa.Flow.Diagnostics;

public static class TestBriefs
{
    public static string Of(Agent agent, string projectKey, PhaseName phase, string? workItemKey, string task) =>
        $"""
        You are the {agent.Role} of Project {projectKey}, on a test Run of its {phase} Phase{(workItemKey is null ? ", on no Work Item" : $" on Work Item {workItemKey}")}.

        {task.Trim()}

        Read your Work Item with Sofa's read_work_item tool first. When you are done, end the Run with Sofa's finish tool, naming one of the Phase's Outcomes and giving what you did as your Contribution. If you can't go on without a User's answer, end it with Sofa's ask tool instead. Then stop.
        """;
}
