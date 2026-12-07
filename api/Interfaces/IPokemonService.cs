using api.DTOs;

namespace api.Interfaces;

// Read-only access to the reference data (Pokemon, costumes) - only the importer writes it
public interface IPokemonService
{
    // The whole released catalog (~1.2k forms), dex order, base form first in each species
    Task<List<PokemonDto>> GetReleasedAsync();

    // Costumes of one form. null = no such released Pokemon (the controller turns it into a 404);
    // an empty list = it exists but has no costumes
    Task<List<CostumeDto>?> GetCostumesAsync(int pokemonId);
}
