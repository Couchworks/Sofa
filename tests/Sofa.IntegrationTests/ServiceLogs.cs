using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;

namespace Sofa.IntegrationTests;

public static class ServiceLogs
{
    public static async Task<List<string>> LoggedAsync(SofaApp sofa, string service, Func<string, bool> matching, int times = 1)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Eventually.Within);
        var logs = sofa.App.Services.GetRequiredService<ResourceLoggerService>();
        var resource = sofa.App.Services.GetRequiredService<DistributedApplicationModel>().Resources.Single(r => r.Name == service);
        var logged = new List<string>();
        try
        {
            await foreach (var batch in logs.WatchAsync(resource).WithCancellation(timeout.Token))
            {
                logged.AddRange(batch.Select(line => line.Content).Where(matching));
                if (logged.Count >= times)
                {
                    return logged;
                }
            }
        }
        catch (OperationCanceledException) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
        }

        throw new TimeoutException($"{service} logged it {logged.Count} of {times} times within {Eventually.Within}.");
    }
}
