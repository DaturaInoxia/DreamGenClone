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
/// invitation; <c>om.touch</c> is the other man's answer to it, and its outcomes record the answer
/// (<c>display-answered {how: taken|refused}</c>). This class evaluates the SHIPPED <c>om.touch</c> preconditions against
/// committed facts, so the chain is pinned at the gate the selector actually reads:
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
    public void HisAnswer_IsGatedByADisplaySheHasShown_AndClosesWhenHeAnswersIt()
    {
        var touch = LoadTouch();
        var expr = CelParser.Parse(touch.Preconditions);
        var bindings = Bindings();

        // (1) The facade is arranged (husband present and inattentive, the pair under a cover, the room shared) but she has
        // shown him nothing yet: his answer is not offered.
        Assert.False(Eligible(expr, View(), bindings), "no display: nothing to answer");

        // (2) She shows him something - the per-`what` display fact - and his answer opens.
        Assert.True(Eligible(expr, View(Display("kneel")), bindings), "a display he has not answered: the answer opens");

        // (3) He answers it: the answer is recorded and that display is closed.
        Assert.False(
            Eligible(expr, View(Display("kneel"), Answered("kneel", "taken")), bindings),
            "an answered display: the answer is closed");

        // (4) A NEW display (another family) opens his answer again: the display repeats per family, and each display
        // gets its answer.
        Assert.True(
            Eligible(expr, View(Display("kneel"), Answered("kneel", "taken"), Display("upskirt")), bindings),
            "a new display: the answer opens again");
    }

    [Fact]
    public void TheAnswer_RecordsWhichDisplayHeAnswered_AndWhetherHeTookIt()
    {
        var touch = LoadTouch();

        var lands = Assert.Single(touch.Checks.Single().Outcomes, outcome => outcome.Id == "lands");
        Assert.Contains(lands.Effects, effect => effect.Contains("display-answered", StringComparison.Ordinal));
        Assert.Contains(lands.Effects, effect => effect.Contains("how: 'taken'", StringComparison.Ordinal));

        var refused = Assert.Single(touch.Checks.Single().Outcomes, outcome => outcome.Id == "falls-flat");
        Assert.Contains(refused.Effects, effect => effect.Contains("display-answered", StringComparison.Ordinal));
        Assert.Contains(refused.Effects, effect => effect.Contains("how: 'refused'", StringComparison.Ordinal));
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
