using System.Net;
using System.Net.Http.Json;
using Sofa.Contracts;

namespace Sofa.IntegrationTests;

public class RoundTripTests(SofaApp sofa)
{
    [Fact]
    public async Task A_ping_from_Flow_reaches_Execution_and_its_answer_comes_back()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var flow = sofa.CreateHttpClient(SofaServices.Flow);

        using var started = await flow.PostAsync("/diagnostics/round-trips", content: null, cancellation);
        Assert.Equal(HttpStatusCode.Accepted, started.StatusCode);
        var trip = await started.Content.ReadFromJsonAsync<RoundTrip>(cancellation);

        var answered = await EventuallyAsync(
            async () => await flow.GetFromJsonAsync<RoundTrip>($"/diagnostics/round-trips/{trip!.Id}", cancellation) is { Answered: true } seen ? seen : null,
            () => "Execution's answer to the ping never came back to Flow.");

        Assert.True(answered.Answered);
    }

    private sealed record RoundTrip(Guid Id, bool Answered);
}
