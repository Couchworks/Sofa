namespace Sofa.Flow.Labels;

public sealed class LabelsClient(HttpClient labels)
{
    public Task<string> NamesAsync(CancellationToken cancellation) => labels.GetStringAsync("/labels", cancellation);
}
