using api.Data.Import;

namespace api.Tests.Import;

// Tests for SpriteCatalog - the lookup that turns (dex, species, form) into a sprite file stem.
// pogo_assets names are irregular, so every quirk we rely on gets a test here.
public class SpriteCatalogTests
{
    // --- FindForm ---

    // One catalog for every FindForm case, like the real file list: many files side by side.
    // That alone checks something the single-file catalogs couldn't - that a lookup doesn't
    // pick a neighbour's file. static readonly: built once, never changed by any test
    private static readonly SpriteCatalog FormCatalog = new([
        "pm25.icon.png",
        "pm25.fNORMAL.icon.png",
        "pm646.fNORMAL.icon.png",
        "pm52.fALOLA.icon.png",
        "pm201.fUNOWN_A.icon.png",
    ]);

    // Each [InlineData] row = one test in the results, its values go into the parameters in order.
    // The comment on each row says WHY that case exists - a row without a reason is a row too many
    [Theory]
    // NORMAL, plain file. pm25.fNORMAL exists too - the plain one must win
    [InlineData(25, "PIKACHU", "NORMAL", "pm25")]
    // NORMAL without a plain file (Kyurem) -> .fNORMAL
    [InlineData(646, "KYUREM", "NORMAL", "pm646.fNORMAL")]
    // Other form, the usual pm{dex}.f{FORM}
    [InlineData(52, "MEOWTH", "ALOLA", "pm52.fALOLA")]
    // Form prefixed with the species (Unown, Burmy, ...): pm201.fUNOWN_A, not pm201.fA
    [InlineData(201, "UNOWN", "A", "pm201.fUNOWN_A")]
    // No file at all -> null (the importer falls back, the client shows a placeholder)
    [InlineData(9999, "NOPE", "NORMAL", null)]
    public void FindForm_ResolvesStem(int dex, string speciesCode, string formCode, string? expected)
    {
        // Arrange is the shared FormCatalog above

        // Act
        var stem = FormCatalog.FindForm(dex, speciesCode, formCode);

        // Assert - Assert.Equal handles null too: Equal(null, stem) passes only when stem is null
        Assert.Equal(expected, stem);
    }

    // --- FindCostume ---

    // A costume of the NORMAL row (Bulbasaur in a party hat) and one that exists ONLY for
    // a non-NORMAL form (Galarian Ponyta)
    private static readonly SpriteCatalog CostumeCatalog = new([
        "pm1.cJAN_2020_NOEVOLVE.icon.png",
        "pm77.fGALARIAN.cGOFEST_2021_NOEVOLVE.icon.png",
    ]);

    [Theory]
    // NORMAL row -> no form part in the name: pm{dex}.c{CODE}
    [InlineData(1, "NORMAL", "JAN_2020_NOEVOLVE", "pm1.cJAN_2020_NOEVOLVE")]
    // Other form -> the form goes between: pm{dex}.f{FORM}.c{CODE}
    [InlineData(77, "GALARIAN", "GOFEST_2021_NOEVOLVE", "pm77.fGALARIAN.cGOFEST_2021_NOEVOLVE")]
    // Same costume asked for the NORMAL Ponyta -> null: it must not borrow the Galarian file
    [InlineData(77, "NORMAL", "GOFEST_2021_NOEVOLVE", null)]
    // A costume with no file at all -> null (the importer then uses the form's sprite)
    [InlineData(1, "NORMAL", "NOPE", null)]
    public void FindCostume_ResolvesStem(int dex, string rowFormCode, string costumeCode, string? expected)
    {
        var stem = CostumeCatalog.FindCostume(dex, rowFormCode, costumeCode);

        Assert.Equal(expected, stem);
    }

    // --- Find / FindShiny ---

    // The shiny sprite is the same stem + ".s"
    [Fact]
    public void FindShiny_ShinyFileExists_ReturnsShinyStem()
    {
        var catalog = new SpriteCatalog(["pm25.icon.png", "pm25.s.icon.png"]);

        var stem = catalog.FindShiny("pm25");

        Assert.Equal("pm25.s", stem);
    }

    // pogo_assets spells codes inconsistently (cMay_2023). Lookup ignores case, but returns the
    // file's real spelling - the URL on a case-sensitive server needs exactly that
    [Fact]
    public void Find_DifferentCase_ReturnsRealSpelling()
    {
        var catalog = new SpriteCatalog(["pm133.cMay_2023.icon.png"]);

        var stem = catalog.Find("pm133.cMAY_2023");

        Assert.Equal("pm133.cMay_2023", stem);
    }

    // pogo_assets also has portraits and other images - only *.icon.png counts
    [Fact]
    public void Constructor_NonIconFiles_AreSkipped()
    {
        var catalog = new SpriteCatalog(["pm25.icon.png", "pm25.portrait.png"]);

        Assert.Equal(1, catalog.Count);
        Assert.Null(catalog.Find("pm25.portrait"));
    }
}
