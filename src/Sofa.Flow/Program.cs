using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sofa.Contracts;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Identity;
using Sofa.Contracts.Intake;
using Sofa.Flow.Agents;
using Sofa.Flow.Data;
using Sofa.Flow.Diagnostics;
using Sofa.Contracts.Code;
using Sofa.Flow.Projects;
using Sofa.Flow.Reports;
using Sofa.Flow.Runs;
using Sofa.Flow.WorkItems;
using JasperFx.CodeGeneration.Model;
using Wolverine;
using Wolverine.ErrorHandling;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSofaMessaging(SofaServices.Flow, options =>
{
    options.PublishMessage<Ping>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<RegisterAgent>().ToRabbitQueue(SofaServices.Identity);
    options.PublishMessage<StartRun>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<AskOnRequest>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<PostReport>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<PostMergeReport>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<PostPublishReport>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<FileFollowUp>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<FileCorrection>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<ReportPhaseOnRequest>().ToLocalQueue(ReportsQueue).UseDurableInbox();
    options.PublishMessage<ChildWorkItemDone>().ToLocalQueue(SplitsQueue).UseDurableInbox();
    options.PublishMessage<PreviewWaitRanOut>().ToLocalQueue(PreviewsQueue).UseDurableInbox();
    options.PublishMessage<BlockersToCheck>().ToLocalQueue(BlocksQueue).UseDurableInbox();
    options.PublishMessage<BlockingRequestMoved>().ToLocalQueue(BlocksQueue).UseDurableInbox();
    options.PublishMessage<StackToCheck>().ToLocalQueue(BlocksQueue).UseDurableInbox();
    options.PublishMessage<FollowedUpWorkMerged>().ToLocalQueue(BlocksQueue).UseDurableInbox();
    options.PublishMessage<PostSplitReport>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<PostIntegratedReport>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<MakeIntegrationBranch>().ToRabbitQueue(SofaServices.Code);
    options.PublishMessage<QueueForMerge>().ToRabbitQueue(SofaServices.Code);
    options.PublishMessage<TakeOffTheMergeQueue>().ToRabbitQueue(SofaServices.Code);
    options.PublishMessage<NameTheIssueToClose>().ToRabbitQueue(SofaServices.Code);
    options.PublishMessage<KeepTheIssueOpenOnMerge>().ToRabbitQueue(SofaServices.Code);
    options.PublishMessage<ClosePullRequestMergedWith>().ToRabbitQueue(SofaServices.Code);
    options.PublishMessage<PostValidationReport>().ToRabbitQueue(SofaServices.Intake);
    options.PublishMessage<OpenIntegrationPullRequest>().ToRabbitQueue(SofaServices.Code);
    options.PublishEvent<ProjectBound>(SofaEvents.ProjectBound);
    options.PublishEvent<WorkItemEnteredPhase>(SofaEvents.WorkItemEnteredPhase);
    options.PublishEvent<WorkItemReachedMainBranch>(SofaEvents.WorkItemReachedMainBranch);
    options.PublishEvent<WorkItemAwaitsUser>(SofaEvents.WorkItemAwaitsUser);
    options.PublishEvent<WorkItemNoLongerAwaitsUser>(SofaEvents.WorkItemNoLongerAwaitsUser);
    options.PublishEvent<WorkItemChanged>(SofaEvents.WorkItemChanged);
    options.PublishEvent<PlanLeftItsGate>(SofaEvents.PlanLeftItsGate);
    options.PublishMessage<CloseQuestionOnRequest>().ToRabbitQueue(SofaServices.Intake);
    options.Policies.OnException<HttpRequestException>().RetryWithCooldown(
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30));
    options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;
    options.CodeGeneration.AlwaysUseServiceLocationFor<FlowDb>();
}, eventsSubscribedTo:
[
    SofaEvents.QuestionAnsweredOnRequest,
    SofaEvents.RunEnded,
    SofaEvents.RunRetriedByAUser,
    SofaEvents.PullRequestOpened,
    SofaEvents.PullRequestMerged,
    SofaEvents.PullRequestClosedUnmerged,
    SofaEvents.PullRequestConflicting,
    SofaEvents.PullRequestMergeable,
    SofaEvents.PreviewReady,
    SofaEvents.PreviewFailed,
    SofaEvents.PullRequestHeadSeen,
    SofaEvents.MergeStarted,
    SofaEvents.KnowledgePublished,
]);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RoundTrips>();
builder.Services.AddDbContext<FlowDb>((services, options) =>
    FlowDb.Configure(options, services.GetRequiredService<NpgsqlDataSource>()));
builder.Services.AddHostedService<PendingRegistrationsOnStart>();
builder.Services.AddHttpClient<ConnectionsRepositories>(connections => connections.BaseAddress = ConnectionsRepositories.Address);
builder.Services.AddHostedService<OlderProjectsOnStart>();
builder.Services.AddHostedService<RepublishBindingsOnStart>();
builder.Services.AddScoped<WorkItemMoves>();
builder.Services.AddOptions<PreviewOptions>().BindConfiguration(PreviewOptions.Section);
builder.Services.AddHttpClient<IdentityTeams>(identity => identity.BaseAddress = IdentityTeams.Address);
builder.Services.AddHttpClient<IdentityMergers>(identity => identity.BaseAddress = IdentityMergers.Address);
builder.Services.AddHttpClient<RecordsContributions>(records => records.BaseAddress = RecordsContributions.Address);

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<FlowDb>().Database.MigrateAsync();
}

app.UseExceptionHandler();

app.MapDefaultEndpoints();
app.MapProjects();
app.MapWorkItems();

if (app.Environment.IsDevelopment())
{
    app.MapDiagnostics();
}

app.Run();

public partial class Program
{
    private const string ReportsQueue = "reports";
    private const string SplitsQueue = "splits";
    private const string PreviewsQueue = "previews";
    private const string BlocksQueue = "blocks";
}
