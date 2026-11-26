using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Extraction;

/// <summary>
/// S3, the S1 prose/fact seam carried (SCENE-FRAMING DESIGN F.3): when the prose lands an ADMITTED ALTERNATIVE finish
/// location and the plan records the primary, the fact keeps the plan's choice (S1b-11) and the deviation is journaled
/// with both places and whether the prose's place was admitted. These tests pin the note, and that the note never turns
/// into a second fact.
/// </summary>
public sealed class FinishPlaceNoteTests
{
    private const string ThighsClause =
        "It ends across her thighs; it may instead end across her stomach, or across her pussy, or away from her body.";

    [Fact]
    public void PlaceNote_IsEmpty_WhenTheProseLandedWhereThePlanSaid()
        => Assert.Equal(string.Empty, FinishAliasFolder.PlaceNote("On Thighs", "On Thighs", ThighsClause));

    [Fact]
    public void PlaceNote_NamesBothPlaces_AndCallsAnAdmittedAlternativeAdmitted()
    {
        var note = FinishAliasFolder.PlaceNote("On Stomach", "On Thighs", ThighsClause);

        Assert.Contains("the prose landed 'On Stomach'", note, StringComparison.Ordinal);
        Assert.Contains("the plan's finish records 'On Thighs'", note, StringComparison.Ordinal);
        Assert.Contains("IS an admitted alternative", note, StringComparison.Ordinal);
    }

    [Fact]
    public void PlaceNote_SaysWhenTheProsePlaceIsNotInTheContract()
    {
        var note = FinishAliasFolder.PlaceNote("On Tits", "On Thighs", ThighsClause);

        Assert.Contains("the prose landed 'On Tits'", note, StringComparison.Ordinal);
        Assert.Contains("is not named by the beat's contract", note, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFactStillRecordsThePlansChoice_AndTheProsePlaceIsOnlyJournaled()
    {
        var facts = new List<ExtractedFact>
        {
            Fact("finish", ("a", "dean"), ("b", "becky"), ("place", "On Stomach"), ("act", "grinding")),
        };

        var fold = FinishAliasFolder.Fold(
            facts,
            stepPlansFinish: true,
            plannedFinishPlace: "On Thighs",
            contractLocationClause: ThighsClause);

        // One finish, one fact: the extracted finish is NOT committed, so the plan's On Thighs is the record.
        Assert.Empty(fold.Facts);
        var superseded = Assert.Single(fold.Superseded);
        Assert.Contains("the prose landed 'On Stomach'", superseded.Reason, StringComparison.Ordinal);
        Assert.Contains("IS an admitted alternative", superseded.Reason, StringComparison.Ordinal);
        Assert.Contains(FinishAliasFolder.SupersededByPlanCode, superseded.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRealFinishBeatCarriesThePlaceAndTheClauseTheNoteReads()
    {
        var storylet = Load("finish.grinding");

        Assert.Equal("On Thighs", PlannedPlace(storylet));
        var clause = FinishAliasFolder.ContractLocationClause(storylet.Payload.Contract);
        Assert.NotNull(clause);
        Assert.Contains("it may instead end", clause, StringComparison.Ordinal);

        // The pack's own alternatives are admitted; a place the clause never names is not.
        Assert.True(FinishAliasFolder.IsAdmittedAlternative("On Stomach", clause));
        Assert.True(FinishAliasFolder.IsAdmittedAlternative("On Pussy", clause));
        Assert.True(FinishAliasFolder.IsAdmittedAlternative("Pull-out", clause));
        Assert.False(FinishAliasFolder.IsAdmittedAlternative("On Tits", clause));
    }

    [Fact]
    public void EveryFinishStoryletThatAdmitsAlternatives_IsReadableByTheNote()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var withOptions = 0;
        foreach (var file in Directory.EnumerateFiles(directory, "finish.*.md").Order(StringComparer.Ordinal))
        {
            var storylet = Load(Path.GetFileNameWithoutExtension(file));
            var place = PlannedPlace(storylet);
            Assert.False(string.IsNullOrWhiteSpace(place), $"{storylet.Id} must plan a place");
            if (FinishAliasFolder.ContractLocationClause(storylet.Payload.Contract) is not null)
            {
                withOptions++;
            }
        }

        // The seam is real only where the contract admits alternatives; the render that proves it uses one of these.
        Assert.True(withOptions >= 6, $"only {withOptions} finish storylet(s) declare 'it may instead end' alternatives");
    }

    private static ExtractedFact Fact(string type, params (string Key, string Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            values[pair.Key] = pair.Value;
        }

        return new ExtractedFact(
            "becky",
            type,
            FactProvenance.Prose,
            FactChannels.Public,
            null,
            values,
            0.8m,
            "the prose span");
    }

    private static string? PlannedPlace(StoryletEntry storylet)
    {
        // FINISH-VARIATION (2026-11-21 night): the effect chooses the place from the scene's finish count, so the plan's
        // value is the expression evaluated against the pre-finish state. The first finish in a scene is the primary.
        return DreamGenClone.Domain.RolePlay.Drama.Director.FinishVariation.PlannedPlace(
            storylet,
            new DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState(),
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            });
    }

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
