namespace Sofa.Contracts.Intake;

public sealed record FileCorrection(
    Guid WorkspaceId, Guid CorrectedRequestId, string CorrectedKey, string WhatToChange, IReadOnlyList<string> FailedChecks, Guid ByUserId);
