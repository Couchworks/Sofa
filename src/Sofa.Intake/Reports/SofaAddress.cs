namespace Sofa.Intake.Reports;

public sealed record SofaAddress(Uri Address)
{
    public Uri OfWorkItem(string projectKey, string workItemKey) =>
        new(Address, $"projects/{Uri.EscapeDataString(projectKey)}/work-items/{Uri.EscapeDataString(workItemKey)}");
}
