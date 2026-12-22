using api.Enums;

namespace api.DTOs;

/// <summary>One listing, with what the UI needs to show it (names, sprite) already joined in.</summary>
public class ListingDto
{
    public int Id { get; set; }

    public ListingKind Kind { get; set; }

    public ListingStatus Status { get; set; }

    /// <summary>The author's username. Never the friend code - that one stays private.</summary>
    public string TrainerUsername { get; set; } = string.Empty;

    public int PokemonId { get; set; }

    /// <summary>Display name with the form, e.g. "Meowth (Alola)".</summary>
    public string PokemonName { get; set; } = string.Empty;

    public int DexNumber { get; set; }

    /// <summary>
    /// Sprite file stem: the costume's sprite when a costume is chosen, otherwise the form's.
    /// The client adds .s for a shiny listing. Null = no sprite, show a placeholder.
    /// </summary>
    public string? SpriteName { get; set; }

    /// <summary>On a Want, null = don't care (the same for every attribute below).</summary>
    public bool? IsShiny { get; set; }

    public bool? HasCostume { get; set; }

    public int? CostumeId { get; set; }

    /// <summary>e.g. "Jan 2020". Null when no specific costume is chosen.</summary>
    public string? CostumeName { get; set; }

    public MaxType? MaxType { get; set; }

    public bool? HasBackground { get; set; }

    /// <summary>Free text, PUBLIC: everyone browsing /api/listings sees it.</summary>
    public string? Notes { get; set; }

    /// <summary>UTC.</summary>
    public DateTime CreatedAt { get; set; }
}
