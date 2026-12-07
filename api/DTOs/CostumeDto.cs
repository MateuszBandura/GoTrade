namespace api.DTOs;

/// <summary>A costume one Pokemon form can wear.</summary>
public class CostumeDto
{
    public int Id { get; set; }

    /// <summary>e.g. "Jan 2020" (the code without the _NOEVOLVE suffix, words title-cased).</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Sprite file stem of this form in this costume - same rules as PokemonDto.SpriteName.
    /// For costumes too new to have a sprite, this is the plain form's sprite.
    /// </summary>
    public string? SpriteName { get; set; }

    /// <summary>Per costume: many costumes have no shiny even when the species does.</summary>
    public bool ShinyAvailable { get; set; }
}
