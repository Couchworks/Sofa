namespace Sofa.ArchitectureTests;

public class EventExchangesTests
{
    [Fact]
    public void every_published_event_has_its_exchange_in_sofa_events()
    {
        Assert.Empty(EventExchanges.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_event_published_to_an_unnamed_exchange_is_the_only_one_reported()
    {
        Assert.Equal(
            ["Sofa.Contracts.Code.BranchPushed is published by Code to branch-pushed, which SofaEvents doesn't name after it"],
            EventExchanges.In(Codebase.Planted));
    }
}
