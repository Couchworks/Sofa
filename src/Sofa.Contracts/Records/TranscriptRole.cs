using System.Text.Json.Serialization;

namespace Sofa.Contracts.Records;

[JsonConverter(typeof(JsonStringEnumConverter<TranscriptRole>))]
public enum TranscriptRole
{
    User,
    Assistant,
    System,
}
