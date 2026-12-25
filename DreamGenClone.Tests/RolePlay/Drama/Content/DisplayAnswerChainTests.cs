using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-262 (2026-12-08): THE DISPLAY IS AN EXCHANGE. The display's per-<c>what</c> <c>displayed</c> fact is the
/// invitation; <c>om.touch</c> is one of the other man's later moves. D-508: <c>om.touch</c> no longer writes
/// <c>display-answered</c> (the display-response resolver owns that exchange) and is physical contact: while the
/// answer leaves his overture owed, the opening gate refuses it. This class still evaluates the SHIPPED preconditions:
/// <list type="number">
/// <item>no display yet - there is nothing for him to answer, so the answer is not available;</item>
/// <item>a display he has not answered - the answer is available (the invitation is live);</item>
/// <item>the display answered - that display is closed, and the answer only reopens for a NEW display (the per-family
/// repeat).</item>
/// </list>
/// </summary>
public sealed class DisplayAnswerChainTests
{
    [Fact]
    public void HisTouch_IsGatedByHisOwnOverture()
    {
        var touch = LoadTouch();
        var expr = CelParser.Parse(touch.Preconditions);
        var bindings = Bindings();
        var display = Display("kneel");
        var answered = Answered("kneel", "taken");

        // D-508: the display exchange is an earlier step. The touch is gated on his own advance-started, not on an
        // unanswered-display count (which the answer now closes immediately).
        Assert.False(Eligible(expr, View(), bindings), "no display exchange");
        Assert.False(
            Eligible(expr, View(display, answered), bindings),
            "display answered but no overture yet");
        Assert.True(
            Eligible(expr, View(display, answered, Started()), bindings),
            "his own overture makes the contact legal");
    }

    [Fact]
    public void TheAnswer_DoesNotMintASecondDisplayResponse()
    {
        var touch = LoadTouch();

        // D-508: display-answered belongs to the display-response exchange, not to a later contact beat. The touch
        // still records its own reaction and whether it landed.
        Assert.DoesNotContain(touch.Effects, effect => effect.Contains("display-answered", StringComparison.Ordinal));
        Assert.All(
            touch.Checks.SelectMany(check => check.Outcomes),
            outcome => Assert.DoesNotContain(
                outcome.Effects,
                effect => effect.Contains("display-answered", StringComparison.Ordinal)));

        var refused = Assert.Single(touch.Checks.Single().Outcomes, outcome => outcome.Id == "falls-flat");
        Assert.True(refused.EndsEncounter, "a refused advance ends the encounter");
    }

    [Fact]
    public void HisAnswer_IsNotAnEscalationAct_SoThePreScenePhaseDoesNotFilterIt()
    {
        // D-264 (2026-12-08, session 04cd8e4c): `om.touch` carried the `ladder` tag, so the manager's phase filter treated
        // the ANSWER as an escalation act and blocked it `phase:not-the-encounter` in the pre-scene - the display then had
        // no answer. The display is the invitation and the touch is the answer, not a ladder rung; the intimacy-step it
        // writes still marks it a sex act for the open-scene continuity pass.
        var touch = LoadTouch();
        Assert.DoesNotContain("ladder", touch.Tags);
        Assert.DoesNotContain("finish", touch.Tags);
        Assert.Contains(touch.Checks.Single().Outcomes, outcome =>
            outcome.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal)));
    }

    private static bool Eligible(CelExpression expression, FakeCelState view, IReadOnlyDictionary<string, object> bindings)
        => CelEvaluator.Evaluate(expression, view, bindings) is bool value ? value : throw new InvalidOperationException("not a bool");

    private static FakeCelState View(params (string Type, SortedDictionary<string, object> Args)[] facts)
    {
        var view = new FakeCelState();
        view.SetPresence("becky", "living-room");
        view.SetPresence("dean", "living-room");
        view.SetPresence("ken", "living-room");
        view.SetLocationPrivacy("becky", 40m);
        view.SetAgentDimension("ken", "disposition.attentiveness", 20m);
        view.SetDyadDimension("becky", "dean", "concealment", 40m);
        view.SetDyadDimension("becky", "dean", "attraction", 60m);
        // D-554: the touch's pre-first-encounter pacing precondition is satisfied here (a landed flirt and a landed
        // desire-spoken beat); this fixture exercises D-508's display-answer gate, not the pacing.
        view.AddFact("courted", Args(("a", "dean"), ("b", "becky")), 290);
        view.AddFact("desire-spoken", Args(("a", "becky"), ("b", "dean")), 290);
        foreach (var (type, args) in facts)
        {
            view.AddFact(type, args, 300);
        }

        return view;
    }

    private static (string Type, SortedDictionary<string, object> Args) Display(string what)
        => ("displayed", Args(("a", "becky"), ("b", "dean"), ("what", what)));

    private static (string Type, SortedDictionary<string, object> Args) Answered(string what, string how)
        => ("display-answered", Args(("a", "becky"), ("b", "dean"), ("what", what), ("how", how)));

    private static (string Type, SortedDictionary<string, object> Args) Started()
        => ("advance-started", Args(
            ("a", "dean"), ("b", "becky"),
            ("kind", "overture"), ("beat", "om.flirt")));

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            args[key] = value;
        }

        return args;
    }

    private static SortedDictionary<string, object> Bindings()
        => new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    private static Storylet LoadTouch()
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", "om.touch.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
