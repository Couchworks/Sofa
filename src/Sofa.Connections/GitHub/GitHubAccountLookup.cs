namespace Sofa.Connections.GitHub;

public sealed record GitHubAccountLookup(long Id, string Login, string Type)
{
    public const string PersonalAccount = "User";

    public bool IsPersonal => Type == PersonalAccount;
}
