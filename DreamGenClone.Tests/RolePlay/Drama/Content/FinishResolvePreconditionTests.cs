using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// FINISH-RESOLVE MATCHING (2026-12-03, session 320112be step 9): the engine writes HIS finish as
/// <c>{a: other, b: wife}</c> and HER finish as <c>{a: wife, b: other}</c>. The resolve beats used to match
/// <c>{a: wife}</c>, so a his finish had no follow-up and the theme aftermath stepped into the hole. These tests
/// evaluate the real preconditions against the real finish fact shape, so the class cannot come back silently.
/// </summary>
public sealed class FinishResolvePreconditionTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void HisFinish_OnAss_MakesTheBodyResolveEligible_AndNotTheOthers()
    {
        var state = StateWithHisFinish("On Ass");

        Assert.True(Holds("finishresolve.body.leave", state));
        Assert.True(Holds("finishresolve.body.clean", state));
        Assert.False(Holds("finishresolve.facial.eat", state));
        Assert.False(Holds("finishresolve.pussy.hold", state));
        Assert.False(Holds("finishresolve.mouth.swallow", state));
    }

    [Fact]
    public void HisFinish_OnFace_MakesTheFacialResolveEligible()
    {
        var state = StateWithHisFinish("On Face");

        Assert.True(Holds("finishresolve.facial.eat", state));
        Assert.True(Holds("finishresolve.facial.feed", state));
        Assert.True(Holds("finishresolve.facial.wipe", state));
        Assert.False(Holds("finishresolve.body.leave", state));
    }

    [Fact]
    public void HisFinish_Creampie_MakesThePussyResolveEligible()
    {
        var state = StateWithHisFinish("Creampie");

        Assert.True(Holds("finishresolve.pussy.hold", state));
        Assert.True(Holds("finishresolve.pussy.leak", state));
        Assert.True(Holds("finishresolve.pussy.clean", state));
        Assert.False(Holds("finishresolve.facial.eat", state));
    }

    [Fact]
    public void NoFinish_NoResolveIsEligible()
    {
        var state = new FakeCelState();
        Assert.False(Holds("finishresolve.body.leave", state));
    }

    [Fact]
    public void ASecondFinish_UsesOnlyItsOwnLanding_NotAnEarlierFinishsResolve()
    {
        // D-484 (run 7 b92f75da): the resolve preconditions used exists(fact('finish', {place: X})) over the whole
        // session, so the second finish (On Tits) resolved with the first finish's mouth.swallow. The place must be
        // the LATEST finish's place, not any finish in history.
        var state = new FakeCelState { StepIndex = 4 };
        state.AddFactAtStep("finish", Args(("a", Other), ("b", Wife), ("place", "In Mouth Swallow"), ("scene", 1m)), 120, 1);
        state.AddFactAtStep("scene-close", Args(("a", Wife), ("b", Other), ("scene", 1m)), 120, 1);
        state.AddFactAtStep("finish", Args(("a", Other), ("b", Wife), ("place", "On Tits"), ("scene", 3m)), 300, 3);
        state.AddFactAtStep("scene-close", Args(("a", Wife), ("b", Other), ("scene", 3m)), 300, 3);

        Assert.False(Holds("finishresolve.mouth.swallow", state));
        Assert.True(Holds("finishresolve.body.leave", state));
        Assert.True(Holds("finishresolve.body.clean", state));
        Assert.False(Holds("finishresolve.mouth.show", state));
        Assert.False(Holds("finishresolve.pussy.clean", state));
        Assert.False(Holds("finishresolve.facial.wipe", state));
    }

    /// <summary>
    /// D-219 (2026-12-07, review item 3): the mouth landings are their own family. The swallow and the held finish are
    /// different places, so they must not resolve into each other and neither may fall back to the body/facial resolves.
    /// </summary>
    [Fact]
    public void HisFinish_InMouthSwallow_MakesOnlyTheSwallowResolveEligible()
    {
        var state = StateWithHisFinish("In Mouth Swallow");

        Assert.True(Holds("finishresolve.mouth.swallow", state));
        Assert.False(Holds("finishresolve.mouth.show", state));
        Assert.False(Holds("finishresolve.body.clean", state));
        Assert.False(Holds("finishresolve.facial.eat", state));
        Assert.False(Holds("finishresolve.pussy.hold", state));
    }

    [Fact]
    public void HisFinish_InMouthNoSwallow_MakesOnlyTheHeldResolveEligible()
    {
        var state = StateWithHisFinish("In Mouth No Swallow");

        Assert.True(Holds("finishresolve.mouth.show", state));
        Assert.False(Holds("finishresolve.mouth.swallow", state));
        Assert.False(Holds("finishresolve.body.clean", state));
        Assert.False(Holds("finishresolve.facial.wipe", state));
        Assert.False(Holds("finishresolve.pussy.leak", state));
    }

    /// <summary>
    /// EVERY LANDING REACHES A RESOLVE (D-219): the outcome space is only closed if each of the sixteen catalog places lands
    /// on at least one of the eleven resolves — a landing with no resolve would leave the encounter unresolved and the
    /// theme aftermath free to take the slot (the 2026-12-03 defect). This walks the real catalog against the real
    /// preconditions, so a new landing or a renamed place cannot silently orphan itself.
    /// </summary>
    [Theory]
    [InlineData("Creampie")]
    [InlineData("In Ass")]
    [InlineData("In Mouth Swallow")]
    [InlineData("On Tits")]
    [InlineData("On Stomach")]
    [InlineData("On Back")]
    [InlineData("On Ass")]
    [InlineData("On Pussy")]
    [InlineData("Pearl Necklace")]
    [InlineData("Facial Open Mouth")]
    [InlineData("Facial Eyes Closed")]
    [InlineData("On Face")]
    [InlineData("In Mouth No Swallow")]
    [InlineData("On Thighs")]
    [InlineData("On Feet")]
    [InlineData("Pull-out")]
    // D-465: the manual hand/ground landings.
    [InlineData("On Hand")]
    [InlineData("On Ground")]
    public void EveryCatalogLanding_HasAResolve(string place)
    {
        var state = StateWithHisFinish(place);

        Assert.Contains(ResolveIds, resolveId => Holds(resolveId, state));
    }

    /// <summary>
    /// The twelve residue resolves the pack ships (the pussy, mouth, facial, body, and D-465 hand/ground families). The
    /// return is deliberately not here: it carries the husband and the pair's co-location, so it is the beat after the
    /// residue, not a residue landing.
    /// </summary>
    private static readonly string[] ResolveIds =
    [
        "finishresolve.pussy.clean",
        "finishresolve.pussy.hold",
        "finishresolve.pussy.leak",
        "finishresolve.mouth.swallow",
        "finishresolve.mouth.show",
        "finishresolve.facial.eat",
        "finishresolve.facial.feed",
        "finishresolve.facial.wipe",
        "finishresolve.body.clean",
        "finishresolve.body.leave",
        "finishresolve.hand.wipe",
        "finishresolve.ground.leave",
    ];

    [Fact]
    public void HisFinish_OnHand_MakesOnlyTheHandResolveEligible()
    {
        var state = StateWithHisFinish("On Hand");

        Assert.True(Holds("finishresolve.hand.wipe", state));
        Assert.False(Holds("finishresolve.ground.leave", state));
        Assert.False(Holds("finishresolve.body.clean", state));
        Assert.False(Holds("finishresolve.facial.wipe", state));
    }

    [Fact]
    public void HisFinish_OnGround_MakesOnlyTheGroundResolveEligible()
    {
        var state = StateWithHisFinish("On Ground");

        Assert.True(Holds("finishresolve.ground.leave", state));
        Assert.False(Holds("finishresolve.hand.wipe", state));
        Assert.False(Holds("finishresolve.body.leave", state));
        Assert.False(Holds("finishresolve.pussy.clean", state));
    }

    private static FakeCelState StateWithHisFinish(string place)
    {
        var state = new FakeCelState
        {
            // The finish was the previous beat (beats_since = 1) and the scene is scene 1.
            StepIndex = 2,
        };
        // world.scene.number is the count of scene-open facts, and the finish recorded that same count.
        state.AddFact("scene-open", Args(("a", Wife), ("b", Other)), clockMinute: 100);
        state.AddFactAtStep(
            "finish",
            Args(("a", Other), ("b", Wife), ("place", place), ("scene", 1m)),
            clockMinute: 120,
            stepIndex: 1);
        return state;
    }

    private static bool Holds(string storyletId, FakeCelState state)
    {
        var storylet = LoadStorylet(storyletId);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };
        return (bool)CelEvaluator.Evaluate(CelParser.Parse(storylet.Preconditions), state, bindings);
    }

    private static Storylet LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return values;
    }
}
