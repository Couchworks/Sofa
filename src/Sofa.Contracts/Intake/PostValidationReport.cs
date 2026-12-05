namespace Sofa.Contracts.Intake;

public sealed record PostValidationReport(
    Guid RequestId, string WorkItemKey, ValidationReportKind Kind, string Head, Guid? ByUserId, string? ByGitHubLogin, string? With = null,
    bool AfterItsMerge = false);
