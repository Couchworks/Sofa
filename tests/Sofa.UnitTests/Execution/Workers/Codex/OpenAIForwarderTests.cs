using Sofa.Execution.Workers.Codex;

namespace Sofa.UnitTests.Execution.Workers.Codex;

public class OpenAIForwarderTests
{
    private const string Key = "sk-proj-the-runners-key";
    private const string Secret = "sofa_forwarder_secret_abcdefghijklmnopqrstuvwxyz";

    private static readonly Uri OpenAI = new("https://api.openai.com");

    [Fact]
    public void Each_Runs_secret_is_new_and_shaped_as_Sofas_own_secrets_so_Transcripts_scrub_it()
    {
        var one = OpenAIForwarder.NewSecret();
        var another = OpenAIForwarder.NewSecret();

        Assert.NotEqual(one, another);
        Assert.Matches("^sofa_forwarder_secret_[A-Za-z0-9_-]{43}$", one);
        Assert.Equal("[scrubbed]", Sofa.Contracts.Records.SecretScrubbing.ScrubText(one));
    }

    [Fact]
    public void The_forwarder_refuses_any_bearer_but_its_Runs_secret_and_puts_the_key_in_its_place()
    {
        var configuration = OpenAIForwarder.Configuration(Key, Secret, OpenAI);

        Assert.Contains($"if ($http_authorization != \"Bearer {Secret}\") {{ return 401; }}", configuration);
        Assert.Contains($"proxy_set_header Authorization \"Bearer {Key}\";", configuration);
        Assert.Contains("proxy_pass https://api.openai.com;", configuration);
        Assert.Contains("proxy_set_header Host api.openai.com;", configuration);
        Assert.Contains("proxy_ssl_verify on;", configuration);
        Assert.Contains("proxy_buffering off;", configuration);
    }

    [Fact]
    public void The_forwarder_passes_only_responses_compaction_and_models_and_logs_no_header()
    {
        var configuration = OpenAIForwarder.Configuration(Key, Secret, OpenAI);

        Assert.Contains("~^/v1/(responses|responses/compact|models)(/[A-Za-z0-9._:-]+)?$ yes;", configuration);
        Assert.Contains("if ($sofa_forwards = no) { return 404; }", configuration);
        Assert.Contains("log_format forwarded '$remote_addr $request_method $uri $status $body_bytes_sent';", configuration);
        Assert.DoesNotContain("$http_authorization ", configuration[..configuration.IndexOf("server {", StringComparison.Ordinal)]);
    }

    [Theory]
    [InlineData("sk-proj-a\"; return 200; #")]
    [InlineData("sk-proj-a b")]
    [InlineData("sk-proj-$host")]
    public void A_key_that_would_change_the_forwarders_configuration_is_never_written_into_it(string key)
    {
        Assert.Throws<ArgumentException>(() => OpenAIForwarder.Configuration(key, Secret, OpenAI));
    }

    [Fact]
    public void The_forwarder_is_named_after_its_Run_and_listens_where_Codex_finds_the_v1_API()
    {
        var runId = Guid.NewGuid();

        Assert.Equal($"sofa-forwarder-{runId}", OpenAIForwarder.NameOf(runId));
        Assert.Equal(new Uri("http://172.30.0.9:8080/v1"), OpenAIForwarder.AddressAt("172.30.0.9"));
    }
}
