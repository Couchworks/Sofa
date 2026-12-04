namespace Sofa.Intake.Reports;

public sealed record SofaAddress(Uri Address)
{
    public Uri OfWorkItem(string workItemKey) =>
        new(Address, $"work-items/{Uri.EscapeDataString(workItemKey)}");

    public Uri OfValidationGuide(string rootKey) => new(OfWorkItem(rootKey) + "/validation");
}
