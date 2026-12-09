using Microsoft.AspNetCore.HttpOverrides;
using Sofa.AppGateway.Access;
using Sofa.AppGateway.Code;
using Sofa.AppGateway.Connections;
using Sofa.AppGateway.Execution;
using Sofa.AppGateway.Flow;
using Sofa.AppGateway.GitHubReturns;
using Sofa.AppGateway.Identity;
using Sofa.AppGateway.Knowledge;
using Sofa.AppGateway.Live;
using Sofa.AppGateway.Notices;
using Sofa.AppGateway.Proxy;
using Sofa.AppGateway.Records;
using Sofa.AppGateway.Status;
using Sofa.Contracts;
using Sofa.Contracts.Connections;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Flow;
using Sofa.Contracts.Identity;
using Sofa.Contracts.Knowledge;
using Sofa.Contracts.Notices;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSofaMessaging(SofaServices.AppGateway, options =>
{
    options.PublishMessage<StartGitHubAppCreation>().ToRabbitQueue(SofaServices.Connections);
    options.PublishMessage<FinishGitHubAppCreation>().ToRabbitQueue(SofaServices.Connections);
    options.PublishMessage<AddGitHubInstallation>().ToRabbitQueue(SofaServices.Connections);
    options.PublishMessage<CreateProject>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<BindProject>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<ConfigureAgent>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<ConfigurePhase>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<SetPackageHosts>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<SetVendorOrder>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<SetPreviewEnvironment>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<SetKnowledge>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<RegisterAgentAgain>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<ApprovePhase>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<ResolveConflict>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<RetryThePreview>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<GoOnWithoutAPreview>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<GoOnWithoutRun>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<GrantOneMoreFixRound>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<LeaveFixesAsIs>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<SendPhaseBack>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<AnswerQuestion>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<ChangeTrack>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<AcceptWorkItem>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<WithdrawAccept>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<AddABlock>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<RemoveABlock>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<FileACorrection>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<ChooseValidationMode>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<SetValidationMode>().ToRabbitQueue(SofaServices.Flow);
    options.PublishMessage<AddUserByGitHubLogin>().ToRabbitQueue(SofaServices.Identity);
    options.PublishMessage<StartGitHubLink>().ToRabbitQueue(SofaServices.Identity);
    options.PublishMessage<AddUserToTeam>().ToRabbitQueue(SofaServices.Identity);
    options.PublishMessage<RemoveUserFromTeam>().ToRabbitQueue(SofaServices.Identity);
    options.PublishMessage<CreateRunner>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<CreateTeamRunner>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<LimitRunsAtOnce>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<MapLevel>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<StopRun>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<RetryRun>().ToRabbitQueue(SofaServices.Execution);
    options.PublishMessage<AcceptProposal>().ToRabbitQueue(SofaServices.Knowledge);
    options.PublishMessage<RejectProposal>().ToRabbitQueue(SofaServices.Knowledge);
    options.PublishMessage<CountPreviewOpened>().ToRabbitQueue(SofaServices.Notices);
    options.PublishMessage<SetRunnerBudget>().ToRabbitQueue(SofaServices.Notices);
}, eventsSubscribedTo:
[
    SofaEvents.WorkItemChanged,
    SofaEvents.RunChanged,
    SofaEvents.InboxChanged,
]);
builder.AcceptTokensFor(SofaServices.AppGateway);

builder.Services.Configure<ForwardedHeadersOptions>(theTunnelOrProxyInFront =>
{
    theTunnelOrProxyInFront.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    theTunnelOrProxyInFront.KnownIPNetworks.Clear();
    theTunnelOrProxyInFront.KnownProxies.Clear();
});
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<IdentityUsers>(identity => identity.BaseAddress = IdentityUsers.Address);
builder.Services.AddScoped<WorkspaceAdmins>();
builder.Services.AddScoped<WorkspaceUserInTheRoute>();
builder.Services.AddScoped<RunNames>();
builder.Services.AddScoped<UsageNames>();
builder.Services.AddScoped<PreviewOpeningCounts>();
builder.Services.AddHttpClient<ConnectionsClient>(http => http.BaseAddress = ConnectionsClient.Address);
builder.Services.AddHttpClient<FlowClient>(http => http.BaseAddress = FlowClient.Address);
builder.Services.AddHttpClient<ExecutionClient>(http => http.BaseAddress = ExecutionClient.Address);
builder.Services.AddHttpClient<RecordsClient>(http => http.BaseAddress = RecordsClient.Address);
builder.Services.AddHttpClient<CodeClient>(http => http.BaseAddress = CodeClient.Address);
builder.Services.AddHttpClient<NoticesClient>(http => http.BaseAddress = NoticesClient.Address);
builder.Services.AddHttpClient<KnowledgeClient>(http => http.BaseAddress = KnowledgeClient.Address);
builder.Services.AddOptions<GitHubReturnOptions>().BindConfiguration(GitHubReturnOptions.Section);
builder.Services.AddSingleton<GitHubReturnStates>();

builder.Services.AddReverseProxy()
    .LoadFromMemory(ProxiedRoutes.Routes, ProxiedRoutes.Clusters)
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();
var proxiesWebClient = builder.Configuration.GetSection("ReverseProxy:Routes:web").Exists();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseRouting();
app.UseTheTokenALiveConnectionSendsInItsQuery();
app.UseAuthentication();
app.UseAuthorization();
app.UseWorkspaceAccess();
app.UseReturnsFromGitHubAnAdminStarted();

app.MapOpenApi();
app.MapDefaultEndpoints();
var api = app.MapGroup("/api");
api.MapStatus();
api.MapSignedInUser();

app.MapAdminsOnly()
    .MapGitHubAppApi()
    .MapWorkspaceUsers()
    .MapTeams()
    .MapProjectsForAdmins()
    .MapLevelMappingForAdmins();
app.MapUsersOfTheWorkspaceOnly()
    .MapProjects()
    .MapWorkItems()
    .MapPullRequests()
    .MapRunners()
    .MapRunnerBudgets()
    .MapLevelMapping()
    .MapRuns()
    .MapWorkItemFigures()
    .MapProposals()
    .MapInbox()
    .MapUsage()
    .MapPreviewOpenings()
    .MapUsersOfTheWorkspace()
    .MapLiveUpdates();
app.MapReturnsFromGitHubAnAdminStarted()
    .MapGitHubAppReturns();

app.MapReverseProxy();

if (!proxiesWebClient)
{
    app.UseFileServer();
    app.MapFallbackToFile("index.html");
}

app.Run();
