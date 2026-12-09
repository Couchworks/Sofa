using System.Threading.Channels;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Records;
using Sofa.Execution.Workers.Codex;
using Sofa.Execution.Workers;
using Wolverine;

namespace Sofa.Execution.Runs;

public sealed class TranscriptToRecords : IAsyncDisposable
{
    private const int MostLinesAtOnce = 100;

    private readonly Channel<string> _lines = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
    private readonly Run _run;
    private readonly IReadOnlyList<string> _toolsAllowed;
    private readonly IServiceScopeFactory _scopes;
    private readonly Task _sent;

    public TranscriptToRecords(Run run, IServiceScopeFactory scopes)
    {
        _run = run;
        _toolsAllowed = run.Vendor == Vendor.OpenAI ? CodexCommand.ToolsAllowedIn(run.Sandbox) : SandboxTools.AllowedIn(run.Sandbox);
        _scopes = scopes;
        _sent = SendAsTheyComeAsync();
    }

    public void Add(string line) => _lines.Writer.TryWrite(SecretScrubbing.ScrubLine(line));

    public async ValueTask DisposeAsync()
    {
        _lines.Writer.TryComplete();
        await _sent;
    }

    private async Task SendAsTheyComeAsync()
    {
        var nextLine = 1;
        while (await _lines.Reader.WaitToReadAsync())
        {
            var batch = new List<string>();
            while (batch.Count < MostLinesAtOnce && _lines.Reader.TryRead(out var line))
            {
                batch.Add(line);
            }

            await using var scope = _scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IMessageBus>()
                .SendAsync(new AppendTranscript(_run.Id, _run.WorkspaceId, nextLine, batch, _toolsAllowed, _run.Vendor ?? Vendor.Anthropic, _run.Model));
            nextLine += batch.Count;
        }
    }
}
