using System.Text.Json.Serialization;

namespace Sofa.Contracts.Execution;

[JsonConverter(typeof(JsonStringEnumConverter<RefusedAs>))]
public enum RefusedAs
{
    SignInAgain,
    AgentNotRegistered,
    ApiKeyUnavailable,
    NoRepositoryToken,
    LeftItsSandbox,
}
