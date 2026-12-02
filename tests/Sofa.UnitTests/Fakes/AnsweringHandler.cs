using System.Net;
using System.Text;
using System.Text.Json;

namespace Sofa.UnitTests.Fakes;

public sealed class AnsweringHandler : HttpMessageHandler
{
    private readonly List<Answer> _answers = [];

    public List<AskedRequest> Asked { get; } = [];

    public IEnumerable<string> Bodies => Asked.Select(asked => asked.Body).OfType<string>();

    public AnsweringHandler Answering(HttpMethod method, string path, object? body = null, HttpStatusCode status = HttpStatusCode.OK) =>
        Add(new Answer(method, path, status, JsonOf(body), []));

    public AnsweringHandler AnsweringPage(string pathAndQuery, object body, string? next)
    {
        var link = next is null ? [] : new[] { ("Link", $"<{next}>; rel=\"next\"") };
        return Add(new Answer(HttpMethod.Get, pathAndQuery, HttpStatusCode.OK, JsonOf(body), link));
    }

    public AnsweringHandler AnsweringAnything(HttpStatusCode status, object? body = null) =>
        Add(new Answer(null, null, status, JsonOf(body), []));

    public HttpClient ClientAt(Uri address) => new(this) { BaseAddress = address };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Asked.Add(new AskedRequest(request.Method, request.RequestUri!, body));
        var answer = _answers.FirstOrDefault(answer => answer.Fits(request));
        var response = new HttpResponseMessage(answer?.Status ?? HttpStatusCode.NotFound) { RequestMessage = request };
        if (answer?.Json is { } json)
        {
            response.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        foreach (var (name, value) in answer?.Headers ?? [])
        {
            response.Headers.Add(name, value);
        }

        return response;
    }

    private AnsweringHandler Add(Answer answer)
    {
        _answers.Add(answer);
        return this;
    }

    private static string? JsonOf(object? body) => body switch
    {
        null => null,
        string json => json,
        _ => JsonSerializer.Serialize(body, JsonSerializerOptions.Web),
    };

    public sealed record AskedRequest(HttpMethod Method, Uri Uri, string? Body);

    private sealed record Answer(HttpMethod? Method, string? Path, HttpStatusCode Status, string? Json, (string Name, string Value)[] Headers)
    {
        public bool Fits(HttpRequestMessage request) =>
            (Method is null || Method == request.Method)
            && (Path is null || Path == request.RequestUri!.AbsolutePath || Path == request.RequestUri.PathAndQuery);
    }
}
