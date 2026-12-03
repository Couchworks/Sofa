using Sofa.Intake.Reports;

namespace Sofa.UnitTests.Intake.Reports;

public sealed class SofaAddressTests
{
    [Fact]
    public void A_Work_Item_is_linked_by_its_own_address_under_Sofa_s_public_one() =>
        Assert.Equal(
            new Uri("https://sofa.example.com/work-items/WEB-7"),
            new SofaAddress(new Uri("https://sofa.example.com/")).OfWorkItem("WEB-7"));
}
