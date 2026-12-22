using System.Security.Claims;

namespace api.Extensions;

public static class ClaimsPrincipalExtensions
{
    // The logged-in user's Id (= Trainer.Id), from the token TokenService signed.
    // The ONLY source of "who is asking" - never an Id sent in the request body or URL.
    // Throws instead of returning null: under [Authorize] the claim is always there,
    // so a missing one is a bug, not a normal case.
    public static string GetUserId(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? throw new InvalidOperationException("No user id in the token");
    }

    // For PUBLIC endpoints that behave a bit differently for a logged-in caller.
    // null = a guest - or a token that is missing, invalid or expired: without [Authorize]
    // there is no 401, the request simply runs as anonymous.
    public static string? FindUserId(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
