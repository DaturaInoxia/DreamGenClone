using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The willing gate, evaluated for real (FINISH-SYSTEM-DESIGN A.7 / A.8.2, decisions 24). The committed
/// <c>finish.manual.him</c> precondition is run against a state that satisfies every term, then against the same state
/// plus one refusal fact — the render of 2026-11-19 showed the family starving for a whole night after exactly one
/// <c>boundary-asserted</c>, and this test is the proof that the starvation is the GATE and not a broken storylet.
/// </summary>
public sealed class FinishWillingGateTests
{
    private const string PackRoot = "content/drama";

    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void TheManualHimPrecondition_IsEligible_UntilARefusalIsCommittedInThisScene()
    {
        var preconditions = ReadPrecondition("finish.manual.him");
        var expression = CelParser.Parse(preconditions);

        Assert.Equal(true, CelEvaluator.Evaluate(expression, State(), Bindings()));

        // S1b (decision 24): the refusal read is SCENE-scoped. A refusal committed in an EARLIER scene (stamped 0 here)
        // does not poison the current one — the rendered S1 failure was a refusal in an earlier scene making every finish
        // storylet ineligible for the rest of the night.
        var sceneOne = State();
        sceneOne.AddFact(
            "boundary-asserted",
            ArgsWithScene(("a", Wife), ("b", Other), ("scene", 0m)),
            clockMinute: 120);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, sceneOne, Bindings()));

        // A refusal IN this scene does close the gate.
        sceneOne.AddFact(
            "boundary-asserted",
            ArgsWithScene(("a", Wife), ("b", Other), ("scene", 1m)),
            clockMinute: 130);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, sceneOne, Bindings()));
    }

    [Fact]
    public void TheManualHimPrecondition_NeedsTheActInTheCurrentScene()
    {
        var expression = CelParser.Parse(ReadPrecondition("finish.manual.him"));

        // State() carries a manual-on-him act stamped scene 1: the family is offered.
        Assert.Equal(true, CelEvaluator.Evaluate(expression, State(), Bindings()));

        // Scene 2 opens (the pair reunited after a separation): the scene-1 act is no longer "this scene", so the family
        // is NOT offered. This is the S1b follow-up's measured gap as a unit test: the session-scoped read admitted the
        // finish here, the boundary then stamped it 0, and the analyser reported finish-outside-scene.
        var sceneTwo = State();
        sceneTwo.AddFact("scene-open", ArgsWithScene(("a", Wife), ("b", Other), ("scene", 2m)), clockMinute: 310);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, sceneTwo, Bindings()));

        // An act of the family IN scene 2 re-opens the gate.
        sceneTwo.AddFact(
            "intimacy-step",
            ArgsWithScene(("a", Wife), ("b", Other), ("code", "3a"), ("scene", 2m)),
            clockMinute: 320);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, sceneTwo, Bindings()));
    }

    [Fact]
    public void TheFinishGate_RequiresTheActToBeUnobservable()
    {
        var expression = CelParser.Parse(ReadPrecondition("finish.manual.him"));

        // A third party in the room, with no cover: the pair can be seen, so the act is not offered.
        var watched = State();
        watched.AddAgent("ken");
        watched.SetPresence("ken", "guest-room");
        Assert.Equal(false, CelEvaluator.Evaluate(expression, watched, Bindings()));

        // Under one cover, the same crowded room is unobservable - the "under the table" path the gate exists for.
        watched.AddFact("cover", ArgsWithScene(("a", Wife), ("b", Other), ("kind", "table")), clockMinute: 280);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, watched, Bindings()));

        // The release puts them back in the room's view.
        watched.AddFact("cover", ArgsWithScene(("a", Wife), ("b", Other), ("kind", "none")), clockMinute: 290);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, watched, Bindings()));
    }

    [Fact]
    public void TheManualHimPrecondition_NeedsTheActsOwnEvidence()
    {
        var expression = CelParser.Parse(ReadPrecondition("finish.manual.him"));

        // No intimacy-step of the manual-on-him family: the family is not an option however willing she is.
        var noAct = State(withAct: false);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, noAct, Bindings()));

        // And the evidence is the FAMILY's codes, not any act: an oral code does not open a manual finish (both stamped
        // with the current scene, so only the code can be why it fails).
        var oralOnly = State(withAct: false);
        oralOnly.AddFact(
            "intimacy-step",
            ArgsWithScene(("a", Wife), ("b", Other), ("code", "5b"), ("scene", 1m)),
            clockMinute: 60);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, oralOnly, Bindings()));
    }

    [Fact]
    public void TheComplyTwin_RequiresTheAssertivenessMarginAndIntactSelfRegard()
    {
        var expression = CelParser.Parse(ReadPrecondition("finish.manual.him.comply"));

        // His assertiveness 65 vs hers 63.34: a 1.7 margin, nowhere near the stated 15.
        Assert.Equal(false, CelEvaluator.Evaluate(expression, State(), Bindings()));

        var leading = State();
        leading.SetAgentDimension(Wife, "disposition.assertiveness", 40m);
        leading.SetAgentDimension(Wife, "affect.thrill", 40m);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, leading, Bindings()));

        // Decision 24: destroyed self-regard refuses, whatever the margin says.
        var destroyed = State();
        destroyed.SetAgentDimension(Wife, "disposition.assertiveness", 40m);
        destroyed.SetAgentDimension(Wife, "affect.thrill", 40m);
        destroyed.SetAgentDimension(Wife, "disposition.selfRegard", 20m);
        Assert.Equal(false, CelEvaluator.Evaluate(expression, destroyed, Bindings()));
    }

    /// <summary>
    /// A state that satisfies every non-gate term: the pair present and in one place, her arousal above both floors, her
    /// thrill above the will floor, resistance below the 0.40 line, and one manual-on-him act landed.
    /// </summary>
    private static FakeCelState State(bool withAct = true)
    {
        var state = new FakeCelState { ClockMinute = 300 };
        state.AddAgent(Wife);
        state.AddAgent(Other);
        state.SetPresence(Wife, "guest-room");
        state.SetPresence(Other, "guest-room");
        state.SetLocationPrivacy(Wife, 90m);
        state.SetLocationPrivacy(Other, 90m);

        state.SetAgentDimension(Wife, "disposition.boundaryFirmness", 10m);
        state.SetAgentDimension(Wife, "disposition.conscience", 30m);
        state.SetAgentDimension(Wife, "disposition.selfRegard", 47m);
        state.SetAgentDimension(Wife, "disposition.assertiveness", 63.34m);
        state.SetAgentDimension(Wife, "affect.arousal", 70m);
        state.SetAgentDimension(Wife, "affect.thrill", 30m);
        state.SetAgentDimension(Wife, "affect.oversensitivity", 0m);
        state.SetAgentDimension(Wife, "sex.orgasmicCapacity", 100m);
        state.SetAgentDimension(Wife, "sex.libido", 84.72m);
        state.SetAgentDimension(Wife, "sex.sexualConfidence", 38m);

        state.SetAgentDimension(Other, "disposition.assertiveness", 64.94m);
        state.SetAgentDimension(Other, "disposition.receptivity", 64.62m);
        state.SetAgentDimension(Other, "sex.stamina", 100m);
        state.SetAgentDimension(Other, "sex.ejaculationIntensity", 100m);
        // D-136a (2026-11-29): a finish of HIS now reads HIS readiness (45 + 0.35 * stamina); the fixture's states are
        // about her willingness, so his own state is pinned at the edge rather than left at the default.
        state.SetAgentDimension(Other, "affect.arousal", 90m);

        if (withAct)
        {
            // S1b follow-up: the act evidence is scene-scoped, so the state carries the scene the act belongs to. The
            // scene-open fact is what `world.scene.number` derives from (count(fact('scene-open'))).
            state.AddFact(
                "scene-open",
                ArgsWithScene(("a", Wife), ("b", Other), ("scene", 1m)),
                clockMinute: 100);
            state.AddFact(
                "intimacy-step",
                ArgsWithScene(("a", Wife), ("b", Other), ("code", "3a"), ("scene", 1m)),
                clockMinute: 240);
        }

        return state;
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other };

    /// <summary>Arguments that include a Number (the scene stamp) or a text value, so a fact can be built as committed.</summary>
    private static SortedDictionary<string, object> ArgsWithScene(params (string Key, object Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            args[pair.Key] = pair.Value;
        }

        return args;
    }

    private static string ReadPrecondition(string entryId)
    {
        var file = Path.Combine(TestRepositoryRoot.Find(), PackRoot, "Storylet", entryId + ".md");
        Assert.True(File.Exists(file), $"missing storylet '{entryId}'.");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        var payload = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        return payload.Preconditions;
    }
}
