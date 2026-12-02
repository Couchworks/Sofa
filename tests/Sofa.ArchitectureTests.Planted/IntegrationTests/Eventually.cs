namespace Sofa.IntegrationTests;

public static class Eventually
{
    public static async Task<T> EventuallyAsync<T>(Func<Task<T?>> find)
    {
        while (true)
        {
            if (await find() is { } found)
            {
                return found;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(200));
        }
    }
}
