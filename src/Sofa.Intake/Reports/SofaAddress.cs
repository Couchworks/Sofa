namespace Sofa.Intake.Reports;

public sealed record SofaAddress(Uri Address)
{
    public Uri OfWorkItem(string workItemKey) =>
        new(Address, $"work-items/{Uri.EscapeDataString(workItemKey)}");
}
