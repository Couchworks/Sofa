using System.Net;
using Sofa.Connections.GitHub;
using Sofa.UnitTests.Fakes;

namespace Sofa.UnitTests.Connections.GitHub;

public class GitHubApiTests
{
    private static readonly Uri GitHub = new("https://api.github.test/");
    private static readonly DateTimeOffset Noon = new(2026, 11, 27, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Pages_through_deliveries_until_it_reaches_those_already_checked()
    {
        var pages = new AnsweringHandler()
            .AnsweringPage("/app/hook/deliveries?per_page=100", Deliveries(1, Noon.AddMinutes(30), Noon.AddMinutes(20)), $"{GitHub}app/hook/deliveries?per_page=100&cursor=b")
            .AnsweringPage("/app/hook/deliveries?per_page=100&cursor=b", Deliveries(2, Noon.AddMinutes(10), Noon.AddMinutes(-10)), $"{GitHub}app/hook/deliveries?per_page=100&cursor=c")
            .AnsweringPage("/app/hook/deliveries?per_page=100&cursor=c", Deliveries(3, Noon.AddMinutes(-20)), null);
        var api = new GitHubApi(pages.ClientAt(GitHub));

        var deliveries = await api.DeliveriesSince("jwt", Noon, TestContext.Current.CancellationToken);

        Assert.Equal(3, deliveries.Count);
        Assert.Equal(2, pages.Asked.Count);
    }

    [Fact]
    public async Task Says_what_GitHub_refused()
    {
        var api = new GitHubApi(new AnsweringHandler().AnsweringAnything(HttpStatusCode.NotFound, """{"message":"Not Found"}""").ClientAt(GitHub));

        var refused = await Assert.ThrowsAsync<GitHubRefused>(() =>
            api.ConvertManifest("code", TestContext.Current.CancellationToken));

        Assert.Equal(404, refused.Status);
    }

    private static object[] Deliveries(int page, params DateTimeOffset[] deliveredAt) =>
    [
        .. deliveredAt.Select((at, i) => new
        {
            id = page * 10 + i, guid = Guid.NewGuid(), delivered_at = at, redelivery = false,
            status_code = 500, @event = "issues", action = "labeled",
        }),
    ];
}
