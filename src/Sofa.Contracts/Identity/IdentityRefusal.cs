using System.Text.Json.Serialization;

namespace Sofa.Contracts.Identity;

[JsonConverter(typeof(JsonStringEnumConverter<IdentityRefusal>))]
public enum IdentityRefusal
{
    Invalid,
    NotFound,
    Taken,
    GitHubDidNotAnswer,
}
