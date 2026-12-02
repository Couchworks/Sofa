namespace Sofa.Code.Repositories;

public abstract record RepositoryTokenAsking
{
    public sealed record Allowed(AccessForASandbox Access, IReadOnlyList<string> AlsoPushes) : RepositoryTokenAsking;

    public sealed record Refused(RepositoryTokenRefusal Refusal, string Why) : RepositoryTokenAsking;
}
