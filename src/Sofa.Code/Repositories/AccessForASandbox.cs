using Sofa.Contracts.Code;

namespace Sofa.Code.Repositories;

public sealed record AccessForASandbox(RepositoryAccess Access, IReadOnlyDictionary<string, string> Permissions, bool ChecksOutItsBranch = false);
