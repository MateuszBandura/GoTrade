namespace api.DTOs;

/// <summary>One released Pokemon form, as the catalog lists it.</summary>
public class PokemonDto
{
    /// <summary>Use this to refer to the form (listings, costumes). Not stable across databases.</summary>
    public int Id { get; set; }

    public int DexNumber { get; set; }

    /// <summary>Display name with the form, e.g. "Meowth (Alola)".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Sprite file stem: /sprites/{spriteName}.icon.png, shiny /sprites/{spriteName}.s.icon.png.
    /// Null = no sprite exists, show a placeholder.
    /// </summary>
    public string? SpriteName { get; set; }

    /// <summary>Per species (all forms share it). A hint for the UI, not a hard rule.</summary>
    public bool ShinyAvailable { get; set; }

    public bool DynamaxAvailable { get; set; }

    public bool GigantamaxAvailable { get; set; }

    /// <summary>
    /// Whether this form has any costume in our data (GET /api/pokemon/{id}/costumes is non-empty).
    /// A listing may set hasCostume = true only when it does.
    /// </summary>
    public bool HasCostumes { get; set; }
}
