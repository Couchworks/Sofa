using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Execution.Levels;

namespace Sofa.UnitTests.Execution.Levels;

public class LevelMappingTests
{
    private static readonly Guid Workspace = Guid.NewGuid();

    [Fact]
    public void A_Workspace_starts_on_Sofas_defaults_Claudes_families_and_OpenAIs_models_flagged_for_API_access()
    {
        Assert.Equal(
            [
                new MappedModel(Vendor.Anthropic, Level.Easy, "haiku", null),
                new MappedModel(Vendor.Anthropic, Level.Medium, "sonnet", null),
                new MappedModel(Vendor.Anthropic, Level.Hard, "opus", null),
                new MappedModel(Vendor.OpenAI, Level.Easy, "gpt-6.1-terra", ReasoningEffort.Low),
                new MappedModel(Vendor.OpenAI, Level.Medium, "gpt-6.1-sol", ReasoningEffort.Medium),
                new MappedModel(Vendor.OpenAI, Level.Hard, "gpt-6-astra", ReasoningEffort.High),
            ],
            LevelMapping.Of([]));
    }

    [Fact]
    public void A_change_replaces_only_its_vendors_Level()
    {
        var raised = new MappedModel(Vendor.OpenAI, Level.Hard, "gpt-6.2-astra", ReasoningEffort.High);

        var mapping = LevelMapping.Of([raised]);

        Assert.Equal(raised, LevelMapping.For(mapping, Vendor.OpenAI, Level.Hard));
        Assert.Equal("opus", LevelMapping.For(mapping, Vendor.Anthropic, Level.Hard).Model);
        Assert.Equal("gpt-6.1-sol", LevelMapping.For(mapping, Vendor.OpenAI, Level.Medium).Model);
    }

    [Theory]
    [InlineData(Vendor.Anthropic, "opus")]
    [InlineData(Vendor.Anthropic, "claude-opus-5-5")]
    [InlineData(Vendor.OpenAI, "gpt-6-astra")]
    [InlineData(Vendor.OpenAI, "gpt-6.1-terra")]
    public void A_Level_maps_to_a_model_its_vendor_names(Vendor vendor, string model)
    {
        Assert.Null(LevelMapping.ProblemWith(new MapLevel(Workspace, vendor, Level.Hard, model, null)));
    }

    [Theory]
    [InlineData(Vendor.Anthropic, "")]
    [InlineData(Vendor.Anthropic, "gpt-6-astra")]
    [InlineData(Vendor.Anthropic, "opus --dangerously-skip-permissions")]
    [InlineData(Vendor.OpenAI, "gpt-6 --yolo")]
    [InlineData(Vendor.OpenAI, "GPT-6")]
    public void Anything_else_is_no_model_of_that_vendor(Vendor vendor, string model)
    {
        Assert.NotNull(LevelMapping.ProblemWith(new MapLevel(Workspace, vendor, Level.Hard, model, null)));
    }

    [Fact]
    public void A_Level_vendor_or_effort_Sofa_doesnt_know_is_refused()
    {
        Assert.NotNull(LevelMapping.ProblemWith(new MapLevel(Workspace, Vendor.OpenAI, (Level)7, "gpt-6-astra", null)));
        Assert.NotNull(LevelMapping.ProblemWith(new MapLevel(Workspace, (Vendor)7, Level.Hard, "gpt-6-astra", null)));
        Assert.NotNull(LevelMapping.ProblemWith(new MapLevel(Workspace, Vendor.OpenAI, Level.Hard, "gpt-6-astra", (ReasoningEffort)7)));
    }
}
