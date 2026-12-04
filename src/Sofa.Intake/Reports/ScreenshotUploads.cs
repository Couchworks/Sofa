using Sofa.Contracts.Flow;
using Sofa.Intake.GitHub;

namespace Sofa.Intake.Reports;

public sealed class ScreenshotUploads
{
    private static readonly IReadOnlyDictionary<string, Uri> NoneWhileGitHubRefusesAnInstallationsToken = new Dictionary<string, Uri>();

    public Task<IReadOnlyDictionary<string, Uri>> UploadAsync(IssueRef issue, ValidationGuide guide, CancellationToken cancellation) =>
        Task.FromResult(NoneWhileGitHubRefusesAnInstallationsToken);
}
