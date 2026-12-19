using System.ComponentModel.DataAnnotations;
using api.Enums;

namespace api.DTOs;

/// <summary>
/// A new listing for the logged-in trainer. A Have describes one caught Pokémon, so every attribute
/// must be set. On a Want, a null attribute means "don't care".
/// </summary>
public class CreateListingDto
{
    // Nullable + [Required]: a plain int would silently become 0 when the field is missing,
    // and a missing kind would silently become Have (the enum's first value)

    /// <summary>Pokémon form Id from GET /api/pokemon. Must be a released form.</summary>
    [Required]
    public int? PokemonId { get; set; }

    /// <summary>Have = I offer it, Want = I'm looking for it.</summary>
    [Required]
    // A second guard behind the JSON converter: only values the enum defines (Kind is stored as text
    // with no CHECK on its values, so an undefined one would reach the database)
    [EnumDataType(typeof(ListingKind))]
    public ListingKind? Kind { get; set; }

    /// <summary>
    /// Not checked against the catalog's shinyAvailable: that data is stale, a real new shiny must not be rejected.
    /// </summary>
    public bool? IsShiny { get; set; }

    /// <summary>true only for a form that has costumes (PokemonDto.hasCostumes).</summary>
    public bool? HasCostume { get; set; }

    /// <summary>
    /// Costume Id from GET /api/pokemon/{id}/costumes; requires hasCostume = true.
    /// A Have with hasCostume = true must set it; on a Want, null = any costume.
    /// </summary>
    public int? CostumeId { get; set; }

    /// <summary>
    /// Dynamax / Gigantamax must be available for this form, and can't go with hasCostume = true
    /// (no such Pokémon exist in the game today).
    /// </summary>
    [EnumDataType(typeof(MaxType))]
    public MaxType? MaxType { get; set; }

    public bool? HasBackground { get; set; }

    /// <summary>Free text, e.g. which background. Up to 500 characters.</summary>
    [StringLength(500)]
    public string? Notes { get; set; }
}
