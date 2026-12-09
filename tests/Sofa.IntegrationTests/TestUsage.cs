using System.Net;
using System.Net.Http.Json;

namespace Sofa.IntegrationTests;

public sealed class TestUsage(SofaApp sofa)
{
    private readonly TestRuns _runs = new(sofa);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static DateOnly DayOf(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);

    public async Task<HttpResponseMessage> AskAsync(WebClientSignIn user, DateOnly from, DateOnly to, string by) =>
        await user.GetWithTokenAsync($"{await _runs.WorkspaceApiAsync()}/usage?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&by={by}", Cancellation);

    public async Task<Usage> ReadAsync(WebClientSignIn user, DateOnly from, DateOnly to, string by)
    {
        using var read = await AskAsync(user, from, to, by);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        return (await read.Content.ReadFromJsonAsync<Usage>(Cancellation))!;
    }

    public async Task<Usage> UntilAsync(WebClientSignIn user, DateOnly day, string by, Func<Usage, bool> until)
    {
        Usage? last = null;
        return await EventuallyAsync(
            async () =>
            {
                last = await ReadAsync(user, day, day, by);
                return until(last) ? last : null;
            },
            () => $"The Usage of {day} by {by} never got there; its rows were last {string.Join(", ", last?.Rows.Select(row => $"{row.Name}: {row.Figures}") ?? [])}");
    }

    public sealed record Usage(DateOnly From, DateOnly To, string By, List<Row> Rows, Figures Total);

    public sealed record Row(Guid? Id, string Name, Figures Figures);

    public sealed record Figures(
        int Runs,
        int RunsWithoutFigures,
        long DurationMs,
        long InputTokens,
        long OutputTokens,
        long CacheReadTokens,
        long CacheWrittenTokens,
        decimal Cost,
        int Screenshots,
        int PreviewsOpened,
        int RunsWithoutPrice = 0);
}
