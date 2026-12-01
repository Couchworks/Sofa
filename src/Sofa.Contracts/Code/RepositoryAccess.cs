using System.Text.Json.Serialization;

namespace Sofa.Contracts.Code;

[JsonConverter(typeof(JsonStringEnumConverter<RepositoryAccess>))]
public enum RepositoryAccess
{
    Read,
    PushItsOwnBranch,
}
