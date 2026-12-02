using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using Sofa.Identity.Data;

namespace Sofa.Identity.Tokens;

public static class TokenStartup
{
    public static async Task PrepareTokensAsync(this WebApplication app, CancellationToken cancellation = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<TokenKeys>().LoadOrCreateAsync(
            services.GetRequiredService<IdentityDb>(), services.GetRequiredService<TimeProvider>(), cancellation);
        await Clients.RegisterAsync(
            services.GetRequiredService<IOpenIddictApplicationManager>(),
            services.GetRequiredService<IOptions<ClientOptions>>().Value,
            cancellation);
    }
}
