namespace api.Entities;

// Long-lived token that buys a new short-lived access token (JWT).
// The client gets the raw value in an HttpOnly cookie; the DB keeps only its SHA-256 hash,
// so a leaked table gives nobody a working token (same idea as password hashes).
//
// Every refresh ROTATES the token: the old one is used up, a new one is issued in the same family.
//   RotatedAt set -> used up by a normal refresh. Shown again within the grace window = another
//                    browser tab racing us (fine); later = someone kept a copy (stolen) -> revoke family
//   RevokedAt set -> dead for good (logout, or the whole family revoked after a reuse)
public class RefreshToken
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public string TokenHash { get; set; } = null!;

    // All tokens descended from one login. Reuse of a used-up token revokes the whole family
    public Guid FamilyId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    public DateTime? RotatedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public AppUser User { get; set; } = null!;
}
