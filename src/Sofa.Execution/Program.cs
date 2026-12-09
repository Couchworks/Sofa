using JasperFx.CodeGeneration.Model;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sofa.Contracts.Execution;
using Sofa.Contracts.Records;
using Sofa.Contracts;
using Sofa.Execution.Data;
using Sofa.Execution.Diagnostics;
using Sofa.Execution.Levels;
using Sofa.Execution.Runners;
using Sofa.Execution.Runs;
using Sofa.Execution.Workers.Codex;
using Sofa.Execution.Workers;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSofaMessaging(SofaServices.Execution, options =>
{
    options.PublishEvent<RunEnded>(SofaEvents.RunEnded);
    options.PublishEvent<SubscriptionSignedOut>(SofaEvents.SubscriptionSignedOut);
    options.PublishEvent<SubscriptionSignInSeen>(SofaEvents.SubscriptionSignInSeen);
    options.PublishEvent<RunChanged>(SofaEvents.RunChanged);
    options.PublishEvent<RunRetriedByAUser>(SofaEvents.RunRetriedByAUser);
    options.PublishMessage<AppendTranscript>().ToRabbitQueue(SofaServices.Records);
    options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;
    options.CodeGeneration.AlwaysUseServiceLocationFor<ExecutionDb>();
}, eventsSubscribedTo: [SofaEvents.PushOutsideItsSandboxCaught]);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<ExecutionDb>((services, options) =>
    ExecutionDb.Configure(options, services.GetRequiredService<NpgsqlDataSource>()));
builder.Services.AddOptions<ExecutionOptions>().BindConfiguration(ExecutionOptions.Section);
builder.Services.AddHttpClient<IdentityRunTokens>(identity => identity.BaseAddress = IdentityRunTokens.Address);
builder.Services.AddHttpClient<IdentityTeams>(identity => identity.BaseAddress = IdentityTeams.Address);
builder.Services.AddHttpClient<ConnectionsApiKeys>(connections => connections.BaseAddress = ConnectionsApiKeys.Address);
builder.Services.AddHttpClient<CodeRepositoryTokens>(code => code.BaseAddress = CodeRepositoryTokens.Address);
builder.Services.AddHttpClient<RecordsContributions>(records =>
{
    records.BaseAddress = RecordsContributions.Address;
    records.Timeout = RecordsContributions.TakesAtMost;
}).RemoveAllResilienceHandlers();
builder.Services.AddOptions<WorkerOptions>().BindConfiguration(WorkerOptions.Section);
builder.Services.AddOptions<PriceTable>().BindConfiguration(PriceTable.Section);
builder.Services.AddSingleton<DockerWorkerContainers>();
builder.Services.AddSingleton<DockerWorkerNetwork>();
builder.Services.AddSingleton<DockerForwarders>();
builder.Services.AddSingleton<RunQueueSignal>();
builder.Services.AddSingleton<RunChanges>();
builder.Services.AddSingleton<RunsInContainers>();
builder.Services.AddHostedService<RunQueue>();
builder.Services.AddHostedService<RepublishSignInsOnStart>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ExecutionDb>().Database.MigrateAsync();
}

app.UseExceptionHandler();

app.MapDefaultEndpoints();
app.MapRunners();
app.MapRuns();
app.MapLevelMapping();

if (app.Environment.IsDevelopment())
{
    app.MapDiagnostics();
}

app.Run();
