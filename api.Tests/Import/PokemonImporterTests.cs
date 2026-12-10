using api.Data.Import;
using api.Data.Import.Parsed;

namespace api.Tests.Import;

// Tests for the pure helpers of PokemonImporter: no HTTP, no database, input in -> value out.
// They are "internal static" in the importer; api.csproj has <InternalsVisibleTo Include="api.Tests" />,
// so this project can call them like public methods. The rest of the importer (FETCH, SAVE)
// needs the network or Postgres - that's for integration tests later.
public class PokemonImporterTests
{
    // --- StripSpeciesPrefix ---

    [Theory]
    // The usual case: species + "_" + form
    [InlineData("MEOWTH", "MEOWTH_ALOLA", "ALOLA")]
    // The species code has an underscore itself - cutting at the first "_" would give MIME_GALARIAN
    [InlineData("MR_MIME", "MR_MIME_GALARIAN", "GALARIAN")]
    // The one known mismatch: Nidoran's form isn't prefixed with its species code.
    // The fallback cuts at the first "_" (and prints a WARN - harmless in a test)
    [InlineData("NIDORAN_FEMALE", "NIDORAN_NORMAL", "NORMAL")]
    public void StripSpeciesPrefix_ReturnsFormCode(string species, string form, string expected)
    {
        var formCode = PokemonImporter.StripSpeciesPrefix(species, form);

        Assert.Equal(expected, formCode);
    }

    // --- BuildName ---

    [Theory]
    // NORMAL is the base form -> just the species name, no "(Normal)"
    [InlineData("Meowth", "NORMAL", "Meowth")]
    // Other form -> in brackets, title case
    [InlineData("Meowth", "ALOLA", "Meowth (Alola)")]
    // Multi-word code -> "_" becomes a space, every word capitalised
    [InlineData("Shellos", "WEST_SEA", "Shellos (West Sea)")]
    public void BuildName_ReturnsDisplayName(string speciesName, string formCode, string expected)
    {
        var name = PokemonImporter.BuildName(speciesName, formCode);

        Assert.Equal(expected, name);
    }

    // --- ToCostume ---

    // ToCostume returns an entity with three values to check. One test may have several
    // asserts when they describe ONE behaviour - here: how a code is split into the three fields
    [Theory]
    // _NOEVOLVE suffix: flag set, suffix not in the display name
    [InlineData("JAN_2020_NOEVOLVE", "Jan 2020", true)]
    // No suffix: flag off, the whole code becomes the name
    [InlineData("FALL_2019", "Fall 2019", false)]
    public void ToCostume_SplitsNoEvolveSuffix(string code, string expectedName, bool expectedNoEvolve)
    {
        var costume = PokemonImporter.ToCostume(code);

        // Code stays complete - it's the natural key the next import matches on
        Assert.Equal(code, costume.Code);
        Assert.Equal(expectedName, costume.DisplayName);
        Assert.Equal(expectedNoEvolve, costume.NoEvolve);
    }

    // --- CostumeRowForm ---

    [Theory]
    // No form part in the sprite name -> the costume belongs to the NORMAL row
    [InlineData(null, "NORMAL")]
    // Size forms are skipped as rows (FormClassification) -> their costumes go to AVERAGE
    [InlineData("SMALL", "AVERAGE")]
    [InlineData("LARGE", "AVERAGE")]
    [InlineData("SUPER", "AVERAGE")]
    // Any other form keeps its own row
    [InlineData("GALARIAN", "GALARIAN")]
    public void CostumeRowForm_ReturnsRowForm(string? spriteForm, string expected)
    {
        var rowForm = PokemonImporter.CostumeRowForm(spriteForm);

        Assert.Equal(expected, rowForm);
    }

    // --- ParseSpriteCostumes ---
    // The result is a list, so the asserts are about collections. SpriteCostume is a record:
    // two records with the same values are Equal, so a whole record can be compared at once.

    // Shiny (.s) and female (.g2) files are copies of the same costume -> one record, not three
    [Fact]
    public void ParseSpriteCostumes_ShinyAndFemaleCopies_GiveOneRecord()
    {
        List<string> files =
        [
            "pm1.cJAN_2020_NOEVOLVE.icon.png",
            "pm1.cJAN_2020_NOEVOLVE.s.icon.png",
            "pm1.g2.cJAN_2020_NOEVOLVE.icon.png",
        ];

        var costumes = PokemonImporter.ParseSpriteCostumes(files);

        // Assert.Single: fails unless there is exactly one element, and returns it
        var costume = Assert.Single(costumes);
        Assert.Equal(new SpriteCostume(1, null, "JAN_2020_NOEVOLVE"), costume);
    }

    // The form part goes into FormCode. An empty "f" part (pm479.f...) means no form, like no "f" at all
    [Fact]
    public void ParseSpriteCostumes_FormPart_FillsFormCode()
    {
        List<string> files =
        [
            "pm77.fGALARIAN.cGOFEST_2021_NOEVOLVE.icon.png",
            "pm479.f.cHALLOWEEN_2023.icon.png",
        ];

        var costumes = PokemonImporter.ParseSpriteCostumes(files);

        // Assert.Equal on two lists: same length, same elements, same order
        List<SpriteCostume> expected =
        [
            new(77, "GALARIAN", "GOFEST_2021_NOEVOLVE"),
            new(479, null, "HALLOWEEN_2023"),
        ];
        Assert.Equal(expected, costumes);
    }

    // pogo_assets has both cMay_2023 and cMAY_2023 for the same costume -> uppercased, then one record
    [Fact]
    public void ParseSpriteCostumes_DifferentCase_GivesOneUppercaseRecord()
    {
        List<string> files = ["pm133.cMay_2023.icon.png", "pm133.cMAY_2023.icon.png"];

        var costumes = PokemonImporter.ParseSpriteCostumes(files);

        var costume = Assert.Single(costumes);
        Assert.Equal("MAY_2023", costume.CostumeCode);
    }

    // Plain form sprites (no "c" part) and files that aren't Pokemon (no "pm") aren't costumes
    [Fact]
    public void ParseSpriteCostumes_NoCostumePart_AreSkipped()
    {
        List<string> files = ["pm25.icon.png", "pm52.fALOLA.icon.png", "README.md"];

        var costumes = PokemonImporter.ParseSpriteCostumes(files);

        Assert.Empty(costumes);
    }
}
