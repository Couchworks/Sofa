namespace Sofa.Intake.GitHub;

public sealed record GitHubAccountInPayload(long Id, string Login, string? Type)
{
    public bool IsBot => Type == "Bot";
}
