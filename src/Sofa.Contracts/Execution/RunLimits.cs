namespace Sofa.Contracts.Execution;

public static class RunLimits
{
    public const int DefaultRetryLimit = 2;
    public const int MostRetries = 10;
    public const int LongestBrief = 100_000;
    public const int LongestContribution = 200_000;
    public const int LongestQuestion = 4_000;
    public const int MostAttachments = 10;
    public const long LargestAttachment = 10 * 1024 * 1024;
}
