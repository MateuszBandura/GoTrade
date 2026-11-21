using api.Data;
using api.Entities;
using api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace api.Services;

public class RefreshTokenService(AppDbContext db, ITokenService tokenService) : IRefreshTokenService
{
    public async Task<string> IssueAsync(string userId)
    {
        var token = AddToken(userId, familyId: Guid.NewGuid(), DateTime.UtcNow);
        await db.SaveChangesAsync();
        return token;
    }

    public async Task<RefreshResult?> RefreshAsync(string token)
    {
        var hash = tokenService.HashRefreshToken(token);
        var stored = await db.RefreshTokens
            .Include(rt => rt.User)
            .SingleOrDefaultAsync(rt => rt.TokenHash == hash);

        var now = DateTime.UtcNow;

        // Not ours, logged out / family burned, or simply too old
        if (stored is null || stored.RevokedAt != null || stored.ExpiresAt <= now) return null;

        if (stored.RotatedAt is null)
        {
            // Normal case: use this token up, a new one replaces it below
            stored.RotatedAt = now;
        }
        else if (now - stored.RotatedAt > AuthSettings.RefreshReuseGracePeriod)
        {
            // Used up long ago and shown again: someone kept a copy. We can't tell the thief
            // from the user, so the whole session dies - both sides have to log in again
            await RevokeFamilyAsync(stored.FamilyId, now);
            return null;
        }
        // else: used up seconds ago = another tab refreshed at the same moment. Not theft,
        // that tab gets its own new token in the same family

        var newToken = AddToken(stored.UserId, stored.FamilyId, now);
        await db.SaveChangesAsync();

        return new RefreshResult(stored.User, newToken);
    }

    public async Task RevokeAsync(string token)
    {
        var hash = tokenService.HashRefreshToken(token);
        var familyId = await db.RefreshTokens
            .Where(rt => rt.TokenHash == hash)
            .Select(rt => (Guid?)rt.FamilyId)
            .SingleOrDefaultAsync();

        // Unknown token: nothing to revoke, logout still succeeds for the client
        if (familyId is null) return;

        await RevokeFamilyAsync(familyId.Value, DateTime.UtcNow);
    }

    // Adds the row (saved by the caller), returns the RAW token - the DB only ever sees the hash
    private string AddToken(string userId, Guid familyId, DateTime now)
    {
        var (token, hash) = tokenService.CreateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = hash,
            FamilyId = familyId,
            CreatedAt = now,
            ExpiresAt = now.Add(AuthSettings.RefreshTokenLifetime),
        });

        return token;
    }

    // One UPDATE statement straight in the DB, without loading the rows first
    private Task RevokeFamilyAsync(Guid familyId, DateTime now) =>
        db.RefreshTokens
            .Where(rt => rt.FamilyId == familyId && rt.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(rt => rt.RevokedAt, now));
}
