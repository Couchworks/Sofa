namespace Sofa.Flow.Projects;

public sealed class CodeBranches(HttpClient code)
{
    public Task<string> OfAsync(string project, CancellationToken cancellation) => code.GetStringAsync($"/branches?project={project}", cancellation);
}
