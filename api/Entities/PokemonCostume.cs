using System.Text.Json.Serialization;
using api.Enums;

namespace api.Entities;

// Junction: which Pokemon (form) exists in which costume.
// PK = (PokemonId, CostumeId), configured in AppDbContext.
public class PokemonCostume
{
    public int PokemonId { get; set; }

    public int CostumeId { get; set; }

    public SpriteCode SpriteCode { get; set; }

    // Same rules as Pokemon.SpriteName. When the costume's own sprite is missing (new events
    // pogo_assets doesn't have yet) it falls back to the form's sprite without the costume.
    public string? SpriteName { get; set; }

    // Many costumes have no shiny even when the species does. The importer sets this from the
    // shiny sprite file (.s) existing; without the costume's own sprite it copies the species flag.
    public bool ShinyAvailable { get; set; }

    [JsonIgnore]
    public Pokemon Pokemon { get; set; } = null!;

    [JsonIgnore]
    public Costume Costume { get; set; } = null!;
}
