namespace Sofa.Contracts.Connections;

public sealed record GitHubAppCreationAnswer(string? Problem)
{
    public bool Created => Problem is null;
}
