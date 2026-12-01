namespace Sofa.ArchitectureTests;

public static class ContractFolders
{
    private const string Answer = "Answer";

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var published = PublishedEvent.In(codebase).ToList();
        var events = published.Select(@event => @event.Event.FullName).ToHashSet();
        var publishedElsewhere = published
            .Where(@event => Codebase.ContractsFolderOf(@event.Event) is { } folder && folder != @event.Publisher)
            .Select(@event => $"{@event.Event.FullName} is published by {@event.Publisher}");
        var handledElsewhere = HandledMessage.In(codebase)
            .Where(handled => Codebase.IsContract(handled.Message)
                && !events.Contains(handled.Message.FullName)
                && !handled.Message.Name.EndsWith(Answer, StringComparison.Ordinal)
                && Codebase.ContractsFolderOf(handled.Message) != handled.Service)
            .Select(handled => $"{handled.Message.FullName} is handled by {handled.Service}");
        return [.. publishedElsewhere.Concat(handledElsewhere).Distinct().Order(StringComparer.Ordinal)];
    }
}
