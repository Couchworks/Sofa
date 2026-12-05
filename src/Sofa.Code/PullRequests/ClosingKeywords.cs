using System.Text.RegularExpressions;
using Sofa.Contracts.Flow;

namespace Sofa.Code.PullRequests;

public static partial class ClosingKeywords
{
    public static string? BodyClosing(string? body, string pullRequestRepository, RequestRef issue)
    {
        var written = body ?? "";
        if (Closes(written, pullRequestRepository, issue))
        {
            return null;
        }

        var sameRepository = string.Equals(pullRequestRepository, issue.Repository, StringComparison.OrdinalIgnoreCase);
        var closing = $"Closes {(sameRepository ? "" : issue.Repository)}#{issue.Number}";
        return string.IsNullOrWhiteSpace(written) ? closing : $"{written.TrimEnd()}\n\n{closing}";
    }

    public static string? BodyKeepingOpen(string? body, string pullRequestRepository, RequestRef issue)
    {
        var written = body ?? "";
        if (!Closes(written, pullRequestRepository, issue))
        {
            return null;
        }

        var keptOpen = Keyword().Replace(written, match => Names(match.Groups["issue"].Value, pullRequestRepository, issue) ? "" : match.Value);
        return BlankLines().Replace(keptOpen, "\n\n").Trim().Replace(" \n", "\n");
    }

    public static bool Closes(string body, string pullRequestRepository, RequestRef issue) =>
        Keyword().Matches(body).Any(match => Names(match.Groups["issue"].Value, pullRequestRepository, issue));

    private static bool Names(string reference, string pullRequestRepository, RequestRef issue)
    {
        var match = Reference().Match(reference);
        if (!match.Success || match.Groups["number"].Value != issue.Number.ToString())
        {
            return false;
        }

        var repository = match.Groups["repository"].Success ? match.Groups["repository"].Value : pullRequestRepository;
        return string.Equals(repository, issue.Repository, StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"\b(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\b:?\s+(?<issue>\S+)\s?", RegexOptions.IgnoreCase)]
    private static partial Regex Keyword();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();

    [GeneratedRegex(@"^(?:https://github\.com/(?<repository>[^/\s]+/[^/\s]+)/issues/|(?<repository>[A-Za-z0-9][A-Za-z0-9-]*/[A-Za-z0-9._-]+)?#)(?<number>[0-9]+)\b")]
    private static partial Regex Reference();
}
