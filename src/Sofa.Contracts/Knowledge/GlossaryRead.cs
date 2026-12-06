namespace Sofa.Contracts.Knowledge;

public sealed record GlossaryRead(string Repository, string File, string Commit, string? Text);
