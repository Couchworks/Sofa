using Sofa.Contracts.Code;

namespace Sofa.Execution.Workers;

public sealed record RunSecrets(string RunToken, string? ApiKey, RepositoryToken Repositories);
