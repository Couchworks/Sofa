using Sofa.Contracts.Notices;

namespace Sofa.Notices.Usage;

public sealed record UsageSubject(UsageBreakdown By, Guid Id, string Name)
{
    public static UsageSubject Of(UsageBreakdown by, Guid id) => new(by, id, "");

    public static UsageSubject Named(UsageBreakdown by, string name) => new(by, Guid.Empty, name);
}
