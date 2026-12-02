using Sofa.Contracts.Flow;

namespace Sofa.UnitTests.Contracts.Flow;

public class PlannedChildrenTests
{
    private static PlannedChild Child(string title, params int[] blockedBy) =>
        new(title, $"What {title} covers.", ["The settings page opens from the header."], blockedBy);

    [Fact]
    public void A_plan_lists_its_children_each_blocked_by_others_of_the_same_list()
    {
        Assert.Null(PlannedChildren.ProblemWith([Child("Settings page"), Child("Theme switch", 1), Child("Font size", 1, 2)]));
        Assert.Null(PlannedChildren.ProblemWith([]));
    }

    [Fact]
    public void A_plan_whose_children_block_each_other_in_a_cycle_is_refused_naming_it()
    {
        var problem = PlannedChildren.ProblemWith([Child("Settings page", 3), Child("Theme switch", 1), Child("Font size", 2)]);

        Assert.Equal("Children 1, 3 and 2 block each other in a cycle: 1 is blocked by 3, 3 by 2 and 2 by 1. No child can start before those blocking it are done, so take out a Block.", problem);
    }

    [Fact]
    public void A_child_blocked_by_itself_is_a_cycle()
    {
        Assert.Equal("Child 2 is blocked by itself. No child can start before those blocking it are done, so take out a Block.",
            PlannedChildren.ProblemWith([Child("Settings page"), Child("Theme switch", 2)]));
    }

    [Fact]
    public void A_child_is_blocked_only_by_children_of_the_same_list()
    {
        Assert.Equal("Child 2 is blocked by 4, but the plan lists 2 children: name those blocking it by their place in the list, from 1 to 2.",
            PlannedChildren.ProblemWith([Child("Settings page"), Child("Theme switch", 4)]));
        Assert.NotNull(PlannedChildren.ProblemWith([Child("Settings page"), Child("Theme switch", 0)]));
    }

    [Fact]
    public void Each_child_has_a_title_and_what_it_covers_within_their_limits()
    {
        Assert.NotNull(PlannedChildren.ProblemWith([new PlannedChild(" ", "Covers it.")]));
        Assert.NotNull(PlannedChildren.ProblemWith([new PlannedChild(new string('t', PlannedChildren.LongestTitle + 1), "Covers it.")]));
        Assert.NotNull(PlannedChildren.ProblemWith([new PlannedChild("Settings page", " ")]));
        Assert.NotNull(PlannedChildren.ProblemWith([new PlannedChild("Settings page", "Covers it.", [" "])]));
        Assert.NotNull(PlannedChildren.ProblemWith([.. Enumerable.Range(1, PlannedChildren.MostChildren + 1).Select(n => Child($"Child {n}"))]));
        Assert.Null(PlannedChildren.ProblemWith([new PlannedChild("Settings page", "Covers it.")]));
    }

    [Fact]
    public void A_plan_of_two_children_or_more_splits_its_Work_Item()
    {
        Assert.False(PlannedChildren.Split([]));
        Assert.False(PlannedChildren.Split([Child("Settings page")]));
        Assert.True(PlannedChildren.Split([Child("Settings page"), Child("Theme switch")]));
    }
}
