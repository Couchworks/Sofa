using System.Text.Json.Serialization;

namespace Sofa.Contracts.Knowledge;

[JsonConverter(typeof(JsonStringEnumConverter<ProposalState>))]
public enum ProposalState
{
    Proposed,
    Accepted,
    Rejected,
    Published,
}
