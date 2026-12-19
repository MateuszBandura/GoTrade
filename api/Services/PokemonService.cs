using api.Data;
using api.DTOs;
using api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace api.Services;

// Select(... new Dto) straight in the query: EF builds the SQL from it and asks only for the
// columns the DTO needs. The result isn't an entity, so nothing is tracked (no AsNoTracking needed).
public class PokemonService(AppDbContext db) : IPokemonService
{
    public async Task<List<PokemonDto>> GetReleasedAsync()
    {
        return await db.Pokemon
            .Where(p => p.IsReleased)
            .OrderBy(p => p.DexNumber)
            // false sorts before true -> NORMAL first; otherwise "Meowth (Alola)" (ALOLA < NORMAL)
            // would come before plain Meowth
            .ThenBy(p => p.FormCode != "NORMAL")
            .ThenBy(p => p.FormCode)
            .Select(p => new PokemonDto
            {
                Id = p.Id,
                DexNumber = p.DexNumber,
                Name = p.Name,
                SpriteName = p.SpriteName,
                ShinyAvailable = p.ShinyAvailable,
                DynamaxAvailable = p.DynamaxAvailable,
                GigantamaxAvailable = p.GigantamaxAvailable,
                // Any() on a navigation = EXISTS (...) in the SQL - the costumes themselves aren't read
                HasCostumes = p.PokemonCostumes.Any(),
            })
            .ToListAsync();
    }

    public async Task<List<CostumeDto>?> GetCostumesAsync(int pokemonId)
    {
        // Separate check, so "doesn't exist" (404) and "exists, no costumes" ([]) stay different answers.
        // Unreleased counts as not existing - the catalog doesn't show them either
        var exists = await db.Pokemon.AnyAsync(p => p.Id == pokemonId && p.IsReleased);
        if (!exists) return null;

        return await db.PokemonCostumes
            .Where(pc => pc.PokemonId == pokemonId)
            .OrderBy(pc => pc.Costume.DisplayName)
            .Select(pc => new CostumeDto
            {
                Id = pc.CostumeId,
                // Navigation inside Select = a JOIN in the SQL, no Include needed
                DisplayName = pc.Costume.DisplayName,
                SpriteName = pc.SpriteName,
                ShinyAvailable = pc.ShinyAvailable,
            })
            .ToListAsync();
    }
}
