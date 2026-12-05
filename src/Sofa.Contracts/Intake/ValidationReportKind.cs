using System.Text.Json.Serialization;

namespace Sofa.Contracts.Intake;

[JsonConverter(typeof(JsonStringEnumConverter<ValidationReportKind>))]
public enum ValidationReportKind
{
    Accepted,
    Withdrawn,
}
