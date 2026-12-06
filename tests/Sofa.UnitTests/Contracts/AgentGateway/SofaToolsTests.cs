using Sofa.Contracts.AgentGateway;
using Sofa.Contracts.Flow;

namespace Sofa.UnitTests.Contracts.AgentGateway;

public class SofaToolsTests
{
    [Theory]
    [InlineData(Sandbox.ReadOnly)]
    [InlineData(Sandbox.OwnBranch)]
    [InlineData(Sandbox.IntegrationBranch)]
    [InlineData(Sandbox.ReadOnlyOnItsBranch)]
    [InlineData(Sandbox.Showcase)]
    public void Every_Sandbox_allows_reading_the_Work_Item_asking_finishing_and_reading_Knowledge(Sandbox sandbox)
    {
        Assert.Equal(["read_work_item", "ask", "finish", "read_glossary", "list_decisions", "read_decision"],
            SofaTools.AllowedIn(sandbox).Select(tool => tool.Name));
    }

    [Theory]
    [InlineData(Sandbox.ReadOnly)]
    [InlineData(Sandbox.Showcase)]
    public void Every_Brief_lists_the_Work_Items_tools_and_leaves_Knowledges_to_a_Project_keeping_it(Sandbox sandbox)
    {
        Assert.Equal(["read_work_item", "ask", "finish"], SofaTools.ListedInEveryBrief(sandbox).Select(tool => tool.Name));
    }

    [Fact]
    public void Claude_Code_names_Sofas_tools_after_its_MCP_server()
    {
        Assert.Equal("mcp__sofa__finish", SofaTools.Finish.AsClaudeCodeNamesIt);
    }

    [Fact]
    public void The_test_tool_of_slice_6_is_gone()
    {
        Assert.DoesNotContain(SofaTools.All, tool => tool.Name == "end_test_run");
    }
}
