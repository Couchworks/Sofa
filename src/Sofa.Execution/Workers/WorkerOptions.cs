namespace Sofa.Execution.Workers;

public sealed class WorkerOptions
{
    public const string Section = "Workers";

    public string Image { get; set; } = "sofa-worker";

    public string CodexImage { get; set; } = "sofa-worker-codex";

    public Uri OpenAIApi { get; set; } = new("https://api.openai.com");

    public string? AgentGatewayAddress { get; set; }

    public string Network { get; set; } = "sofa-workers";

    public string EgressNetwork => $"{Network}-egress";

    public string RelayImage { get; set; } = "nginx:1.27-alpine";

    public TimeSpan LongestRun { get; set; } = TimeSpan.FromHours(2);

    public TimeSpan GraceAfterTheRunEnds { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan RefreshRepositoryTokenBefore { get; set; } = TimeSpan.FromMinutes(10);

    public TimeSpan QueueLooksAgainEvery { get; set; } = TimeSpan.FromSeconds(5);
}
