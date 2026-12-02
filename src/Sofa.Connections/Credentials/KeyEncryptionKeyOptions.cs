namespace Sofa.Connections.Credentials;

public sealed class KeyEncryptionKeyOptions
{
    public const string Section = "Credentials";

    public const int MinimumSecretLength = 32;

    public string KeyEncryptionKey { get; set; } = "";

    public List<string> RetiredKeyEncryptionKeys { get; set; } = [];
}
