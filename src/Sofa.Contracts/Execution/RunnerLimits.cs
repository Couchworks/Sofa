using Sofa.Contracts.Flow;

namespace Sofa.Contracts.Execution;

public static class RunnerLimits
{
    public const int DefaultRunsAtOnce = 2;
    public const int MostRunsAtOnce = 20;
    public const int LongestName = 100;
    public const int RunsAtOnceOfASignInWhoseRefreshTokenRotates = 1;

    public static int? FixedRunsAtOnce(RunnerKind kind, Vendor vendor) =>
        kind == RunnerKind.Subscription && vendor == Vendor.OpenAI ? RunsAtOnceOfASignInWhoseRefreshTokenRotates : null;

    public static int DefaultRunsAtOnceOf(RunnerKind kind, Vendor vendor) => FixedRunsAtOnce(kind, vendor) ?? DefaultRunsAtOnce;
}
