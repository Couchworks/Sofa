namespace Sofa.Identity.Setup;

public sealed record SetupRequest(
    string SetupCode, string Name, string Email, string Password, string WorkspaceName, string TeamName);
