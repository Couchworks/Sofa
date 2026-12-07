using Sofa.Contracts.Notices;

namespace Sofa.AppGateway.Notices;

public sealed record NamedUsageRow(Guid? Id, string Name, UsageFigures Figures);
