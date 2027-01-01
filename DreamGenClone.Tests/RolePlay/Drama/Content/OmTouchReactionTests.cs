using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-242 (2026-12-08, operator's facade brainstorm): the other man's covered touch is the facade's ENTRY act and its
/// reaction is the beat. The check is the wife's: `lands` opens the encounter (the clothed touch, the intimacy-step 1f),
/// `falls-flat` is a real refusal (the advance-refused fact plus the encounter ending), and the tags put it in the
/// public-facade theme and the ladder so the cover and the scene kind apply to it.
/// </summary>
public sealed class OmTouchReactionTests
{

    [Fact]
    public void TheLandsOutcome_OpensTheEncounterAtTheClothedTouch()
    {
        var lands = Assert.Single(Load().Checks.Single().Outcomes, outcome => outcome.Id == "lands");

        Assert.False(lands.EndsEncounter);
        Assert.Contains(lands.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal) && effect.Contains("'1f'", StringComparison.Ordinal));
        Assert.Contains(lands.Effects, effect => effect.Contains("facade-cover-touch", StringComparison.Ordinal));
    }

    [Fact]
    public void NoOutcome_DuplicatesTheDisplayResponse()
    {
        // D-508: the display-response resolver writes display-answered. A later contact beat must not mint a second
        // display answer; its own reaction outcome still records whether the touch lands or is refused.
        var outcomes = Load().Checks.Single().Outcomes;

        Assert.All(
            outcomes,
            outcome => Assert.DoesNotContain(
                outcome.Effects,
                effect => effect.Contains("display-answered", StringComparison.Ordinal)));
    }

    [Fact]
    public void NoOutcome_KeepsTheOldDisplayAnswer()=>
        Assert.DoesNotContain(
            Load().Checks.Single().Outcomes.SelectMany(outcome => outcome.Effects),
            effect => effect.Contains("how: 'taken'", StringComparison.Ordinal)
                || effect.Contains("how: 'refused'", StringComparison.Ordinal));

    [Fact]
    public void TheGate_IsTheOtherMansOwnOverture()
    {
        // D-508: the display exchange is answered before this contact beat is even considered. His own advance-started
        // is the precondition that makes this touch a response to his overture; it must not read the retired
        // unanswered-display count, which is now always zero once the display response lands.
        var preconditions = Load().Preconditions;

        Assert.Contains("fact('advance-started', {a: other, b: wife})", preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("count(fact('display-answered'", preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFallsFlatOutcome_IsARealRefusal_AndEndsTheEncounter()
    {
        var refusal = Assert.Single(Load().Checks.Single().Outcomes, outcome => outcome.Id == "falls-flat");

        Assert.True(refusal.EndsEncounter);
        Assert.Contains(refusal.Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal));
    }

    [Fact]
    public void TheGate_IsTheCoverAndTheResolvedWitnessState_NotStaticAttentiveness()
    {
        var storylet = Load();

        Assert.Contains("cover", storylet.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("attentiveness", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('noticed'", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('discovered'", storylet.Preconditions, StringComparison.Ordinal);
    }

    private static Storylet Load()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", "om.touch.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
