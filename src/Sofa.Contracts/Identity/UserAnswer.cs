namespace Sofa.Contracts.Identity;

public sealed record UserAnswer(UserAdded? Added, IdentityRefusal? Refusal, string? Problem)
{
    public static UserAnswer Done(UserAdded added) => new(added, null, null);

    public static UserAnswer Refused(IdentityRefusal refusal, string problem) => new(null, refusal, problem);
}
