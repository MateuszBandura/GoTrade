using api.DTOs;
using api.Entities;
using api.Extensions;
using api.Interfaces;
using api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

// Access token (JWT) goes back in the JSON body - the client keeps it in memory only.
// Refresh token goes into an HttpOnly cookie - JavaScript can't read it, so XSS can't steal it.
public class AccountController(UserManager<AppUser> userManager,
                            SignInManager<AppUser> signInManager,
                            ITokenService tokenService,
                            IRefreshTokenService refreshTokenService) : BaseApiController
{
    // Lowercase on purpose: the cookie Path is case-sensitive, /api/Account would not get it
    // (the controller part is lowercased by LowercaseRouteTransformer)

    /// <summary>Creates an account and logs it in.</summary>
    /// <remarks>Also sets the refresh token cookie, like login.</remarks>
    /// <response code="200">Registered and logged in: username + access token.</response>
    /// <response code="400">
    /// Invalid input. Two shapes: field validation (ValidationProblemDetails, below), or Identity errors
    /// (username/email taken, weak password) as a list of `{ "code", "description" }`.
    /// </response>
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Register(RegisterDto dto)
    {
        var user = new AppUser
        {
            UserName = dto.Username,
            Email = dto.Email,
            Trainer = new Trainer
            {
                FriendCode = dto.FriendCode
            }
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded) return BadRequest(result.Errors);

        SetRefreshCookie(await refreshTokenService.IssueAsync(user.Id));
        return user.ToDto(tokenService);
    }

    /// <summary>Logs in with email and password.</summary>
    /// <remarks>
    /// Returns the access token in the body and sets the refresh token as an HttpOnly cookie
    /// (Path=/api/account, 14 days). Each login starts a new session (token family).
    /// </remarks>
    /// <response code="200">Logged in: username + access token.</response>
    /// <response code="401">Wrong email or password (the same answer for both, on purpose).</response>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Login(LoginDto dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);
        if (user is null) return Unauthorized("Invalid credentials");

        var result = await signInManager.CheckPasswordSignInAsync(user, dto.Password, false);
        if(!result.Succeeded) return Unauthorized("Invalid credentials");

        SetRefreshCookie(await refreshTokenService.IssueAsync(user.Id));
        return user.ToDto(tokenService);
    }

    // No [Authorize]: the access token is usually already expired when this is called.
    // The cookie is the proof of identity here
    /// <summary>Gets a new access token using the refresh token cookie.</summary>
    /// <remarks>
    /// No body and no Authorization header - the browser sends the cookie by itself.
    /// The cookie is rotated: the old refresh token is used up and a new one is set.
    /// Showing a used-up token again (after a 1-minute grace period) ends the whole session.
    /// </remarks>
    /// <response code="200">A new access token (and a new cookie).</response>
    /// <response code="401">No cookie, or the token is expired / revoked / reused. The cookie is deleted; log in again.</response>
    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Refresh()
    {
        var token = Request.Cookies[AuthSettings.RefreshCookieName];
        if (token is null) return Unauthorized();

        var result = await refreshTokenService.RefreshAsync(token);
        if (result is null)
        {
            // Dead token - don't let the browser keep sending it
            DeleteRefreshCookie();
            return Unauthorized();
        }

        SetRefreshCookie(result.RefreshToken);
        return result.User.ToDto(tokenService);
    }

    /// <summary>Logs out on this device.</summary>
    /// <remarks>
    /// Revokes the session behind the refresh token cookie and deletes the cookie. Always succeeds,
    /// even without a cookie. The access token stays valid until it expires (max 15 minutes) -
    /// the client simply forgets it.
    /// </remarks>
    /// <response code="204">Logged out.</response>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Logout()
    {
        var token = Request.Cookies[AuthSettings.RefreshCookieName];
        if (token is not null) await refreshTokenService.RevokeAsync(token);

        DeleteRefreshCookie();
        return NoContent();
    }

    private void SetRefreshCookie(string token)
    {
        var options = RefreshCookieOptions();
        options.Expires = DateTimeOffset.UtcNow.Add(AuthSettings.RefreshTokenLifetime);
        Response.Cookies.Append(AuthSettings.RefreshCookieName, token, options);
    }

    // Deleting only works with the same Path as when the cookie was set
    private void DeleteRefreshCookie() =>
        Response.Cookies.Delete(AuthSettings.RefreshCookieName, RefreshCookieOptions());

    private static CookieOptions RefreshCookieOptions() => new()
    {
        HttpOnly = true,                // invisible to JavaScript
        Secure = true,                  // HTTPS only
        SameSite = SameSiteMode.Strict, // never sent on requests started by another site (CSRF)
        Path = "/api/account",          // sent only to these endpoints, not with every request
    };
}
