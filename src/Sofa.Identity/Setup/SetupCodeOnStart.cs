using Microsoft.EntityFrameworkCore;
using Sofa.Identity.Data;

namespace Sofa.Identity.Setup;

public sealed partial class SetupCodeOnStart(IServiceScopeFactory scopes, ILogger<SetupCodeOnStart> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        var installation = await db.Installations.SingleOrDefaultAsync(stopping);
        if (installation is null)
        {
            installation = new Installation();
            db.Installations.Add(installation);
        }

        if (installation.IsSetUp)
        {
            return;
        }

        var code = SetupCodes.Issue();
        installation.SetupCodeHash = SetupCodes.Hash(code);
        await db.SaveChangesAsync(stopping);

        LogSetupCode(code);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Sofa is not set up yet. Open it and enter this setup code: {SetupCode}")]
    private partial void LogSetupCode(string setupCode);
}
