using Microsoft.AspNetCore.Builder;
using Wolverine;

namespace Sofa.AppGateway.Labels;

public static class LabelEndpoints
{
    public static RouteGroupBuilder MapLabels(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/labels", () => "labels");
        return workspace;
    }

    public static async Task<string> CountALabelSeen(IMessageBus bus)
    {
        await bus.InvokeAsync(new object());
        return await bus.InvokeAsync<string>(new object());
    }
}
