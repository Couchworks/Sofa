namespace Sofa.Code.GitHub;

public sealed record Pushed(
    string Repository, string Ref, string Before, string After, bool Created, bool Deleted, string? By, string? DefaultBranch = null)
{
    public bool ToItsDefaultBranch => DefaultBranch is { Length: > 0 } branch && Ref == $"refs/heads/{branch}" && !Deleted;

    public string? Branch => Ref.StartsWith(Pushes.PushRules.Branches, StringComparison.Ordinal) && !Deleted ? Ref[Pushes.PushRules.Branches.Length..] : null;
}
