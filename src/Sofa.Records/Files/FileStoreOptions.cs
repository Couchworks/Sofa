namespace Sofa.Records.Files;

public sealed class FileStoreOptions
{
    public const string Section = "Records:Files";

    public string Root { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sofa", "records");
}
