using System.Net;
using System.Net.Http.Json;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;

namespace Sofa.Cli;

public sealed class RunnerSignIn(HttpClient execution, IDocker docker, TextWriter output, WorkerImages images)
{
    public const int Done = 0;
    public const int Failed = 1;

    public const string VolumesSofaNames = "sofa-worker-";

    public async Task<int> LoginAsync(string runner, bool inATerminal, CancellationToken cancellation, Vendor? vendorNamed = null)
    {
        if (await SubscriptionRunnerAsync(runner, vendorNamed, cancellation) is not { } toSignIn || !await ImageIsBuiltAsync(toSignIn.Vendor, cancellation))
        {
            return Failed;
        }

        if (!inATerminal)
        {
            await output.WriteLineAsync("Signing in needs a terminal: run `sofa runner login` in one, not through a pipe.");
            return Failed;
        }

        await output.WriteLineAsync(toSignIn.Vendor == Vendor.OpenAI
            ? $"Signing {toSignIn.Name} in. Codex shows a link and a one-time code: open the link, sign in with your ChatGPT plan, and enter the code. "
              + $"Device code login must be on in {DeviceCodeLoginSetting}."
            : $"Signing {toSignIn.Name} in. Claude Code shows a link: open it, sign in with your subscription, and paste the code back here.");
        var exitCode = await docker.RunAttachedToTheTerminalAsync(
            WorkerContainers.SignIn(toSignIn.WorkerVolume!, images.Of(toSignIn.Vendor), toSignIn.Vendor), cancellation);
        if (exitCode != 0)
        {
            await output.WriteLineAsync(toSignIn.Vendor == Vendor.OpenAI
                ? $"Codex's sign-in ended with exit code {exitCode}. If OpenAI refused the device code, turn device code login on in {DeviceCodeLoginSetting}, "
                  + "then run this again. Checking what the volume holds anyway."
                : $"Claude Code's sign-in ended with exit code {exitCode}; checking what the volume holds anyway.");
        }

        return await RecordAsync(toSignIn, cancellation);
    }

    public async Task<int> CheckAsync(string runner, CancellationToken cancellation, Vendor? vendorNamed = null)
    {
        if (await SubscriptionRunnerAsync(runner, vendorNamed, cancellation) is not { } toSignIn || !await ImageIsBuiltAsync(toSignIn.Vendor, cancellation))
        {
            return Failed;
        }

        return await RecordAsync(toSignIn, cancellation);
    }

    private const string DeviceCodeLoginSetting =
        "ChatGPT's security settings (Settings, Security), or for a ChatGPT workspace in its permissions, which its admin sets";

    private async Task<int> RecordAsync(RunnerToSignIn runner, CancellationToken cancellation)
    {
        var (_, status) = await docker.RunAsync(
            WorkerContainers.SignInStatus(runner.WorkerVolume!, images.Of(runner.Vendor), runner.Vendor), cancellation);
        var seen = runner.Vendor == Vendor.OpenAI ? CodexLoginStatus.Read(status.Trim()) : ClaudeAuthStatus.Read(status);
        if (seen is null)
        {
            await output.WriteLineAsync($"{AgentOf(runner.Vendor)} didn't say whether the volume is signed in; nothing was recorded.");
            return Failed;
        }

        using var recorded = await execution.PutAsJsonAsync($"/runners/{runner.Id}/sign-in", seen, cancellation);
        if (!recorded.IsSuccessStatusCode)
        {
            await output.WriteLineAsync($"Execution didn't record the sign-in: it answered {(int)recorded.StatusCode}.");
            return Failed;
        }

        var plan = runner.Vendor == Vendor.OpenAI ? "your ChatGPT plan" : "your subscription";
        await output.WriteLineAsync(seen.SignedIn
            ? $"{runner.Name} is signed in to {plan}{(seen.EndsAt is { } endsAt ? $" until {endsAt:yyyy-MM-dd HH:mm} UTC" : "")}"
              + (runner.Vendor == Vendor.OpenAI ? ", unless a Run refreshes it before then." : ".")
            : $"{runner.Name} is not signed in to {plan}. Run `sofa runner login {runner.Id}` to sign in.");
        return seen.SignedIn ? Done : Failed;
    }

    private static string AgentOf(Vendor vendor) => vendor == Vendor.OpenAI ? "Codex" : "Claude Code";

    private async Task<RunnerToSignIn?> SubscriptionRunnerAsync(string runner, Vendor? vendorNamed, CancellationToken cancellation)
    {
        if (!Guid.TryParse(runner, out var runnerId))
        {
            await output.WriteLineAsync($"'{runner}' is not a Runner's id; the Runners page in Sofa shows the command with it.");
            return null;
        }

        HttpResponseMessage found;
        try
        {
            found = await execution.GetAsync($"/runners/{runnerId}/sign-in", cancellation);
        }
        catch (HttpRequestException unreachable)
        {
            await output.WriteLineAsync($"Couldn't reach Execution at {execution.BaseAddress}: {unreachable.Message} Is Sofa running? Set SOFA_EXECUTION to its address.");
            return null;
        }

        using (found)
        {
            if (found.StatusCode == HttpStatusCode.NotFound)
            {
                await output.WriteLineAsync($"Sofa has no Runner {runnerId}.");
                return null;
            }

            found.EnsureSuccessStatusCode();
            var toSignIn = await found.Content.ReadFromJsonAsync<RunnerToSignIn>(cancellation);
            if (toSignIn is not { Kind: RunnerKind.Subscription, WorkerVolume: { } volume } || !volume.StartsWith(VolumesSofaNames, StringComparison.Ordinal))
            {
                await output.WriteLineAsync($"{toSignIn?.Name ?? runner} is not a subscription Runner, so there is nothing to sign in.");
                return null;
            }

            if (vendorNamed is { } named && named != toSignIn.Vendor)
            {
                await output.WriteLineAsync($"{toSignIn.Name} is an {toSignIn.Vendor} Runner, not an {named} one; nothing was signed in.");
                return null;
            }

            return toSignIn;
        }
    }

    private async Task<bool> ImageIsBuiltAsync(Vendor vendor, CancellationToken cancellation)
    {
        var image = images.Of(vendor);
        var (exitCode, _) = await docker.RunAsync(WorkerContainers.ImageCheck(image), cancellation);
        if (exitCode == 0)
        {
            return true;
        }

        var target = vendor == Vendor.OpenAI ? " --target codex" : "";
        await output.WriteLineAsync($"The Worker image {image} isn't built on this box. Build it first: docker build{target} -t {image} worker");
        return false;
    }
}
