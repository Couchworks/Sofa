namespace Sofa.Flow.Labels;

public sealed class CodeBranches(HttpClient code)
{
    public Task<string> LabelledAsync(CancellationToken cancellation) => code.GetStringAsync("/branches?labelled", cancellation);
}
