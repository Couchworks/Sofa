using Sofa.Contracts.Flow;

namespace Sofa.Cli;

public sealed record WorkerImages(string ClaudeCode, string Codex)
{
    public string Of(Vendor vendor) => vendor == Vendor.OpenAI ? Codex : ClaudeCode;
}
