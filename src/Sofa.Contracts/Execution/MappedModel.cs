using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record MappedModel(Vendor Vendor, Level Level, string Model, ReasoningEffort? ReasoningEffort);
