using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// SHE REFUSED, THE ENCOUNTER ENDS (2026-11-29, operator session <c>25b8846b</c>). Two halves, and both are needed:
/// <list type="number">
/// <item>the boundary assertion CLOSES the encounter (<c>SceneBoundary</c>, tested there);</item>
/// <item>the acts' guard is spent once that encounter is closed — otherwise the guard reads
/// <c>scene: world.scene.number</c> (the count of scene OPENS), which still names the closed scene, every act stays
/// ineligible, and no act can open the next encounter. That was the lock: 18 beats, one refusal at step 11, and no act
/// possible again until a non-ladder fling beat happened to write a rung.</item>
/// </list>
/// This pins the second half on the real pack's own act preconditions.
/// </summary>
public sealed class RefusalEndsTheEncounterTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    /// <summary>While the encounter is OPEN the refusal blocks the act; once it is CLOSED the same act is legal again.</summary>
    [Fact]
    public void AnAssertedBoundary_BlocksTheActOnlyWhileThatEncounterIsOpen()
    {
        var act = LoadAct("act.touch.clothed");

        var open = State(sceneClosed: false);
        Assert.False(Evaluate(act.Preconditions, open), "she refused inside the encounter: no act may play in it.");

        var closed = State(sceneClosed: true);
        Assert.True(
            Evaluate(act.Preconditions, closed),
            "the encounter she ended is over; a new act must be able to open the next one.");
    }

    /// <summary>The same for a refused advance, which the finish family reads.</summary>
    [Fact]
    public void ARefusedAdvance_BlocksOnlyWhileThatEncounterIsOpen()
    {
        // The refusal guard lives on the ending renderer now (2026-11-30, D-146): her finish is ``finish.her``.
        var finish = LoadFinish("finish.her");

        Assert.False(Evaluate(finish.Preconditions, State(sceneClosed: false, refusedAdvance: true)));
        var closedState = State(sceneClosed: true, refusedAdvance: true);
        var closed = Evaluate(finish.Preconditions, closedState);
        var failing = SceneTableau.FailingClauses(CelParser.Parse(finish.Preconditions), closedState, new SortedDictionary<string, object>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other });
        Assert.True(closed, "the closed encounter still refuses: " + string.Join(" | ", failing));
    }

    private static FakeCelState State(bool sceneClosed, bool refusedAdvance = false)
    {
        var state = new FakeCelState { ClockMinute = 300 };
        state.SetPresence(Wife, "den");
        state.SetPresence(Other, "den");
        // D-554: the pre-first-encounter pacing precondition on the ladder acts is satisfied here; this fixture is about
        // the boundary refusal guard, not the pacing.
        state.AddFact("courted", new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Other, ["b"] = Wife }, 200);
        state.AddFact("desire-spoken", new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Wife, ["b"] = Other }, 200);
        state.SetLocationPrivacy(Wife, 90m);
        state.SetLocationPrivacy(Other, 90m);
        // world.scene.number is the count of scene OPENS: the closed encounter still carries number 1.
        state.SetSession("scene.number", 1m);
        state.SetAgentDimension(Wife, "affect.arousal", 100m);
        state.SetAgentDimension(Wife, "affect.thrill", 60m);
        state.SetAgentDimension(Wife, "disposition.boundaryFirmness", 5m);
        state.SetAgentDimension(Wife, "disposition.conscience", 50m);
        state.SetAgentDimension(Wife, "affect.oversensitivity", 0m);
        state.SetAgentDimension(Other, "affect.arousal", 100m);

        // The finishes read a wide set of sex dimensions; set them all so the test is about the refusal guard, not about
        // which dimension the fixture forgot.
        foreach (var agent in new[] { Wife, Other })
        {
            foreach (var (dimension, value) in new (string, decimal)[]
                     {
                         ("sex.stamina", 50m), ("sex.recovery", 50m), ("sex.libido", 50m),
                         ("sex.orgasmicCapacity", 60m), ("sex.lubrication", 60m), ("sex.sensitivity", 50m),
                         ("sex.ejaculationIntensity", 50m), ("sex.oralSkill", 50m), ("sex.sexualConfidence", 50m),
                         ("sex.endowmentLength", 50m), ("sex.endowmentGirth", 50m),
                         ("sex.vaginocervicalResponsiveness", 50m),
                     })
            {
                state.SetAgentDimension(agent, dimension, value);
            }
        }

        state.AddFactAtStep("scene-open", Args(("a", Wife), ("b", Other), ("scene", 1m)), clockMinute: 100, stepIndex: 2);
        if (sceneClosed)
        {
            state.AddFactAtStep("scene-close", Args(("a", Wife), ("b", Other), ("scene", 1m), ("reason", "declared")), clockMinute: 200, stepIndex: 11);
        }

        var type = refusedAdvance ? "advance-refused" : "boundary-asserted";
        state.AddFactAtStep(type, Args(("a", Wife), ("b", Other), ("scene", 1m)), clockMinute: 200, stepIndex: 11);
        // A rung in the scene, so a finish's code list is satisfied in the open case too.
        state.AddFactAtStep("intimacy-step", Args(("a", Wife), ("b", Other), ("code", "3b"), ("scene", 1m)), clockMinute: 150, stepIndex: 5);
        return state;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };

        return (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] values)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in values)
        {
            result[key] = value;
        }

        return result;
    }

    private static Storylet LoadAct(string id) => Load(id);

    private static Storylet LoadFinish(string id) => Load(id);

    private static Storylet Load(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
