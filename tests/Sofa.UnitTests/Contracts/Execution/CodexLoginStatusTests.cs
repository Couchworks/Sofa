using Sofa.Contracts.Execution;

namespace Sofa.UnitTests.Contracts.Execution;

public class CodexLoginStatusTests
{
    [Fact]
    public void A_ChatGPT_sign_in_is_read_as_ending_a_while_after_Codex_last_refreshed_it()
    {
        var seen = CodexLoginStatus.Read("""{"chatGpt":true,"lastRefresh":"2026-12-01T10:00:00.123456Z"}""");

        Assert.Equal(new SignInSeen(true, new DateTimeOffset(2026, 12, 1, 10, 0, 0, 123, 456, TimeSpan.Zero) + CodexLoginStatus.LastsUnrefreshedFor), seen);
    }

    [Fact]
    public void A_ChatGPT_sign_in_never_refreshed_is_signed_in_with_no_end_known()
    {
        Assert.Equal(new SignInSeen(true, null), CodexLoginStatus.Read("""{"chatGpt":true,"lastRefresh":""}"""));
    }

    [Theory]
    [InlineData("""{"chatGpt":false,"lastRefresh":""}""")]
    [InlineData("""{"chatGpt":false,"lastRefresh":"2026-12-01T10:00:00Z"}""")]
    public void A_volume_not_signed_in_to_ChatGPT_is_not_signed_in(string status)
    {
        Assert.Equal(new SignInSeen(false, null), CodexLoginStatus.Read(status));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Logged in using ChatGPT")]
    [InlineData("[]")]
    public void Output_that_is_no_status_says_nothing(string status)
    {
        Assert.Null(CodexLoginStatus.Read(status));
    }

    [Fact]
    public void The_check_runs_Codexs_own_status_and_prints_only_whether_it_is_ChatGPT_and_when_it_last_refreshed()
    {
        Assert.Contains("codex login status 2>&1 | grep -qx 'Logged in using ChatGPT'", CodexLoginStatus.Script);
        Assert.Contains("\"last_refresh\"", CodexLoginStatus.Script);
        Assert.Contains("\"$CODEX_HOME/auth.json\"", CodexLoginStatus.Script);
        Assert.Contains("printf '{\"chatGpt\":%s,\"lastRefresh\":\"%s\"}\\n'", CodexLoginStatus.Script);
        Assert.DoesNotContain("cat ", CodexLoginStatus.Script);
    }
}
