using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Intake;

public sealed record PostReport(Guid RequestId, string WorkItemKey, PhaseName Phase, string Summary, string Detail, bool OfAChild = false, ValidationGuide? Guide = null, bool OfAFollowUp = false);
