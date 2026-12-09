using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Sofa.Contracts;

[assembly: AssemblyFixture(typeof(Sofa.IntegrationTests.SofaApp))]

namespace Sofa.IntegrationTests;

public sealed class SofaApp : IAsyncLifetime
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(5);

    private const string ShowResourceLogs = "SOFA_TEST_RESOURCE_LOGS";
    private const string KeepResourceLogsIn = "SOFA_TEST_RESOURCE_LOGS_DIR";
    private const string HealthChecksFailingUntilContainersStart = "Microsoft.Extensions.Diagnostics.HealthChecks";
    private const string ResourceOutputWithStderrAsErrors = "Sofa.AppHost.Resources";

    private static readonly TimeSpan QuickDeliverySweeps = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan QuickQueueLooks = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan PreviewWaitsAtMost = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan RefreshedTwelveSecondsAfterTheFakesHourLongTokensAreIssued = TimeSpan.FromMinutes(60) - TimeSpan.FromSeconds(12);
    private const string EachTestRunStartsFresh = "--Sofa:FreshDatabaseEachStart=true";
    private const int ConnectionsForEveryServiceWithTestClassesRunningAtOnce = 500;

    public DistributedApplication App { get; private set; } = null!;

    public FakeGitHub GitHub { get; private set; } = null!;

    public FakeOpenAI OpenAI { get; private set; } = null!;

    public SofaDatabase Database => new(this);

    public string RecordsFiles { get; } = Path.Combine(Path.GetTempPath(), $"sofa-records-{Guid.NewGuid():N}");

    public async ValueTask InitializeAsync()
    {
        using var cancellation = new CancellationTokenSource(StartTimeout);
        GitHub = await FakeGitHub.Start(cancellation.Token);
        OpenAI = await FakeOpenAI.StartAsync(cancellation.Token);
        await StubWorker.BuildAsync(cancellation.Token);
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.Sofa_AppHost>(
            [EachTestRunStartsFresh], cancellation.Token);

        builder.Services.AddLogging(logging =>
        {
            logging.AddFilter(level => level >= LogLevel.Warning);
            logging.AddFilter(HealthChecksFailingUntilContainersStart, LogLevel.None);
            if (Environment.GetEnvironmentVariable(ShowResourceLogs) != "1")
            {
                logging.AddFilter(ResourceOutputWithStderrAsErrors, LogLevel.None);
            }
        });

        foreach (var service in SofaServices.All)
        {
            builder.CreateResourceBuilder<DotnetProjectResource>(service)
                .WithEnvironment("ASPNETCORE_ENVIRONMENT", Environments.Development);
        }

        builder.CreateResourceBuilder<PostgresServerResource>("postgres")
            .WithArgs("-c", $"max_connections={ConnectionsForEveryServiceWithTestClassesRunningAtOnce}");

        builder.CreateResourceBuilder<ExecutableResource>("web")
            .WithEnvironment("SOFA_VITE_CACHE_DIR", "node_modules/.vite-integration-tests");

        builder.CreateResourceBuilder<DotnetProjectResource>(SofaServices.Connections)
            .WithEnvironment("GitHub__ApiAddress", GitHub.ApiAddress.ToString())
            .WithEnvironment("GitHub__WebAddress", GitHub.WebAddress)
            .WithEnvironment("GitHub__DeliverySweepInterval", QuickDeliverySweeps.ToString());

        builder.CreateResourceBuilder<DotnetProjectResource>(SofaServices.Intake)
            .WithEnvironment("GitHub__ApiAddress", GitHub.ApiAddress.ToString());

        builder.CreateResourceBuilder<DotnetProjectResource>(SofaServices.Code)
            .WithEnvironment("GitHub__ApiAddress", GitHub.ApiAddress.ToString());

        builder.CreateResourceBuilder<DotnetProjectResource>(SofaServices.Knowledge)
            .WithEnvironment("GitHub__ApiAddress", GitHub.ApiAddress.ToString());

        builder.CreateResourceBuilder<DotnetProjectResource>(SofaServices.Flow)
            .WithEnvironment("Previews__WaitAtMost", PreviewWaitsAtMost.ToString());

        builder.CreateResourceBuilder<DotnetProjectResource>(SofaServices.Records)
            .WithEnvironment("Records__Files__Root", RecordsFiles);

        builder.CreateResourceBuilder<DotnetProjectResource>(SofaServices.Execution)
            .WithEnvironment("Workers__Image", StubWorker.Image)
            .WithEnvironment("Workers__CodexImage", StubWorker.Image)
            .WithEnvironment("Workers__OpenAIApi", OpenAI.AsAContainerReachesIt.ToString())
            .WithEnvironment("Workers__QueueLooksAgainEvery", QuickQueueLooks.ToString())
            .WithEnvironment("Workers__RefreshRepositoryTokenBefore", RefreshedTwelveSecondsAfterTheFakesHourLongTokensAreIssued.ToString());

        App = await builder.BuildAsync(cancellation.Token);
        await App.StartAsync(cancellation.Token);
        if (Environment.GetEnvironmentVariable(KeepResourceLogsIn) is { Length: > 0 } directory)
        {
            KeepEveryResourcesLogIn(directory);
        }

        await Task.WhenAll(SofaServices.All.Select(service =>
            App.ResourceNotifications.WaitForResourceHealthyAsync(service, cancellation.Token)));
    }

    private readonly CancellationTokenSource _stopKeepingLogs = new();

    private void KeepEveryResourcesLogIn(string directory)
    {
        Directory.CreateDirectory(directory);
        var logs = App.Services.GetRequiredService<ResourceLoggerService>();
        foreach (var resource in App.Services.GetRequiredService<DistributedApplicationModel>().Resources)
        {
            _ = Task.Run(async () =>
            {
                await using var file = new StreamWriter(Path.Combine(directory, $"{resource.Name}.log"), append: true) { AutoFlush = true };
                try
                {
                    await foreach (var batch in logs.WatchAsync(resource).WithCancellation(_stopKeepingLogs.Token))
                    {
                        foreach (var line in batch)
                        {
                            await file.WriteLineAsync(line.Content);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                }
            });
        }
    }

    public HttpClient CreateHttpClient(string service) => App.CreateHttpClient(service, "http");

    public HttpClient CreateHttpClientThatStaysOnRedirects(string service) =>
        new(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = AddressOf(service) };

    public Uri AddressOf(string service) => App.GetEndpoint(service, "http");

    public Task<FreshInstallation> SetUp => _setUp.Value;

    public Task<CreatedGitHubApp> TheGitHubApp => _gitHubApp.Value;

    public Task<Guid> BeaAddedByHerGitHubLogin => _beaAdded.Value;

    public Task<InstalledConnection> TheConnection => _connection.Value;

    public Task<ProjectForRuns> TheProjectForRuns => _projectForRuns.Value;
    public Task<System.Text.Json.JsonElement> TheDemoProject => _demo.Value;

    private readonly Lazy<Task<FreshInstallation>> _setUp;
    private readonly Lazy<Task<CreatedGitHubApp>> _gitHubApp;
    private readonly Lazy<Task<Guid>> _beaAdded;
    private readonly Lazy<Task<InstalledConnection>> _connection;
    private readonly Lazy<Task<ProjectForRuns>> _projectForRuns;
    private readonly Lazy<Task<System.Text.Json.JsonElement>> _demo;

    public SofaApp()
    {
        _setUp = new(() => FreshInstallation.SetUpAsync(this), LazyThreadSafetyMode.ExecutionAndPublication);
        _gitHubApp = new(() => CreatedGitHubApp.CreateAsync(this), LazyThreadSafetyMode.ExecutionAndPublication);
        _beaAdded = new(AddBeaAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        _connection = new(() => InstalledConnection.InstallAsync(this), LazyThreadSafetyMode.ExecutionAndPublication);
        _projectForRuns = new(() => ProjectForRuns.CreateAsync(this, "RUNS", CancellationToken.None), LazyThreadSafetyMode.ExecutionAndPublication);
        _demo = new(() => TestProjects.CreateAsync(this, "DEMO"), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public async Task<WebClientSignIn> AdaSignedInAsync(CancellationToken cancellation) =>
        (await TheFirstUserSignedInAsync(cancellation)).Browser;

    public async Task<(WebClientSignIn Browser, Tokens Tokens)> TheFirstUserSignedInAsync(CancellationToken cancellation)
    {
        var ada = (await SetUp).FirstUser;
        var browser = new WebClientSignIn(AddressOf(SofaServices.AppGateway));
        return (browser, await browser.SignInAsync(ada.Email, ada.Password, cancellation));
    }

    private async Task<Guid> AddBeaAsync()
    {
        var workspaceId = (await SetUp).FirstUser.WorkspaceId;
        using var ada = await AdaSignedInAsync(CancellationToken.None);
        using var added = await ada.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/users", new { gitHubLogin = FakeGitHub.Bea.Login }, CancellationToken.None);
        added.EnsureSuccessStatusCode();
        return (await added.Content.ReadFromJsonAsync<AddedUser>())!.UserId;
    }

    public async Task<Guid> AddedByGitHubLoginAsync(GitHubAccountOnFake account)
    {
        var workspaceId = (await SetUp).FirstUser.WorkspaceId;
        using var ada = await AdaSignedInAsync(CancellationToken.None);
        using var added = await ada.PostAsJsonAsync(
            $"/api/workspaces/{workspaceId}/users", new { gitHubLogin = account.Login }, CancellationToken.None);
        added.EnsureSuccessStatusCode();
        return (await added.Content.ReadFromJsonAsync<AddedUser>())!.UserId;
    }

    public Task<Guid> UserOnceAsync(GitHubAccountOnFake account) =>
        _usersAdded.GetOrAdd(account.Id, _ => new Lazy<Task<Guid>>(() => AddedByGitHubLoginAsync(account))).Value;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<long, Lazy<Task<Guid>>> _usersAdded = new();

    public async Task<WebClientSignIn> SignedInWithGitHubAsync(GitHubAccountOnFake account, CancellationToken cancellation)
    {
        await TheGitHubApp;
        var browser = new WebClientSignIn(AddressOf(SofaServices.AppGateway));
        var signedIn = await browser.SignInWithGitHubAsync(FakeGitHub.CodeFor(account), cancellation);
        if (signedIn.Tokens is null)
        {
            browser.Dispose();
            throw new InvalidOperationException($"{account.Login} couldn't sign in with GitHub: {signedIn.LandedOn}");
        }

        return browser;
    }

    public async Task<WebClientSignIn> BeaSignedInAsync(CancellationToken cancellation)
    {
        await BeaAddedByHerGitHubLogin;
        return await SignedInWithGitHubAsync(FakeGitHub.Bea, cancellation);
    }

    private sealed record AddedUser(Guid UserId);

    public async ValueTask DisposeAsync()
    {
        if (App is not null)
        {
            var agentGatewayPort = AddressOf(SofaServices.AgentGateway).Port;
            await _stopKeepingLogs.CancelAsync();
            await App.DisposeAsync();
            await StubWorker.RemoveTheWorkerNetworkAsync(agentGatewayPort);
        }

        if (GitHub is not null)
        {
            await GitHub.DisposeAsync();
        }

        if (OpenAI is not null)
        {
            await OpenAI.DisposeAsync();
        }

        await StubWorker.RemoveTheVolumesMadeAsync();
        if (Directory.Exists(RecordsFiles))
        {
            Directory.Delete(RecordsFiles, recursive: true);
        }
    }
}
