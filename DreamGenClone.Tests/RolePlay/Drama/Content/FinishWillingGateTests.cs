using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The finish renderers' gates, evaluated for real (FINISH-SYSTEM-DESIGN A.7/A.8.2; D-146, 2026-11-30). The pack no
/// longer has a finish storylet per act: the two ending renderers (<c>finish.him</c>, <c>finish.her</c>) are the finish,
/// and each carries the gates the per-act family used to carry — the pair present and TOGETHER, the act UNOBSERVABLE,
/// and the failure facts of the CURRENT scene only (a boundary or a refusal in an earlier scene must not close the gate
/// for the rest of the night, the measured starvation of 2026-11-19). The recovery window (his own last finish) is the
/// engine's own gate and is covered by the finish/move tests, not by this content fixture. This file is that gate's proof against the real
/// committed preconditions; it is the D-146 migration of the old <c>finish.manual.him</c> tests.
/// </summary>
public sealed class FinishWillingGateTests
{
    private const string PackRoot = "content/drama";

    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void TheHimRenderer_IsEligible_UntilARefusalIsCommittedInThisScene()
    {
        var expression = CelParser.Parse(ReadPrecondition("finish.him"));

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

    /// <summary>
    /// D-146 replaced "the finish belongs to this act" with "the finish belongs to this ROOM AND PAIR": the renderers
    /// require <c>together(wife, other)</c>, so a separation closes the gate no matter how willing she is, and the pair
    /// being reunited (in the current scene) re-opens it.
    /// </summary>
    [Fact]
    public void TheHimRenderer_NeedsThePairInOneRoom()
    {
        var expression = CelParser.Parse(ReadPrecondition("finish.him"));

        var separated = State();
        separated.SetPresence(Other, "living-room");
        Assert.Equal(false, CelEvaluator.Evaluate(expression, separated, Bindings()));

        var reunited = State();
        reunited.AddFact("scene-open", ArgsWithScene(("a", Wife), ("b", Other), ("scene", 2m)), clockMinute: 310);
        Assert.Equal(true, CelEvaluator.Evaluate(expression, reunited, Bindings()));
    }

    [Fact]
    public void TheFinishRenderer_RequiresTheActToBeUnobservable()
    {
        var expression = CelParser.Parse(ReadPrecondition("finish.him"));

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

        // THE WATCHER PATH (operator 2026-12-14, session 4f7e9d76): a concealed husband may be on the other side of
        // the wall watching; he is the auditor, not an interruption. The finish stays eligible, while the ordinary
        // unobservable predicate still says the watching pair is observable.
        var watcher = State();
        watcher.AddAgent("ken");
        watcher.SetPresence("ken", "guest-room");
        watcher.AddFact(
            "concealed",
            ArgsWithScene(("agent", (object)"ken"), ("cover", (object)"dark")),
            clockMinute: 295);
        Assert.False(CelFunctions.Unobservable(watcher, Wife, Other));
        Assert.True(CelFunctions.FinishUnobservable(watcher, Wife, Other));
        Assert.Equal(true, CelEvaluator.Evaluate(expression, watcher, Bindings()));
    }

    /// <summary>
    /// A state that satisfies every non-gate term: the pair present and in one room, her arousal above both floors, her
    /// resistance below the 0.40 line, and one act of the ladder in this scene.
    /// </summary>
    private static FakeCelState State()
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
