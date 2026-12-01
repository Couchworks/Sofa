namespace Sofa.Contracts.Identity;

public sealed record TeamAnswer(IdentityRefusal? Refusal, string? Problem)
{
    public static TeamAnswer Done { get; } = new(null, null);

    public static TeamAnswer Refused(IdentityRefusal refusal, string problem) => new(refusal, problem);
}
