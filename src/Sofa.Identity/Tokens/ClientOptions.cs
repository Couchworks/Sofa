namespace Sofa.Identity.Tokens;

public sealed class ClientOptions
{
    public const string Section = "Identity";

    public Uri? Issuer { get; set; }

    public List<Uri> WebClientOrigins { get; set; } = [];

    public string? ExecutionClientSecret { get; set; }
}
