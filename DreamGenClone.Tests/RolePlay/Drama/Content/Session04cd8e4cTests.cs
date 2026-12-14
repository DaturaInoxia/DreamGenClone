using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-263/D-264/D-265 (2026-12-08, session `04cd8e4c`): the three defects the operator's night exposed.
/// <list type="number">
/// <item><b>The situation themes could not ignite.</b> After D-260 emptied the allowlist, the fling (the dominant) refused
/// <c>brief-disappearance</c>/<c>public-facade</c> <c>slots-full</c> <b>with the secondary free</b> on every beat, so no
/// facade and no brief could label the scene and the displays had no situation to feed. D-263 restores the situation
/// pairs and makes the facilitator compatible with every dominant.</item>
/// <item><b>The display had no answer.</b> <c>om.touch</c> carried the <c>ladder</c> tag, so the manager's phase filter
/// read the ANSWER as an escalation act and blocked it <c>phase:not-the-encounter</c>. D-264 untags it; the
/// <c>intimacy-step</c> its outcome writes still marks it a sex act for the open-scene continuity pass.</item>
/// <item><b>An oblivious husband planted a camera.</b> <c>frame.camera.plant.watching</c> had no voyeurism gate, so a
/// husband at voyeurism 3.47 (the oblivious preset of the night) recorded the pair. D-265 adds the gate its sibling
/// <c>frame.camera.plant</c> already had.</item>
/// </list>
/// </summary>
public sealed class Session04cd8e4cTests
{
    [Fact]
    public void TheObliviousHusband_CannotPlantTheCamera_WhileTheWatchfulOneCan()
    {
        var camera = LoadStorylet("frame.camera.plant.watching");

        // Both camera variants require the husband's voyeurism; the "watching" one used to be the ungated hole.
        Assert.Contains("disposition.voyeurism", camera.Preconditions, StringComparison.Ordinal);
        Assert.Contains(">= 45", camera.Preconditions, StringComparison.Ordinal);

        // The gate is the husband's own disposition, not the wife's: the same camera reads > 45 on a watchful husband.
        Assert.True(
            camera.Preconditions.Contains("present(husband)", StringComparison.Ordinal),
            camera.Preconditions);
        Assert.DoesNotContain("attentiveness", camera.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDisplayAnswer_IsTheTouch_NotALadderRung()
    {
        // D-264: the answer is not an escalation act (the phase filter would block it in the pre-scene), but its outcome
        // still writes an intimacy-step, so an OPEN scene's continuity pass still treats it as a sex act.
        var touch = LoadStorylet("om.touch");
        Assert.DoesNotContain("ladder", touch.Tags);
        Assert.DoesNotContain("finish", touch.Tags);
        Assert.Contains(touch.Checks.Single().Outcomes, outcome =>
            outcome.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal)));
    }

    private static Storylet LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    private static SortedDictionary<string, decimal> W()
        => new(StringComparer.Ordinal) { ["public-facade"] = 1m, ["brief-disappearance"] = 1m, ["exhibitionism"] = 1m };

    private static StoryletEntry SparkEntry(string family)
        => new(
            "theme." + family + ".spark",
            1,
            new Storylet(
                new StoryletInitiator("wife", null),
                new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
                [new StoryletRole("wife", "true", true, 0), new StoryletRole("other", "true", false, 1), new StoryletRole("husband", "true", false, 2)],
                "present(wife) and present(other) and present(husband)",
                "",
                ["theme:" + family, "content:theme"],
                [],
                [],
                new StoryletContract([], [], "stop", []),
                "tempo.steady",
                new MinuteRange(10, 20),
                new MinuteRange(0, 0),
                new IntensityBand(1, 3),
                new StoryletCooldown(null, 3, new StoryletScope()),
                [],
                null,
                ThemeClass: "scene-transforming",
                ThemeStage: "spark",
                ThemeCondition: "Someone is watching."));

    private static FakeCelState View()
    {
        var view = new FakeCelState();
        view.SetPresence("becky", "living-room");
        view.SetPresence("dean", "living-room");
        view.SetPresence("ken", "living-room");
        view.SetAgentDimension("becky", "affect.arousal", 80m);
        view.SetAgentDimension("becky", "affect.thrill", 60m);
        view.SetAgentDimension("becky", "disposition.exhibitionism", 40m);
        view.SetAgentDimension("becky", "disposition.selfRegard", 50m);
        view.SetAgentDimension("becky", "disposition.boundaryFirmness", 60m);
        view.SetAgentDimension("becky", "disposition.riskTolerance", 70m);
        view.SetAgentDimension("becky", "disposition.manipulativeness", 50m);
        view.SetAgentDimension("ken", "disposition.attentiveness", 10m);
        view.SetDyadDimension("becky", "dean", "concealment", 40m);
        return view;
    }}
