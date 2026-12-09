using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Sofa.Connections.ApiKeys;
using Sofa.Connections.Credentials;
using Sofa.Contracts.Flow;

namespace Sofa.UnitTests.Connections.ApiKeys;

public class ApiKeyRulesTests
{
    private const string AnApiKey = "sk-ant-api03-not-a-real-key";

    [Fact]
    public void An_Anthropic_API_key_is_taken()
    {
        Assert.Null(ApiKeyRules.ProblemWith(Vendor.Anthropic, $" {AnApiKey} "));
    }

    [Theory]
    [InlineData("")]
    [InlineData("sk-proj-openai")]
    [InlineData("sk-ant-with a space")]
    public void Anything_else_is_refused(string apiKey)
    {
        Assert.NotNull(ApiKeyRules.ProblemWith(Vendor.Anthropic, apiKey));
    }

    [Theory]
    [InlineData("sk-proj-abc_DEF-123")]
    [InlineData("sk-svcacct-abc123")]
    [InlineData("sk-abc123")]
    public void An_OpenAI_API_key_is_taken(string apiKey)
    {
        Assert.Null(ApiKeyRules.ProblemWith(Vendor.OpenAI, $" {apiKey} "));
    }

    [Theory]
    [InlineData("sk-ant-api03-anthropic", "An OpenAI API key starts with sk-, and an Anthropic one isn't one.")]
    [InlineData("proj-abc", "An OpenAI API key starts with sk-, and an Anthropic one isn't one.")]
    [InlineData("sk-proj-\"quoted\"", "An OpenAI API key has only letters, digits, - and _.")]
    [InlineData("sk-proj-semi;colon", "An OpenAI API key has only letters, digits, - and _.")]
    public void An_OpenAI_API_key_of_another_shape_is_refused_as_its_forwarder_couldnt_carry_it(string apiKey, string problem)
    {
        Assert.Equal(problem, ApiKeyRules.ProblemWith(Vendor.OpenAI, apiKey));
    }

    [Fact]
    public async Task A_sealed_API_key_opens_only_as_the_key_it_was_sealed_for()
    {
        var vault = new EnvelopeEncryption(new ConfiguredKeyEncryptionKeys(Options.Create(
            new KeyEncryptionKeyOptions { KeyEncryptionKey = new string('k', KeyEncryptionKeyOptions.MinimumSecretLength) })));
        var keyId = Guid.NewGuid();

        var sealedKey = await vault.Seal(AnApiKey, ApiKeyRules.PurposeOf(keyId), TestContext.Current.CancellationToken);

        Assert.DoesNotContain(AnApiKey, sealedKey);
        Assert.Equal(AnApiKey, await vault.Open(sealedKey, ApiKeyRules.PurposeOf(keyId), TestContext.Current.CancellationToken));
        await Assert.ThrowsAnyAsync<CryptographicException>(async () =>
            await vault.Open(sealedKey, ApiKeyRules.PurposeOf(Guid.NewGuid()), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("the-secret", "the-secret", true)]
    [InlineData("not-the-secret", "the-secret", false)]
    [InlineData(null, "the-secret", false)]
    [InlineData("", "", false)]
    [InlineData("anything", null, false)]
    public void An_API_key_is_opened_only_for_the_asker_holding_Executions_secret(string? sent, string? executions, bool opened)
    {
        Assert.Equal(opened, ApiKeyRules.IsExecution(sent, executions));
    }
}
