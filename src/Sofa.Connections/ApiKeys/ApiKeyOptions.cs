namespace Sofa.Connections.ApiKeys;

public sealed class ApiKeyOptions
{
    public const string Section = "ApiKeys";

    public string? ExecutionSecret { get; set; }
}
