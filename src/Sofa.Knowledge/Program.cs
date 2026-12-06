using JasperFx.CodeGeneration.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Sofa.Contracts;
using Sofa.Contracts.Code;
using Sofa.Contracts.Knowledge;
using Sofa.Knowledge.Data;
using Sofa.Knowledge.GitHub;
using Sofa.Knowledge.Proposals;
using Sofa.Knowledge.Publishing;
using Sofa.Knowledge.Reading;
using Wolverine.ErrorHandling;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSofaMessaging(SofaServices.Knowledge, options =>
{
    options.PublishEvent<ProposalAwaitsUser>(SofaEvents.ProposalAwaitsUser);
    options.PublishEvent<ProposalNoLongerAwaitsUser>(SofaEvents.ProposalNoLongerAwaitsUser);
    options.PublishEvent<KnowledgePublished>(SofaEvents.KnowledgePublished);
    options.PublishEvent<PublishAwaitsAdmin>(SofaEvents.PublishAwaitsAdmin);
    options.PublishEvent<PublishNoLongerAwaitsAdmin>(SofaEvents.PublishNoLongerAwaitsAdmin);
    options.PublishMessage<PublishKnowledge>().ToRabbitQueue(SofaServices.Code);
    options.PublishMessage<WriteThePublish>().ToLocalQueue(PublishHandler.Queue).UseDurableInbox();
    options.Policies.OnException<HttpRequestException>().RetryWithCooldown(
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30));
    options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;
    options.CodeGeneration.AlwaysUseServiceLocationFor<KnowledgeDb>();
}, eventsSubscribedTo:
[
    SofaEvents.GitHubEventReceived,
    SofaEvents.ProjectBound,
    SofaEvents.RunEnded,
    SofaEvents.PlanLeftItsGate,
]);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<KnowledgeDb>((services, options) =>
    KnowledgeDb.Configure(options, services.GetRequiredService<NpgsqlDataSource>()));
builder.Services.AddOptions<GitHubApiOptions>().BindConfiguration(GitHubApiOptions.Section);
builder.Services.AddHttpClient<ConnectionsTokens>(connections => connections.BaseAddress = ConnectionsTokens.Address);
builder.Services.AddHttpClient<GitHubContents>((services, gitHub) =>
    GitHubContents.Configure(gitHub, services.GetRequiredService<IOptions<GitHubApiOptions>>().Value));
builder.Services.AddScoped<KnowledgeAtTheHead>();
builder.Services.AddScoped<ProposalLookups>();
builder.Services.AddScoped<Publishes>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<KnowledgeDb>().Database.MigrateAsync();
}

app.UseExceptionHandler();

app.MapDefaultEndpoints();
app.MapKnowledge();
app.MapProposals();

app.Run();
