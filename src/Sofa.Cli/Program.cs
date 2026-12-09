using Sofa.Cli;

const string Usage = """
    Usage:
      sofa runner login <runner> [--vendor anthropic|openai]    sign a subscription Runner in, in a Worker container on its own volume
      sofa runner status <runner> [--vendor anthropic|openai]   check a subscription Runner's sign-in again and tell Sofa

    <runner> is the Runner's id, as the Runners page in Sofa shows it. Its vendor is the Runner's own; --vendor only checks it.
    An OpenAI Runner signs in with Codex's device code, which must be on in ChatGPT's security settings.
    SOFA_EXECUTION          Execution's address on this box (default http://localhost:5005)
    SOFA_WORKER_IMAGE       Claude Code's Worker image (default sofa-worker)
    SOFA_CODEX_WORKER_IMAGE Codex's Worker image (default sofa-worker-codex)
    """;

const string DefaultExecution = "http://localhost:5005";
const string DefaultWorkerImage = "sofa-worker";
const string DefaultCodexWorkerImage = "sofa-worker-codex";

if (RunnerCommand.Parse(args) is not { } command)
{
    Console.Error.WriteLine(Usage);
    return 2;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, stop) =>
{
    stop.Cancel = true;
    cancellation.Cancel();
};

var executionAddress = Environment.GetEnvironmentVariable("SOFA_EXECUTION") is { Length: > 0 } configured ? configured : DefaultExecution;
var images = new WorkerImages(
    Environment.GetEnvironmentVariable("SOFA_WORKER_IMAGE") is { Length: > 0 } claudeCodes ? claudeCodes : DefaultWorkerImage,
    Environment.GetEnvironmentVariable("SOFA_CODEX_WORKER_IMAGE") is { Length: > 0 } codexs ? codexs : DefaultCodexWorkerImage);
using var execution = new HttpClient { BaseAddress = new Uri(executionAddress) };
var signIn = new RunnerSignIn(execution, new DockerOnThisBox(), Console.Out, images);

return command.Command == "login"
    ? await signIn.LoginAsync(command.Runner, inATerminal: !Console.IsInputRedirected && !Console.IsOutputRedirected, cancellation.Token, command.Vendor)
    : await signIn.CheckAsync(command.Runner, cancellation.Token, command.Vendor);
