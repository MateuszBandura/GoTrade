using api.Data.Import.Parsed;
using api.Data.Import.Rules;

namespace api.Tests.Import.Rules;

// Tests for FormClassification - which game master forms become a Pokemon row (RealForm),
// a costume (Costume) or nothing (Skip). A wrong answer here doesn't crash anything,
// it silently adds or loses rows in the catalog - exactly what tests are for.
public class FormClassificationTests
{
    // Classify only reads SpeciesCode and FormCode. The helper fills the rest with
    // dummy values, so each [InlineData] row shows only what matters for that case.
    private static GameMasterForm Form(string speciesCode, string formCode) =>
        new(DexNumber: 0, speciesCode, formCode,
            IsTradable: true, DynamaxAvailable: false, GigantamaxAvailable: false);

    // An enum value is a compile-time constant, so it can go straight into [InlineData]
    [Theory]
    // Shadow-only variant -> Skip (shadows can't be traded)
    [InlineData("LUGIA", "S", FormBucket.Skip)]
    // Same "S" code, different species: Unown's letter S is a real form.
    // This pair is WHY the Skip list holds full names (LUGIA_S), not bare codes (S)
    [InlineData("UNOWN", "S", FormBucket.RealForm)]
    // A year in the code = event costume, for any species (the rule, not a list)
    [InlineData("BULBASAUR", "FALL_2019", FormBucket.Costume)]
    // Every non-NORMAL Pikachu form is a costume, even without a year
    [InlineData("PIKACHU", "FLYING", FormBucket.Costume)]
    // ...but NORMAL Pikachu is the base row. Without the NORMAL check first,
    // the Pikachu rule would turn the plain Pikachu into a costume and drop it from the catalog
    [InlineData("PIKACHU", "NORMAL", FormBucket.RealForm)]
    // A costume the year rule misses -> has to be on the CostumesWithoutYear list
    [InlineData("GIMMIGHOUL", "COIN_A1", FormBucket.Costume)]
    // Sizes aren't trade-relevant -> Skip...
    [InlineData("PUMPKABOO", "SMALL", FormBucket.Skip)]
    // ...except AVERAGE, the one row kept for the species (its costumes link to it, see CostumeRowForm)
    [InlineData("PUMPKABOO", "AVERAGE", FormBucket.RealForm)]
    // Default: anything not listed and not matching a rule is a real form
    [InlineData("MEOWTH", "ALOLA", FormBucket.RealForm)]
    public void Classify_ReturnsBucket(string speciesCode, string formCode, FormBucket expected)
    {
        var bucket = FormClassification.Classify(Form(speciesCode, formCode));

        Assert.Equal(expected, bucket);
    }
}
