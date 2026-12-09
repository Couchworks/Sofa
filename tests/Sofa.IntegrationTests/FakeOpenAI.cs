using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Sofa.IntegrationTests;

public sealed class FakeOpenAI : IAsyncDisposable
{
    public const string Answer = "answered by the fake OpenAI";

    private readonly WebApplication _server;

    public ConcurrentQueue<(string Path, string? Authorization)> Requests { get; } = new();

    public int Port { get; private set; }

    public Uri AsAContainerReachesIt => new($"http://host.docker.internal:{Port}");

    private FakeOpenAI()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://0.0.0.0:0");
        builder.Logging.ClearProviders();
        _server = builder.Build();
        _server.Map("/v1/{**rest}", (HttpRequest request) =>
        {
            Requests.Enqueue((request.Path, request.Headers.Authorization.ToString()));
            return Results.Text(Answer);
        });
    }

    public static async Task<FakeOpenAI> StartAsync(CancellationToken cancellation)
    {
        var openAI = new FakeOpenAI();
        await openAI._server.StartAsync(cancellation);
        var address = openAI._server.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        openAI.Port = new Uri(address.Replace("0.0.0.0", "localhost", StringComparison.Ordinal)).Port;
        return openAI;
    }

    public async ValueTask DisposeAsync() => await _server.DisposeAsync();
}
