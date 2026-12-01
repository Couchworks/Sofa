namespace Sofa.ArchitectureTests;

public class AccessPoliciesTests
{
    [Fact]
    public void every_app_gateway_endpoint_carries_an_access_policy()
    {
        Assert.Empty(AccessPolicies.MissingIn(Codebase.Sofa));
    }

    [Fact]
    public void the_planted_endpoint_mapped_on_a_group_with_no_access_policy_is_the_only_one_reported()
    {
        Assert.Equal(
            ["Sofa.AppGateway.Labels.LabelEndpoints maps GET /labels with no access policy"],
            AccessPolicies.MissingIn(Codebase.Planted));
    }
}
