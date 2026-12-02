using System.Net;
using Microsoft.Extensions.Options;
using Sofa.Contracts.Identity;
using Sofa.Execution.Runs;
using Sofa.UnitTests.Fakes;

namespace Sofa.UnitTests.Execution.Runs;

public class IdentityRunTokensTests
{
    private static readonly Guid RunId = Guid.NewGuid();
    private static readonly Guid AgentId = Guid.NewGuid();

    [Fact]
    public async Task Asks_Identity_for_a_token_naming_the_Run_and_its_Agent_with_Executions_secret()
    {
        var identity = new AnsweringHandler().AnsweringAnything(HttpStatusCode.OK, """{"access_token":"token","expires_in":43200}""");

        var outcome = await ClientFor(identity).RequestAsync(RunId, AgentId, TestContext.Current.CancellationToken);

        Assert.Equal(new RunTokenOutcome.Issued("token", TimeSpan.FromHours(12)), outcome);
        Assert.Equal("/connect/token", identity.Asked.Single().Uri.AbsolutePath);
        Assert.Contains("grant_type=client_credentials", identity.Bodies.Single());
        Assert.Contains($"client_id={RunTokens.ClientId}", identity.Bodies.Single());
        Assert.Contains("client_secret=the-secret", identity.Bodies.Single());
        Assert.Contains($"{RunTokens.RunIdParameter}={RunId}", identity.Bodies.Single());
        Assert.Contains($"{RunTokens.AgentIdParameter}={AgentId}", identity.Bodies.Single());
    }

    [Fact]
    public async Task Passes_Identitys_reason_on_when_it_refuses()
    {
        var identity = new AnsweringHandler().AnsweringAnything(HttpStatusCode.BadRequest,
            """{"error":"invalid_grant","error_description":"Identity knows no Agent."}""");

        var outcome = await ClientFor(identity).RequestAsync(RunId, AgentId, TestContext.Current.CancellationToken);

        Assert.Equal(new RunTokenOutcome.Refused("Identity knows no Agent."), outcome);
    }

    private static IdentityRunTokens ClientFor(AnsweringHandler identity) =>
        new(identity.ClientAt(IdentityRunTokens.Address),
            Options.Create(new ExecutionOptions { ClientSecret = "the-secret" }));
}
