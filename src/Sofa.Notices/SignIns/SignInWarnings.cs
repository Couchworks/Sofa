namespace Sofa.Notices.SignIns;

public static class SignInWarnings
{
    public static readonly TimeSpan WarnBefore = TimeSpan.FromDays(3);

    public static bool EndsSoon(RunnerSignIn signIn, DateTimeOffset now) =>
        signIn is { SignedIn: true, EndsAt: { } endsAt } && endsAt - now <= WarnBefore;

    public static bool RefusesRuns(RunnerSignIn signIn) => signIn is { SignedIn: false, RefusedARunAt: not null };

    public static string SignInCommand(Guid runnerId) => $"sofa runner login {runnerId}";
}
