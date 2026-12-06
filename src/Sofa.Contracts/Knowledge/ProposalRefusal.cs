using System.Text.Json.Serialization;

namespace Sofa.Contracts.Knowledge;

[JsonConverter(typeof(JsonStringEnumConverter<ProposalRefusal>))]
public enum ProposalRefusal
{
    Invalid,
    NotFound,
}
