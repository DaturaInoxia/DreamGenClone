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
    public void TheEntryAct_CarriesTheWifesReactionCheck()
    {
        var storylet = Load();

        Assert.Contains("ladder", storylet.Tags);
        Assert.Contains("theme:public-facade", storylet.Tags);
        var check = Assert.Single(storylet.Checks);
        Assert.Equal(OutcomeClass.Crossing, check.Class);
        Assert.Equal("wife", check.SubjectRole);
        Assert.Equal(2, check.Outcomes.Count);
    }

    [Fact]
    public void TheLandsOutcome_OpensTheEncounterAtTheClothedTouch()
    {
        var lands = Assert.Single(Load().Checks.Single().Outcomes, outcome => outcome.Id == "lands");

        Assert.False(lands.EndsEncounter);
        Assert.Contains(lands.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal) && effect.Contains("'1f'", StringComparison.Ordinal));
        Assert.Contains(lands.Effects, effect => effect.Contains("facade-cover-touch", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryOutcome_RecordsHisAnswer_ToTheDisplay()
    {
        // D-262 (2026-12-08): the display is the invitation and this act is his answer. Both outcomes write the
        // `display-answered` fact so the display family is answered exactly once, and the answer names whether he took it.
        var outcomes = Load().Checks.Single().Outcomes;

        var taken = Assert.Single(outcomes, outcome => outcome.Id == "lands");
        Assert.Contains(
            taken.Effects,
            effect => effect.Contains("display-answered", StringComparison.Ordinal) && effect.Contains("how: 'taken'", StringComparison.Ordinal));

        var refused = Assert.Single(outcomes, outcome => outcome.Id == "falls-flat");
        Assert.Contains(
            refused.Effects,
            effect => effect.Contains("display-answered", StringComparison.Ordinal) && effect.Contains("how: 'refused'", StringComparison.Ordinal));
    }

    [Fact]
    public void TheGate_IsADisplayHeHasNotAnsweredYet()
    {
        // D-262: the invitation is the per-`what` `displayed` fact; the answer is this beat. The gate only opens while
        // there is a display he has not answered, and it closes once his answer is recorded - the display is answered
        // once, not repeated by a beat loop.
        var preconditions = Load().Preconditions;

        Assert.Contains("count(fact('displayed', {a: wife, b: other}))", preconditions, StringComparison.Ordinal);
        Assert.Contains("count(fact('display-answered', {a: wife, b: other}))", preconditions, StringComparison.Ordinal);
        Assert.Contains(">", preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFallsFlatOutcome_IsARealRefusal_AndEndsTheEncounter()
    {
        var refusal = Assert.Single(Load().Checks.Single().Outcomes, outcome => outcome.Id == "falls-flat");

        Assert.True(refusal.EndsEncounter);
        Assert.Contains(refusal.Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal));
    }

    [Fact]
    public void TheGate_IsTheCoverAndTheHusbandsInattention()
    {
        var storylet = Load();

        Assert.Contains("cover", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("attentiveness", storylet.Preconditions, StringComparison.Ordinal);
        Assert.Contains("not exists(fact('noticed'", storylet.Preconditions, StringComparison.Ordinal);
    }

    private static Storylet Load()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", "om.touch.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
