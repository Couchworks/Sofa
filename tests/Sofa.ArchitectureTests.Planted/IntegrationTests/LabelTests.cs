using Npgsql;

namespace Sofa.IntegrationTests;

public sealed class LabelTests
{
    public Task<string> A_label_arrives_eventually() => Eventually.EventuallyAsync(() => Task.FromResult<string?>("sofa"));

    public async Task A_label_arrives_after_a_while()
    {
        await Task.Delay(TimeSpan.FromSeconds(1));
    }

    public string A_labels_row() => new NpgsqlConnection("Host=localhost").ConnectionString;
}
