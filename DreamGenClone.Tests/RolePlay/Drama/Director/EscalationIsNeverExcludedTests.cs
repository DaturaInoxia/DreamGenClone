using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// THE LADDER IS THE SPINE (2026-11-29): two selector passes could each exclude an ELIGIBLE act, and between them they
/// starved the act chain for a whole night.
/// <para>
/// Measured in session <c>368f2886-64bc-4c7d-9952-2dfbc1d0131b</c> (40 beats, The Party, seed 51): all 29 act candidates
/// were evaluated on every beat, were eligible on one beat, and were **drawable on none**. The journal's own failure
/// strings name the two passes below:
/// </para>
/// <list type="bullet">
/// <item><c>thread:exposure</c> on <c>act.kiss</c>/<c>act.gaze</c>/<c>act.hand-brush</c> — the thread pass excluded the
/// escalation family, although its own class comment said escalation is exempt.</item>
/// <item><c>theme:reserved:public-facade</c> on all eleven entry acts — the live theme's act reservation excluded every
/// candidate that was not its own act, and it re-arms every beat, so it is "no act while the theme is live", not "one beat
/// for the theme".</item>
/// </list>
/// <para>
/// The rules pinned here are the minimum that keeps both mechanisms intact: a thread still damps and excludes the ordinary
/// pool, and a live theme's act still competes at full interest with every other candidate excluded — but neither may
/// remove an eligible <c>ladder</c>/<c>finish</c> beat from the draw.
/// </para>
/// </summary>
public sealed class EscalationIsNeverExcludedTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    /// <summary>With no scene open, a live thread of another kind must not exclude an eligible act (it may still exclude the ordinary pool).</summary>
    [Fact]
    public void ALiveSceneThread_NeverExcludesAnEligibleAct()
    {
        var outcome = Select(
            threads: new SceneThreadState(
                new LiveSceneThread("exposure", 1, Wife, Other, null, StartedAtStep: 2, BeatsInThread: 2),
                EndReason: null));

        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss");
        Assert.True(act.Eligible, $"the act must survive the thread: [{string.Join(", ", act.Failed)}]");
        Assert.DoesNotContain(SceneThread.MismatchFailurePrefix + "exposure", act.Failed);
        Assert.True(act.Salience > 0m, "an eligible act must be drawable, not merely admitted");

        // The ordinary pool is still the thread's to exclude: that is what the pass is for.
        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.False(ordinary.Eligible);
        Assert.Contains(SceneThread.MismatchFailurePrefix + "exposure", ordinary.Failed);
    }

    /// <summary>
    /// With no scene open, a live theme's reservation must not exclude an eligible act. The theme's own act still keeps
    /// the beat's other candidates out, and it is still the reason the reservation is recorded.
    /// </summary>
    [Fact]
    public void ALiveThemeReservation_NeverExcludesAnEligibleAct()
    {
        var themes = new ThemeState(
            [
                new LiveTheme("public-facade", ThemeSlot.Dominant, "scene-transforming", IgnitedStep: 2, Stage: "spark", LastStageStep: 2),
            ],
            new SortedDictionary<string, int>(StringComparer.Ordinal),
            [],
            StepIndex: 8);

        var outcome = Select(themes: themes, themeAct: true);

        var act = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "act.kiss");
        Assert.True(act.Eligible, $"the act must survive the theme reservation: [{string.Join(", ", act.Failed)}]");
        Assert.DoesNotContain(ThemeArc.ReservedFailure("public-facade"), act.Failed);
        Assert.True(act.Salience > 0m, "an eligible act must be drawable, not merely admitted");

        // The reservation still owns the beat: a candidate that is neither the theme's act nor escalation is excluded by it.
        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "wife.socialize");
        Assert.False(ordinary.Eligible);
        Assert.Contains(ThemeArc.ReservedFailure("public-facade"), ordinary.Failed);

        // And the theme's act is still reserved and still drawable.
        var themeAct = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "display.kneel");
        Assert.True(themeAct.Eligible);
    }

    // ── fixture ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static SelectionOutcome Select(
        SceneThreadState? threads = null,
        ThemeState? themes = null,
        bool themeAct = false)
    {
        var act = DramaFixtures.MakeStorylet(
            "act.kiss",
            tags: ["ladder", "agenda:pursue"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10",
            effects: [$"fact('intimacy-step', {{a: wife, b: other, code: '1c', scene: world.scene.number}})"],
            contract: new StoryletContract([], [], "stop at the act", []));

        var ordinary = DramaFixtures.MakeStorylet(
            "wife.socialize",
            tags: ["agenda:attention-seeking"],
            roles: [DramaFixtures.Role("wife")],
            preconditions: "true",
            interest: "10");

        var display = DramaFixtures.MakeStorylet(
            "display.kneel",
            tags: ["theme:public-facade", "agenda:display"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "10");

        var storylets = new List<StoryletEntry> { act, ordinary };
        if (themeAct)
        {
            storylets.Add(display);
        }

        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 70m),
            DramaFixtures.Agent(Other, "other"),
            DramaFixtures.Agent(Husband, "husband"),
        };
        var state = DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            8,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            // NO SCENE OPEN: this is the bootstrap case the night measured. The in-scene behaviour (the ladder excluded by
            // the theme, the thread holding its kind) is unchanged and covered by ThemeLivenessTests / SceneThreadTests.
            Scene: null,
            Themes: themes,
            Threads: threads));
    }
}
