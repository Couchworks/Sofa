namespace Sofa.IntegrationTests;

public static class Eventually
{
    public static readonly TimeSpan Within = TimeSpan.FromSeconds(120);

    private static readonly TimeSpan LooksAgainAfter = TimeSpan.FromMilliseconds(200);

    public static async Task<T> EventuallyAsync<T>(Func<Task<T?>> find, Func<string>? whyNot = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Within);
        try
        {
            while (true)
            {
                if (await find() is { } found)
                {
                    return found;
                }

                await Task.Delay(LooksAgainAfter, timeout.Token);
            }
        }
        catch (OperationCanceledException) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(whyNot?.Invoke() ?? $"It didn't happen within {Within}.");
        }
    }
}
