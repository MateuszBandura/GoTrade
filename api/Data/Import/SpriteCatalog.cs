namespace api.Data.Import;

// Every sprite we can serve (pogo_assets + Sprites/manual), looked up by file STEM -
// the name without ".icon.png". The stem is what Pokemon.SpriteName / PokemonCostume.SpriteName store:
//   pm25                        -> pm25.icon.png        shiny: pm25.s.icon.png
//   pm77.fGALARIAN.cFALL_2023   -> pm77.fGALARIAN.cFALL_2023.icon.png
// pogo_assets naming is irregular (pm201.fUNOWN_A, pm646.fNORMAL, pm327.f00), so the importer tries
// the known patterns against the real file list instead of building one name and hoping.
public class SpriteCatalog
{
    private const string Suffix = ".icon.png";

    // Stem -> the stem as the file actually spells it. Case-insensitive because pogo_assets is
    // inconsistent (pm133.cMay_2023), while the file on disk and in the URL needs the real spelling
    private readonly Dictionary<string, string> stems = new(StringComparer.OrdinalIgnoreCase);

    // Portraits (*.portrait.png) and anything else that isn't an icon are skipped
    public SpriteCatalog(IEnumerable<string> fileNames)
    {
        foreach (var fileName in fileNames.Where(f => f.EndsWith(Suffix)))
        {
            var stem = fileName[..^Suffix.Length];
            stems.TryAdd(stem, stem); // pm133.cMay_2023 next to pm133.cMAY_2023 -> first one wins
        }
    }

    public int Count => stems.Count;

    public static string FileName(string stem) => stem + Suffix;

    // The stem with the file's real spelling, or null if there is no such file
    public string? Find(string stem) => stems.GetValueOrDefault(stem);

    // Shiny sprite of a stem, or null. Its existence also tells whether a costume has a shiny
    public string? FindShiny(string stem) => Find(stem + ".s");

    // A form's own sprite:
    //   NORMAL  -> pm25,           or pm646.fNORMAL (Kyurem: no plain file)
    //   other   -> pm52.fALOLA,    or pm201.fUNOWN_A (species prefix: Unown, Burmy, ...)
    // F costumes go through here too - for the game master they are forms (PIKACHU_WCS_2022)
    public string? FindForm(int dex, string speciesCode, string formCode) =>
        formCode == "NORMAL"
            ? Find($"pm{dex}") ?? Find($"pm{dex}.fNORMAL")
            : Find($"pm{dex}.f{formCode}") ?? Find($"pm{dex}.f{speciesCode}_{formCode}");

    // A C costume's own sprite: pm1.cJAN_2020_NOEVOLVE, pm77.fGALARIAN.cGOFEST_2021_NOEVOLVE
    public string? FindCostume(int dex, string rowFormCode, string costumeCode) =>
        rowFormCode == "NORMAL"
            ? Find($"pm{dex}.c{costumeCode}")
            : Find($"pm{dex}.f{rowFormCode}.c{costumeCode}");
}
