using Microsoft.AspNetCore.Builder;

namespace Sofa.AppGateway.Labels;

public static class LabelEndpoints
{
    public static RouteGroupBuilder MapLabels(this RouteGroupBuilder workspace)
    {
        workspace.MapGet("/labels", () => "labels");
        return workspace;
    }
}
