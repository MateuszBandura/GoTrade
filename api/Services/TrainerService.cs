using api.Data;
using api.DTOs;
using api.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace api.Services;

// ILookupNormalizer = the same normalizer Identity used to fill NormalizedUserName at registration.
// Comparing against that indexed column (UserNameIndex) is case-insensitive and needs no
// ToUpper() / ILIKE in SQL, so the unique index is used
public class TrainerService(AppDbContext db, ILookupNormalizer normalizer) : ITrainerService
{
    public async Task<TrainerProfileDto?> GetProfileAsync(string username)
    {
        var normalized = normalizer.NormalizeName(username);

        return await db.Trainers
            .Where(t => t.User.NormalizedUserName == normalized)
            .Select(t => new TrainerProfileDto
            {
                // The stored spelling ("ojej"), not the one from the URL ("OJEJ").
                // Registration always sets it; the ! is only for IdentityUser's nullable type
                Username = t.User.UserName!,
                Team = t.Team,
                Level = t.Level,
                MemberSince = t.Created,
            })
            .SingleOrDefaultAsync();
    }

    public async Task<string?> FindIdAsync(string username)
    {
        var normalized = normalizer.NormalizeName(username);

        return await db.Trainers
            .Where(t => t.User.NormalizedUserName == normalized)
            .Select(t => t.Id)
            .SingleOrDefaultAsync();
    }
}
