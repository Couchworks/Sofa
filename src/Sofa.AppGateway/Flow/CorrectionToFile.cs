namespace Sofa.AppGateway.Flow;

public sealed record CorrectionToFile(string? WhatToChange, IReadOnlyList<int>? FailedChecks);
