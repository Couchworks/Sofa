namespace Sofa.Contracts.Knowledge;

public sealed record ProposalAnswer(ProposalRefusal? Refusal, string? Problem)
{
    public static ProposalAnswer Done { get; } = new(null, null);

    public static ProposalAnswer Refused(ProposalRefusal refusal, string problem) => new(refusal, problem);
}
