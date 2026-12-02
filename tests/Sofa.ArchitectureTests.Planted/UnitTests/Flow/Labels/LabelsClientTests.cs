using Sofa.Flow.Labels;

namespace Sofa.UnitTests.Flow.Labels;

public sealed class LabelsClientTests
{
    public Task<string> Reads_the_labels_names() => new LabelsClient(new HttpClient(new Answering())).NamesAsync(CancellationToken.None);

    private sealed class Answering : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage());
    }
}
