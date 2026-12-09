using System.Text.Json;
using Sofa.Cli;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.UnitTests.Fakes;

namespace Sofa.UnitTests.Cli;

public class RunnerSignInTests
{
    private const string Image = "sofa-worker";
    private const string CodexImage = "sofa-worker-codex";
    private static readonly Guid RunnerId = Guid.NewGuid();
    private static readonly string Volume = $"sofa-worker-{RunnerId}";

    private const string SignedInStatus = """
        {"loggedIn":true,"authMethod":"claude.ai","apiProvider":"firstParty","loginExpiresAt":"2026-12-24T10:00:00.000Z",
         "email":"ada@example.com","orgId":"00000000-0000-0000-0000-000000000000","subscriptionType":"max"}
        """;

    private const string ChatGptStatus = """{"chatGpt":true,"lastRefresh":"2026-12-01T10:00:00.000000Z"}""";
    private const string NoChatGptStatus = """{"chatGpt":false,"lastRefresh":""}""";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void A_subscription_sign_in_is_read_with_when_it_ends_and_nothing_else()
    {
        Assert.Equal(new SignInSeen(true, new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero)), ClaudeAuthStatus.Read(SignedInStatus));
    }

    [Theory]
    [InlineData("""{"loggedIn":false}""")]
    [InlineData("""{"loggedIn":true,"authMethod":"console","loginExpiresAt":"2026-12-24T10:00:00.000Z"}""")]
    public void A_volume_not_signed_in_to_a_subscription_is_not_signed_in(string status)
    {
        Assert.Equal(new SignInSeen(false, null), ClaudeAuthStatus.Read(status));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Not logged in")]
    [InlineData("[]")]
    public void Output_that_is_no_status_says_nothing(string status)
    {
        Assert.Null(ClaudeAuthStatus.Read(status));
    }

    [Fact]
    public void Signing_in_runs_Claude_Codes_own_sign_in_on_the_Runners_volume_and_reads_its_status_from_a_fresh_container()
    {
        Assert.Equal(["run", "-it", "--rm", "-v", $"{Volume}:/claude", Image, "claude", "auth", "login", "--claudeai"],
            WorkerContainers.SignIn(Volume, Image, Vendor.Anthropic));
        Assert.Equal(["run", "--rm", "-v", $"{Volume}:/claude", Image, "claude", "auth", "status", "--json"],
            WorkerContainers.SignInStatus(Volume, Image, Vendor.Anthropic));
    }

    [Fact]
    public void Signing_an_OpenAI_Runner_in_runs_Codexs_device_code_sign_in_on_the_volume_as_Codexs_home_and_reads_its_status_from_a_fresh_container()
    {
        Assert.Equal(["run", "-it", "--rm", "-v", $"{Volume}:/codex", CodexImage, "codex", "login", "--device-auth"],
            WorkerContainers.SignIn(Volume, CodexImage, Vendor.OpenAI));
        Assert.Equal(["run", "--rm", "-v", $"{Volume}:/codex", CodexImage, "sh", "-c", CodexLoginStatus.Script],
            WorkerContainers.SignInStatus(Volume, CodexImage, Vendor.OpenAI));
    }

    [Fact]
    public async Task Logging_an_OpenAI_Runner_in_signs_in_with_Codex_then_tells_Execution_when_the_sign_in_ends()
    {
        var docker = new FakeDocker(ChatGptStatus);

        var (exitCode, execution, output) = await LoggingInAsync(SubscriptionOf("Ada's ChatGPT", Vendor.OpenAI), docker);

        Assert.Equal(RunnerSignIn.Done, exitCode);
        Assert.Equal(WorkerContainers.SignIn(Volume, CodexImage, Vendor.OpenAI), docker.Attached.Single());
        Assert.Contains(WorkerContainers.SignInStatus(Volume, CodexImage, Vendor.OpenAI), docker.Ran);
        Assert.Contains(WorkerContainers.ImageCheck(CodexImage), docker.Ran);
        Assert.Equal(new SignInSeen(true, new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero) + CodexLoginStatus.LastsUnrefreshedFor),
            SignInTold(execution));
        Assert.Contains("Device code login must be on in ChatGPT's security settings", output);
        Assert.Contains("Ada's ChatGPT is signed in to your ChatGPT plan", output);
    }

    [Fact]
    public async Task A_device_code_sign_in_that_fails_says_device_code_login_must_be_on_in_ChatGPTs_security_settings()
    {
        var docker = new FakeDocker(NoChatGptStatus, signInExitCode: 1);

        var (exitCode, execution, output) = await LoggingInAsync(SubscriptionOf("Ada's ChatGPT", Vendor.OpenAI), docker);

        Assert.Equal(RunnerSignIn.Failed, exitCode);
        Assert.Contains("ChatGPT's security settings", output);
        Assert.Equal(new SignInSeen(false, null), SignInTold(execution));
    }

    [Fact]
    public async Task A_vendor_named_on_the_command_line_that_isnt_the_Runners_starts_no_container()
    {
        var docker = new FakeDocker(SignedInStatus);

        var (exitCode, _, output) = await LoggingInAsync(SubscriptionOf("Ada's Max", Vendor.Anthropic), docker, Vendor.OpenAI);

        Assert.Equal(RunnerSignIn.Failed, exitCode);
        Assert.Empty(docker.Attached);
        Assert.Contains("Ada's Max is an Anthropic Runner, not an OpenAI one", output);
    }

    [Theory]
    [InlineData("runner login R", "login", null)]
    [InlineData("runner login R --vendor openai", "login", Vendor.OpenAI)]
    [InlineData("runner login --vendor OpenAI R", "login", Vendor.OpenAI)]
    [InlineData("runner status R --vendor anthropic", "status", Vendor.Anthropic)]
    public void The_command_line_names_a_Runner_and_may_name_its_vendor(string commandLine, string command, Vendor? vendor)
    {
        Assert.Equal(new RunnerCommand(command, "R", vendor), RunnerCommand.Parse(commandLine.Split(' ')));
    }

    [Theory]
    [InlineData("runner login")]
    [InlineData("runner login R --vendor")]
    [InlineData("runner login R --vendor gemini")]
    [InlineData("runner logout R")]
    public void A_command_line_that_names_no_Runner_or_no_known_vendor_is_no_command(string commandLine)
    {
        Assert.Null(RunnerCommand.Parse(commandLine.Split(' ')));
    }

    [Fact]
    public async Task Logging_in_signs_in_on_the_volume_then_tells_Execution_only_whether_and_until_when()
    {
        var docker = new FakeDocker(SignedInStatus);

        var (exitCode, execution, output) = await LoggingInAsync(SubscriptionOf("Ada's Max", Vendor.Anthropic), docker);

        Assert.Equal(RunnerSignIn.Done, exitCode);
        Assert.Equal(WorkerContainers.SignIn(Volume, Image, Vendor.Anthropic), docker.Attached.Single());
        Assert.Contains(WorkerContainers.SignInStatus(Volume, Image, Vendor.Anthropic), docker.Ran);
        Assert.Equal(new SignInSeen(true, new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero)), SignInTold(execution));
        Assert.DoesNotContain("ada@example.com", execution.Bodies.Single());
        Assert.Contains("Ada's Max is signed in", output);
    }

    [Fact]
    public async Task Logging_in_outside_a_terminal_starts_no_container()
    {
        var execution = ExecutionKnowing(new RunnerToSignIn(RunnerId, Guid.NewGuid(), "Ada's Max", RunnerKind.Subscription, Volume, Vendor.Anthropic));
        var docker = new FakeDocker(SignedInStatus);

        var exitCode = await SignIn(execution, docker, new StringWriter()).LoginAsync(RunnerId.ToString(), inATerminal: false, Cancellation);

        Assert.Equal(RunnerSignIn.Failed, exitCode);
        Assert.Empty(docker.Attached);
        Assert.Empty(execution.Bodies);
    }

    [Fact]
    public async Task An_API_key_Runner_has_nothing_to_sign_in()
    {
        var execution = ExecutionKnowing(new RunnerToSignIn(RunnerId, Guid.NewGuid(), "Team key", RunnerKind.ApiKey, null, Vendor.Anthropic));
        var docker = new FakeDocker(SignedInStatus);

        var exitCode = await SignIn(execution, docker, new StringWriter()).LoginAsync(RunnerId.ToString(), inATerminal: true, Cancellation);

        Assert.Equal(RunnerSignIn.Failed, exitCode);
        Assert.Empty(docker.Attached);
    }

    [Fact]
    public async Task A_volume_Sofa_did_not_name_is_never_mounted()
    {
        var execution = ExecutionKnowing(new RunnerToSignIn(RunnerId, Guid.NewGuid(), "Odd", RunnerKind.Subscription, "someone-elses-volume", Vendor.Anthropic));
        var docker = new FakeDocker(SignedInStatus);

        var exitCode = await SignIn(execution, docker, new StringWriter()).CheckAsync(RunnerId.ToString(), Cancellation);

        Assert.Equal(RunnerSignIn.Failed, exitCode);
        Assert.Empty(docker.Ran);
    }

    [Fact]
    public async Task Without_the_Worker_image_it_says_how_to_build_it()
    {
        var docker = new FakeDocker(SignedInStatus, imageBuilt: false);

        var (exitCode, _, output) = await LoggingInAsync(SubscriptionOf("Ada's Max", Vendor.Anthropic), docker);

        Assert.Equal(RunnerSignIn.Failed, exitCode);
        Assert.Contains("docker build -t sofa-worker worker", output);
        Assert.Empty(docker.Attached);
    }

    private static RunnerToSignIn SubscriptionOf(string name, Vendor vendor) =>
        new(RunnerId, Guid.NewGuid(), name, RunnerKind.Subscription, Volume, vendor);

    private static async Task<(int ExitCode, AnsweringHandler Execution, string Output)> LoggingInAsync(
        RunnerToSignIn runner, FakeDocker docker, Vendor? vendorNamed = null)
    {
        var execution = ExecutionKnowing(runner);
        var output = new StringWriter();
        var exitCode = await SignIn(execution, docker, output).LoginAsync(RunnerId.ToString(), inATerminal: true, Cancellation, vendorNamed);
        return (exitCode, execution, output.ToString());
    }

    private static AnsweringHandler ExecutionKnowing(RunnerToSignIn runner) =>
        new AnsweringHandler()
            .Answering(HttpMethod.Get, $"/runners/{runner.Id}/sign-in", runner)
            .Answering(HttpMethod.Put, $"/runners/{runner.Id}/sign-in");

    private static SignInSeen? SignInTold(AnsweringHandler execution) =>
        JsonSerializer.Deserialize<SignInSeen>(execution.Bodies.Single(), JsonSerializerOptions.Web);

    private static RunnerSignIn SignIn(AnsweringHandler execution, FakeDocker docker, TextWriter output) =>
        new(execution.ClientAt(new Uri("http://execution")), docker, output, new WorkerImages(Image, CodexImage));

    private sealed class FakeDocker(string status, bool imageBuilt = true, int signInExitCode = 0) : IDocker
    {
        public List<IReadOnlyList<string>> Attached { get; } = [];

        public List<IReadOnlyList<string>> Ran { get; } = [];

        public Task<int> RunAttachedToTheTerminalAsync(IReadOnlyList<string> arguments, CancellationToken cancellation)
        {
            Attached.Add(arguments);
            return Task.FromResult(signInExitCode);
        }

        public Task<(int ExitCode, string Output)> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellation)
        {
            Ran.Add(arguments);
            return Task.FromResult(arguments[0] == "image" ? (imageBuilt ? 0 : 1, "") : (0, status));
        }
    }
}
