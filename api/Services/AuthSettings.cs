namespace api.Services;

// Token lifetimes in one place - TokenService, the refresh logic and the cookie all read them
public static class AuthSettings
{
    // Short: a stolen access token is useless after this
    public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);

    // Sliding: every refresh issues a new token valid for this long from now
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(14);

    // A used-up refresh token shown again within this window = another tab racing us, not theft
    public static readonly TimeSpan RefreshReuseGracePeriod = TimeSpan.FromMinutes(1);

    public const string RefreshCookieName = "refreshToken";
}
