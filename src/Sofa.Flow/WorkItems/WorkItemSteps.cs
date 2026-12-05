namespace Sofa.Flow.WorkItems;

public sealed record WorkItemSteps(WorkItem WorkItem, IReadOnlyList<FlowStep> Steps);
