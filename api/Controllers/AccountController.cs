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
    [HttpPost("register")]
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

    [HttpPost("login")]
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
    [HttpPost("refresh")]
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

    [HttpPost("logout")]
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
