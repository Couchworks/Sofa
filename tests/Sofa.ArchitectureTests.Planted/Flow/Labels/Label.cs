namespace Sofa.Flow.Labels;

public sealed class Label
{
    public string Name { get; set; } = "";

    public DateTimeOffset? ArchivedAt { get; private set; }

    public void Rename(string name) => Name = name;

    public async Task ArchiveAsync(Func<Task<DateTimeOffset>> now) => ArchivedAt = await now();
}
