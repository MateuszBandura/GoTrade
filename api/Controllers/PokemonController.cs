using api.DTOs;
using api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace api.Controllers;

// Public reference data - no [Authorize], Explore works without logging in.
// The /// comments end up in the OpenAPI document (GenerateDocumentationFile in api.csproj)
public class PokemonController(IPokemonService pokemonService) : BaseApiController
{
    /// <summary>All released Pokemon forms.</summary>
    /// <remarks>
    /// The whole catalog in one response (~1.2k forms): the client loads it once and filters locally.
    /// Sorted by dex number, the base form first within each species.
    /// </remarks>
    [HttpGet]
    public async Task<ActionResult<List<PokemonDto>>> GetPokemon()
    {
        return await pokemonService.GetReleasedAsync();
    }

    /// <summary>Costumes available for one released Pokemon form.</summary>
    /// <param name="id">Pokemon (form) Id from GET /api/pokemon.</param>
    /// <response code="200">The costumes; an empty list if the form has none.</response>
    /// <response code="404">No released Pokemon with this Id.</response>
    [HttpGet("{id:int}/costumes")]
    // Once any ProducesResponseType is listed, the 200 isn't inferred anymore - list it too.
    // No type given = the T from ActionResult<T>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CostumeDto>>> GetCostumes(int id)
    {
        var costumes = await pokemonService.GetCostumesAsync(id);
        if (costumes is null) return NotFound();

        return costumes;
    }
}
