namespace Sofa.AppGateway.Status;

public static class StatusEndpoints
{
    public static RouteGroupBuilder MapStatus(this RouteGroupBuilder api)
    {
        api.MapGet("/status", (TimeProvider time, IHostEnvironment environment) =>
                new Status("Sofa", environment.EnvironmentName, time.GetUtcNow()))
            .AllowAnonymous()
            .WithName("GetStatus")
            .WithSummary("Whether the App Gateway is up.");

        return api;
    }
}
