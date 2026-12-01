namespace Sofa.ArchitectureTests;

public static class EventExchanges
{
    private const string EventsType = "Sofa.Contracts.SofaEvents";

    public static IReadOnlyList<string> In(Codebase codebase)
    {
        var exchanges = codebase.ConstantsOf(EventsType);
        return
        [
            .. PublishedEvent.In(codebase)
                .Where(published => !(exchanges.TryGetValue(published.Event.Name, out var exchange) && exchange == published.Exchange))
                .Select(published => $"{published.Event.FullName} is published by {published.Publisher} to {published.Exchange ?? "an exchange"}, which SofaEvents doesn't name after it")
                .Distinct()
                .Order(StringComparer.Ordinal),
        ];
    }
}
