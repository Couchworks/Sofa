using JasperFx.CodeGeneration.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Sofa.Code.Bindings;
using Sofa.Code.Data;
using Sofa.Code.GitHub;
using Sofa.Code.MergeQueue;
using Sofa.Code.Previews;
using Sofa.Code.Publishes;
using Sofa.Code.PullRequests;
using Sofa.Code.Repositories;
using Sofa.Contracts;
using Sofa.Contracts.Code;
using Wolverine.ErrorHandling;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSofaMessaging(SofaServices.Code, options =>
{
    options.PublishEvent<PullRequestOpened>(SofaEvents.PullRequestOpened);
    options.PublishEvent<PullRequestMerged>(SofaEvents.PullRequestMerged);
    options.PublishEvent<PullRequestClosedUnmerged>(SofaEvents.PullRequestClosedUnmerged);
    options.PublishEvent<PullRequestConflicting>(SofaEvents.PullRequestConflicting);
    options.PublishEvent<PullRequestMergeable>(SofaEvents.PullRequestMergeable);
    options.PublishEvent<PreviewReady>(SofaEvents.PreviewReady);
    options.PublishEvent<PreviewFailed>(SofaEvents.PreviewFailed);
    options.PublishEvent<PullRequestHeadSeen>(SofaEvents.PullRequestHeadSeen);
    options.PublishEvent<PushOutsideItsSandboxCaught>(SofaEvents.PushOutsideItsSandboxCaught);
    options.PublishMessage<MergeAnswer>().ToRabbitQueue(SofaServices.Flow);
    options.PublishEvent<MergeStarted>(SofaEvents.MergeStarted);
    options.PublishMessage<IntegrationBranchAnswer>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<RefreshPullRequestsOfWorkItem>().ToLocalQueue(PullRequestRefreshHandler.Queue).UseDurableInbox();
    options.PublishMessage<CheckWhetherItMerges>().ToLocalQueue(WhetherItMergesHandler.Queue).UseDurableInbox();
    options.PublishMessage<ReadDeploymentsOfCommit>().ToLocalQueue(DeploymentsReadHandler.Queue).UseDurableInbox();
    options.PublishMessage<CheckTheMerge>().ToLocalQueue(MergeQueueHandler.Queue).UseDurableInbox();
    options.PublishMessage<MergeNextInto>().ToLocalQueue(MergeQueueHandler.Queue).UseDurableInbox();
    options.PublishMessage<AskGitHubToMerge>().ToLocalQueue(MergeQueueHandler.Queue).UseDurableInbox();
    options.PublishMessage<CreateIntegrationBranchOnGitHub>().ToLocalQueue(IntegrationBranchHandler.Queue).UseDurableInbox();
    options.PublishMessage<JudgeThePushAgain>().ToLocalQueue(GitHubEventHandler.PushesAwaitingAMerge).UseDurableInbox();
    options.PublishMessage<PutThePushBack>().ToLocalQueue(GitHubEventHandler.PushesPutBack).UseDurableInbox();
    options.PublishMessage<PublishAnswer>().ToRabbitQueue(SofaServices.Knowledge);
    options.PublishMessage<OpenThePublish>().ToLocalQueue(PublishHandler.Queue).UseDurableInbox();
    options.PublishMessage<WithdrawThePublish>().ToLocalQueue(PublishHandler.Queue).UseDurableInbox();
    options.Policies.OnException<HttpRequestException>().RetryWithCooldown(
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30));
    options.Policies.OnException<PostgresException>(refused => refused.SqlState == PostgresErrorCodes.TooManyConnections).RetryWithCooldown(
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(10));
    options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;
    options.CodeGeneration.AlwaysUseServiceLocationFor<CodeDb>();
}, eventsSubscribedTo:
[
    SofaEvents.GitHubEventReceived,
    SofaEvents.ProjectBound,
    SofaEvents.RunEnded,
]);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<CodeDb>((services, options) =>
    CodeDb.Configure(options, services.GetRequiredService<NpgsqlDataSource>()));
builder.Services.AddOptions<GitHubApiOptions>().BindConfiguration(GitHubApiOptions.Section);
builder.Services.AddHttpClient<FlowBindings>(flow => flow.BaseAddress = FlowBindings.Address);
builder.Services.AddHttpClient<ConnectionsTokens>(connections => connections.BaseAddress = ConnectionsTokens.Address);
builder.Services.AddHttpClient<GitHubRepositories>((services, gitHub) =>
    GitHubRepositories.Configure(gitHub, services.GetRequiredService<IOptions<GitHubApiOptions>>().Value));
builder.Services.AddSingleton<SofasGitHubApp>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<CodeDb>().Database.MigrateAsync();
}

app.UseExceptionHandler();

app.MapDefaultEndpoints();
app.MapRepositoryTokens();
app.MapPullRequests();

app.Run();
