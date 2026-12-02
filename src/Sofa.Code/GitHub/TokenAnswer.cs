using Sofa.Contracts.Connections;

namespace Sofa.Code.GitHub;

public sealed record TokenAnswer(InstallationToken? Token, string? Problem);
