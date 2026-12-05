using System.Net;
using Sofa.Contracts;
using Sofa.Contracts.Identity;

namespace Sofa.Intake.Reports;

public sealed class IdentityUsers(HttpClient identity)
{
    public static readonly Uri Address = new($"http://{SofaServices.Identity}");

    public async Task<string?> NameOfAsync(Guid userId, CancellationToken cancellation)
    {
        using var response = await identity.GetAsync($"/users/{userId}", cancellation);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UserProfile>(cancellation))?.Name;
    }

    public async Task<string> NamedAsync(Guid? userId, string? gitHubLogin, CancellationToken cancellation) =>
        (userId is { } id ? await NameOfAsync(id, cancellation) : null)
        ?? (gitHubLogin is { } login ? $"@{login} on GitHub" : "a User on GitHub");
}
