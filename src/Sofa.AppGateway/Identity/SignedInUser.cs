using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sofa.AppGateway.Identity;

public static class SignedInUser
{
    public static Guid? IdOf(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(Claims.Subject), out var userId) ? userId : null;
}
