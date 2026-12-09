using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public sealed record RunnerDetails(
    Guid Id,
    string Name,
    RunnerKind Kind,
    Vendor Vendor,
    RunnerOwner Owner,
    int RunsAtOnce,
    bool HasApiKey,
    string? WorkerVolume,
    SubscriptionSignIn? SignIn,
    bool RunsAtOnceIsFixed);
