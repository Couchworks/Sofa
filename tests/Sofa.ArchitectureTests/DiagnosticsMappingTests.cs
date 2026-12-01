namespace Sofa.ArchitectureTests;

public class DiagnosticsMappingTests
{
    [Fact]
    public void diagnostics_live_in_diagnostics_and_are_mapped_by_one_map_diagnostics_in_development_only()
    {
        Assert.Empty(DiagnosticsMapping.In(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_diagnostics_outside_their_folder_or_development_are_the_only_ones_reported()
    {
        Assert.Equal(
        [
            "Sofa.Flow.Agents.AgentDiagnosticsEndpoints maps GET /diagnostics/agents/{agentId:guid} outside Diagnostics/",
            "Sofa.Flow.FlowProgram maps diagnostics by MapRoundTrips, not MapDiagnostics",
            "Sofa.Flow.FlowProgram maps diagnostics outside Development",
        ], DiagnosticsMapping.In(Codebase.Planted));
    }
}
