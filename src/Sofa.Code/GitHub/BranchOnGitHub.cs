namespace Sofa.Code.GitHub;

public sealed record BranchOnGitHub(string? Ref, RepositoryOfBranchOnGitHub? Repo, string? Sha = null);
