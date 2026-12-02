using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Intake;

namespace Sofa.AgentGateway.WorkItems;

public sealed class IntakeRequests(HttpClient intake)
{
    public static readonly Uri Address = new($"http://{SofaServices.Intake}");

    public async Task<RequestRead> RequestNowAsync(Guid workspaceId, Guid requestId, CancellationToken cancellation)
    {
        try
        {
            using var response = await intake.GetAsync($"/workspaces/{workspaceId}/requests/{requestId}/now", cancellation);
            if (response.IsSuccessStatusCode)
            {
                return new RequestRead.Now((await response.Content.ReadFromJsonAsync<RequestNow>(cancellation))!);
            }

            return new RequestRead.Unread(response.StatusCode switch
            {
                HttpStatusCode.NotFound => "Intake has no such Request.",
                HttpStatusCode.Gone => "the issue is no longer on GitHub, or Sofa may no longer read it.",
                _ => $"Intake answered {(int)response.StatusCode}.",
            });
        }
        catch (HttpRequestException failed)
        {
            return new RequestRead.Unread($"Intake couldn't be reached: {failed.Message}");
        }
    }
}
