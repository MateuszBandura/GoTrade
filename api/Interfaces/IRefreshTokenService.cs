using api.Entities;

namespace api.Interfaces;

public interface IRefreshTokenService
{
    // Login / register: starts a new family, returns the raw token for the cookie
    Task<string> IssueAsync(string userId);

    // Rotates the token. null = refused (unknown, expired, revoked or reused) -> the client must log in
    Task<RefreshResult?> RefreshAsync(string token);

    // Logout: revokes the whole family, i.e. this login session on this device
    Task RevokeAsync(string token);
}

public record RefreshResult(AppUser User, string RefreshToken);
