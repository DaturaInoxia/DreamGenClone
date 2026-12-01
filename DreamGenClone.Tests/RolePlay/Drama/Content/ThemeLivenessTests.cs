using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THEME LIVENESS (2026-11-22): "an ignited theme must act, or give the slot back." Five level proofs, one per rule:
/// <list type="a">
/// <item><b>Capability gate.</b> A spark whose family has no eligible act is refused <c>no-act-available</c> and the slot
/// stays free — the same beat ignites the moment an act of that family is in the pool.</item>
/// <item><b>Armed window.</b> A live theme with no eligible act re-arms its window every beat; there is no expiry at +3,
/// and an act that becomes eligible on the last beat of the six-beat window still owns the beat.</item>
/// <item><b>Dud release.</b> After <see cref="ThemeArc.DudBeats"/> = 6 beats with no act the theme is released with the
/// named reason <c>dud</c> and another spark can ignite into the freed slot on that very beat.</item>
/// <item><b>Precedence.</b> A theme act wins a beat the escalation reservation would otherwise have claimed, and the
/// interaction is journaled as <see cref="ThemeIgnition.OverEscalation"/>; without an eligible act the ladder claims the
/// same beat.</item>
/// <item><b>Counters.</b> Ignitions, acts by family, duds and no-act refusals are counted on the beat's report, cumulative
/// across beats.</item>
/// </list>
/// The fixtures are the real pack's exhibitionism spark/act where the content matters, and synthetic beats where the
/// question is the reservation's own arithmetic.
/// </summary>
public sealed class ThemeLivenessTests
{
    private const string ExhibitionSpark = "theme.exhibitionism.spark";
    private const string DisplayKneel = "display.kneel";
    private const string Ordinary = "wife.socialize";
    private const string EscalationBeat = "ladder.9z";
    private const string InterruptionBeat = "frame.9z";

    // ── (a) the capability gate ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ASparkWhoseFamilyHasNoAct_IsRefusedNoActAvailable_AndTheSlotStaysFree()
    {
        // The pool has the spark and ordinary beats, but NO act of exhibitionism. The gate reads the beat's own evaluated
        // acts, so the family cannot act and the spark may not take the slot. The refusal is journaled on the spark line
        // and the roll is still rolled: the proof is a beat whose roll WOULD have caught.
        var refused = FindCatchingBeat([Storylet(ExhibitionSpark), Storylet(Ordinary)], ThemeState.None, sceneOpen: true);
        var report = refused.Result!.Ignition!;
        var spark = Assert.Single(report.Sparks);

        Assert.Equal(ThemeIgnition.NoActFailure, spark.Blocked);
        Assert.False(spark.Caught);
        Assert.True(spark.Roll < spark.Probability, "the beat must be one whose roll would have ignited");
        Assert.Null(report.IgnitedTheme);
        Assert.Null(report.Reservation);                       // no live theme, so there is nothing to reserve for
        Assert.Empty(refused.Result.IgnitionEffects!);          // no theme-ignited fact commits
        Assert.Equal(Ordinary, refused.Result.Storylet.Id);     // the ordinary beat is what plays

        // Control: the SAME beat with an act of the family in the pool ignites. The ignition stream is per spark id and
        // per beat, so adding a candidate cannot change the roll — only the capability answer.
        var capable = FindCatchingBeat(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(Ordinary)],
            ThemeState.None,
            sceneOpen: true,
            atStep: refused.Result.Ignition.StepIndex);
        Assert.Equal("exhibitionism", capable.Result!.Ignition!.IgnitedTheme);
        Assert.Contains(capable.Result.IgnitionEffects!, effect => effect.Contains("theme-ignited", StringComparison.Ordinal));

        // The refusal counter is one, and the slot was never spent.
        Assert.Equal(1, refused.Result.Ignition.Counters.NoActRefusals);
        Assert.Equal(0, refused.Result.Ignition.Counters.Ignitions);
    }

    // ── (b) the window stays armed ──────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ALiveThemesWindowReArmsEveryBeat_AndNeverExpiresAtPlusThree()
    {
        // Ignition at 1. The retired window opened at 4 and expired after 6, so steps 2 and 3 were `waiting` and step 7+
        // were `expired`. Liveness arms the window on the ignition beat and keeps it armed: every beat without an eligible
        // act is `open`, and the decision `expired` no longer exists.
        for (var step = 1; step <= 1 + ThemeArc.DudBeats - 1; step++)
        {
            var outcome = Select(
                [Storylet(ExhibitionSpark), Storylet(Ordinary)],
                LiveTheme("exhibitionism", ignitedStep: 1),
                sceneOpen: false,
                step: step);
            var reservation = outcome.Result!.Ignition!.Reservation!;
            Assert.Equal(ThemeReservationDecision.Open, reservation.Decision);
            Assert.Equal(1, reservation.WindowOpens);
            Assert.Equal(1 + ThemeArc.DudBeats - 1, reservation.WindowEnds);
        }

        // The window is still armed on its LAST beat: an act that is eligible there owns the beat. This is exactly the
        // opportunity the old expiry threw away.
        var last = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(Ordinary)],
            LiveTheme("exhibitionism", ignitedStep: 1),
            sceneOpen: false,
            step: 1 + ThemeArc.DudBeats - 1);
        Assert.Equal(DisplayKneel, last.Result!.Storylet.Id);
        Assert.Equal(ThemeReservationDecision.Honoured, last.Result.Ignition!.Reservation!.Decision);
    }

    // ── (c) the dud release ────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AfterSixBeatsWithNoAct_TheThemeIsReleasedDud_AndAnotherSparkCanIgnite()
    {
        // Ignited at 1, no honoured-window act ever: the theme has beats 1..6, and the read at 7 releases it by name.
        var facts = new List<Fact> { Ignited("exhibitionism", "dominant", 1) };

        Assert.Single(ThemeIgnition.Read(facts, ThemeArc.DudBeats).Live);
        Assert.Empty(ThemeIgnition.Read(facts, ThemeArc.DudBeats).DudReleases);

        var dud = ThemeIgnition.Read(facts, 1 + ThemeArc.DudBeats);
        Assert.Empty(dud.Live);
        Assert.Equal(new[] { "exhibitionism" }, dud.DudReleases);
        Assert.Equal(1 + ThemeArc.DudBeats + ThemeIgnition.CooldownBeats, dud.CooldownUntil["exhibitionism"]);
        // The event is the deadline beat: the next read releases it again (still not live) but does not re-list the dud, so
        // the selector's additive counter moves by exactly one.
        var afterDeadline = ThemeIgnition.Read(facts, 2 + ThemeArc.DudBeats);
        Assert.Empty(afterDeadline.Live);
        Assert.Empty(afterDeadline.DudReleases);

        // The freed slot is usable on that same beat: the dominant slot is free and the ignition cap (2) is not spent.
        // EMERGENT-SELECTION (2026-11-23, changed expectation): with the product probability the spark's roll may not
        // catch on the deadline beat itself, so the proof is "the spark was NOT blocked on that beat" plus "it ignites on
        // the first beat its roll catches" — the slot is free either way, which is what this test is about.
        var spark = Spark("theme.public-facade.spark", "public-facade", "scene-transforming", "Someone is watching.");
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["public-facade"] = 1m };
        var freed = ThemeIgnition.Plan([spark], dud, View(), sceneOpen: true, weights, 1 + ThemeArc.DudBeats, 7UL);
        Assert.Null(freed.Report.Sparks[0].Blocked);
        Assert.Equal(new[] { "exhibitionism" }, freed.Report.DudReleases);

        ThemeIgnitionReport? ignited = null;
        for (var beat = 1 + ThemeArc.DudBeats; beat <= ThemeArc.DudBeats + 20 && ignited is null; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], dud, View(), sceneOpen: true, weights, beat, 7UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                ignited = plan.Report;
                Assert.Contains(
                    plan.ExtraEffects,
                    effect => effect.Contains("theme-ignited", StringComparison.Ordinal)
                        && effect.Contains("public-facade", StringComparison.Ordinal));
            }
        }

        Assert.NotNull(ignited);
        Assert.Equal(ThemeSlot.Dominant, ignited!.IgnitedSlot);

        // An act that landed inside the window is not a dud: the theme is released normally later, never by the deadline.
        var acted = new List<Fact>
        {
            Ignited("exhibitionism", "dominant", 1),
            Honoured("exhibitionism", 4),
        };
        var held = ThemeIgnition.Read(acted, 1 + ThemeArc.DudBeats);
        Assert.Single(held.Live);
        Assert.Empty(held.DudReleases);
    }

    // ── (d) theme beats outrank the escalation reservation ────────────────────────────────────────────────────────

    [Fact]
    public void AThemeAct_WinsAnEscalationReservedBeat_AndTheLadderStandsDown()
    {
        // Scene beat 3 is the escalation cadence (3 % 3 == 0) and the ladder is below its band ceiling, so the escalation
        // reservation WOULD claim this beat. The interruption is authored at a much higher interest, so only the
        // reservation can explain why it does not win: on the control beat the ladder is forced and the interruption is
        // excluded; on the theme beat the act wins and the interruption carries the THEME's exclusion reason.
        var interruption = Interruption();
        var reserved = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Escalation(), interruption],
            LiveTheme("exhibitionism", ignitedStep: 1),
            sceneOpen: true,
            step: 4,
            scene: SceneBeats(beatsInScene: 3));

        Assert.Equal(DisplayKneel, reserved.Result!.Storylet.Id);
        var reservation = reserved.Result.Ignition!.Reservation!;
        Assert.Equal(ThemeReservationDecision.Honoured, reservation.Decision);
        Assert.Equal(ThemeIgnition.OverEscalation, reservation.Precedence);
        var excludedInterruption = reserved.Report.Candidates.Single(candidate => candidate.StoryletId == InterruptionBeat);
        Assert.False(excludedInterruption.Eligible);
        Assert.Contains(ThemeArc.ReservedFailure("exhibitionism"), excludedInterruption.Failed);
        Assert.DoesNotContain(StoryletSelector.EscalationReservedFailure, excludedInterruption.Failed);
        // 2026-11-29 (session 368f2886): INSIDE an open scene the theme reservation keeps the ladder out, as this test has
        // always asserted. The night's starvation was the BOOTSTRAP: with no scene open the same exclusion fired every beat
        // and the ladder could never play the act that opens one (40 beats, zero acts, so no finish). The exemption is
        // therefore scoped to "no scene open" (`EscalationIsNeverExcludedTests`), and this in-scene precedence is unchanged.
        Assert.False(reserved.Report.Candidates.Single(candidate => candidate.StoryletId == EscalationBeat).Eligible);

        // Control: the same live theme, same cadence — but with no act in the pool the theme reservation is `open`, so the
        // ladder claims the beat and the higher-interest interruption is excluded by the ESCALATION reservation. The
        // precedence is the theme's eligible act, not the mere existence of a live theme.
        var ladderWins = Select(
            [Storylet(ExhibitionSpark), Escalation(), interruption],
            LiveTheme("exhibitionism", ignitedStep: 1),
            sceneOpen: true,
            step: 4,
            scene: SceneBeats(beatsInScene: 3));

        Assert.Equal(EscalationBeat, ladderWins.Result!.Storylet.Id);
        Assert.Equal(ThemeReservationDecision.Open, ladderWins.Result.Ignition!.Reservation!.Decision);
        Assert.Null(ladderWins.Result.Ignition.Reservation.Precedence);
        var forcedOut = ladderWins.Report.Candidates.Single(candidate => candidate.StoryletId == InterruptionBeat);
        Assert.Contains(StoryletSelector.EscalationReservedFailure, forcedOut.Failed);
    }

    // ── (e) the counters ───────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheCounters_CountActsDudsRefusalsAndIgnitions_AndAddToThePreviousBeat()
    {
        var prior = new ThemeCounters(
            1,
            2,
            0,
            new SortedDictionary<string, int>(StringComparer.Ordinal) { ["public-facade"] = 3 });

        // An act lands while the family is live: one more act for that family, nothing else moves.
        var acted = Select(
            [Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(Ordinary)],
            LiveTheme("exhibitionism", ignitedStep: 1) with { Counters = prior },
            sceneOpen: false,
            step: 2);
        var actCounters = acted.Result!.Ignition!.Counters;
        Assert.Equal(DisplayKneel, acted.Result.Storylet.Id);
        Assert.Equal(4, actCounters.Acts);
        Assert.Equal(3, actCounters.ActsByFamily["public-facade"]);
        Assert.Equal(1, actCounters.ActsByFamily["exhibitionism"]);
        Assert.Equal(1, actCounters.Ignitions);
        Assert.Equal(2, actCounters.NoActRefusals);
        Assert.Equal(0, actCounters.Duds);

        // A refusal: the same pool without the act, so the spark is refused no-act-available and the counter moves by one.
        var refused = Select(
            [Storylet(ExhibitionSpark), Storylet(Ordinary)],
            ThemeState.None with { Counters = prior },
            sceneOpen: false,
            step: 2);
        Assert.Equal(3, refused.Result!.Ignition!.Counters.NoActRefusals);
        Assert.Equal(ThemeIgnition.NoActFailure, refused.Result.Ignition.Sparks.Single().Blocked);

        // A dud release plus the ignition that takes the freed slot: both counters move on the same beat.
        var afterDud = ThemeState.None with
        {
            Counters = prior,
            DudReleases = ["public-facade"],
        };
        var spark = Spark("theme.exhibitionism.spark", "exhibitionism", "scene-transforming", "Someone is watching.");
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["exhibitionism"] = 1m };
        ThemeIgnitionReport? booming = null;
        for (var beat = 1; beat < 60 && booming is null; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], afterDud, View(), sceneOpen: true, weights, beat, 11UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                booming = plan.Report;
            }
        }

        // ThemeIgnition.Plan alone cannot add the counters (the selector owns the beat's deltas); the dud list it carries
        // is what the selector adds. This asserts the report carries the named release and the slot it frees.
        Assert.NotNull(booming);
        Assert.Equal(new[] { "public-facade" }, booming!.DudReleases);
        Assert.Equal("exhibitionism", booming.IgnitedTheme);

        // The selector's arithmetic, straight: prior + one ignition + one dud + one act + no refusals.
        var added = prior.Add(1, 0, 1, ["exhibitionism"]);
        Assert.Equal(2, added.Ignitions);
        Assert.Equal(2, added.NoActRefusals);
        Assert.Equal(1, added.Duds);
        Assert.Equal(4, added.Acts);
        Assert.Equal(1, added.ActsByFamily["exhibitionism"]);
        // SECONDARY-THEMES (2026-11-23, changed expectation): the summary now carries the secondary-act arm the operator
        // asked for, so "6 acts" can no longer hide that all six were the dominant's.
        Assert.Equal(0, added.SecondaryActs);
        Assert.Equal(
            "ignitions=2 acts=4 (exhibitionism=1,public-facade=3) duds=1 no-act=2 secondary=0",
            added.Summary());

        // One secondary act lands: the family arm moves by one AND the secondary arm moves by one.
        var withSecondary = added.Add(0, 0, 0, ["wife-reawakening"], secondaryActs: 1);
        Assert.Equal(5, withSecondary.Acts);
        Assert.Equal(1, withSecondary.SecondaryActs);
        Assert.Equal(1, withSecondary.ActsByFamily["wife-reawakening"]);
        Assert.EndsWith(" secondary=1", withSecondary.Summary(), StringComparison.Ordinal);
    }

    // ── fixtures ───────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The first beat in [1, 60) whose exhibitionism spark roll catches, evaluated exactly as the selector would. It is
    /// how the tests keep the proof deterministic without hard-coding a seed's lucky beat.
    /// </summary>
    private static SelectionOutcome FindCatchingBeat(
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        bool sceneOpen,
        int? atStep = null)
    {
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["exhibitionism"] = 1m };
        var spark = new SparkCandidate(
            storylets.First(entry => entry.Id == ExhibitionSpark),
            "exhibitionism",
            "scene-transforming",
            "Someone is watching.",
            true,
            null,
            "becky",
            "dean",
            "ken",
            ActCapability: ActCapability.Now);

        if (atStep is { } only)
        {
            return Select(storylets, themes, sceneOpen, only);
        }

        for (var beat = 1; beat < 60; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], themes, View(), sceneOpen, weights, beat, 42UL);
            if (plan.Report.Sparks[0].Roll < plan.Report.Sparks[0].Probability)
            {
                return Select(storylets, themes, sceneOpen, beat);
            }
        }

        throw new InvalidOperationException("no exhibitionism ignition roll caught in the searched beats");
    }

    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        bool sceneOpen,
        int step,
        SceneSelectionContext? scene = null,
        IReadOnlyList<ArcInstance>? arcs = null)
    {
        var agents = new List<AgentRuntime>
        {
            With(
                DramaFixtures.Agent("becky", "wife", arousal: 20m),
                ("affect.thrill", 30m),
                ("disposition.exhibitionism", 60m),
                ("need.attention", 50m)),
            With(DramaFixtures.Agent("dean", "other"), ("affect.thrill", 20m), ("drive.pursuit", 60m)),
            DramaFixtures.Agent("ken", "husband"),
        };
        var dyad = new DyadRuntime(
            "becky",
            "dean",
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m,
                ["attraction"] = 30m,
                ["concealment"] = 10m,
                ["opportunity"] = 50m,
            });
        // D-115 (2026-11-28): the display acts are legal only where the husband cannot see them, so these fixtures - which keep the
        // cast in one room - hide the wife. Without it the display is correctly ineligible and the ordinary beat wins.
        var state = DramaFixtures.State(
            agents: agents,
            dyads: [dyad],
            facts: [DramaFixtures.MakeFact("hidden-wife", "concealed", 100, ("agent", "becky"), ("cover", "curtain"))]);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            [new TendencyBundleEntry("tendency.exhibitionism", new TendencyBundle([new TagWeight("theme:exhibitionism", 0.5m)], [], null))],
            DramaFixtures.Settings(
                tendencies: [new TendencySetting("tendency.exhibitionism", 1m)],
                tendencyInfluence: 0.5m),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            step,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            scene ?? new SceneSelectionContext(sceneOpen, PairTogether: !sceneOpen, GapActive: false),
            Affair: null,
            Themes: themes,
            Arcs: arcs));
    }

    private static SceneSelectionContext SceneBeats(int beatsInScene)
        => new(IsOpen: true, PairTogether: true, GapActive: false) { BeatsInScene = beatsInScene };

    private static ThemeState LiveTheme(string family, int ignitedStep)
        => ThemeState.None with
        {
            Live = [new LiveTheme(family, ThemeSlot.Dominant, "scene-transforming", ignitedStep, "ignited", ignitedStep)],
        };

    private static StoryletEntry Escalation()
        => DramaFixtures.MakeStorylet(
            EscalationBeat,
            intentionPredicate: "1 > 0",
            intentionStrength: "1",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
            preconditions: "present(wife) and present(other)",
            interest: "10",
            tags: ["ladder", "agenda:intimacy"]);

    /// <summary>
    /// A scene interruption at a much higher authored interest than the ladder. It is exempt from the scene-continuity
    /// pass (it is the kind of beat that interrupts a scene), so on a reserved beat the only reason it can lose is the
    /// reservation itself — which is exactly the precedence the test measures.
    /// </summary>
    private static StoryletEntry Interruption()
        => DramaFixtures.MakeStorylet(
            InterruptionBeat,
            intentionPredicate: "1 > 0",
            intentionStrength: "1",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
            preconditions: "present(wife) and present(other)",
            interest: "100",
            tags: ["content:frame", "agenda:watchful"]);

    private static DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState View()
    {
        var view = new DreamGenClone.Tests.RolePlay.Drama.Cel.FakeCelState();
        // EMERGENT-SELECTION (2026-11-23): every spark formula reads the husband's presence and a set of dispositions, so
        // the fixture is total (a FakeCelState throws on a missing key) and the inattention half is 0.8.
        view.SetPresence("becky", "living-room");
        view.SetPresence("dean", "living-room");
        view.SetPresence("ken", "living-room");
        view.SetAgentDimension("becky", "affect.arousal", 80m);
        view.SetAgentDimension("becky", "affect.thrill", 60m);
        view.SetAgentDimension("becky", "need.attention", 70m);
        view.SetAgentDimension("becky", "disposition.exhibitionism", 40m);
        view.SetAgentDimension("becky", "disposition.selfRegard", 50m);
        view.SetAgentDimension("becky", "disposition.receptivity", 40m);
        view.SetAgentDimension("becky", "disposition.boundaryFirmness", 40m);
        view.SetAgentDimension("becky", "disposition.riskTolerance", 50m);
        view.SetAgentDimension("becky", "disposition.manipulativeness", 50m);
        view.SetAgentDimension("becky", "disposition.assertiveness", 50m);
        view.SetAgentDimension("becky", "disposition.warmth", 50m);
        view.SetAgentDimension("dean", "drive.pursuit", 70m);
        view.SetAgentDimension("ken", "disposition.compersion", 50m);
        view.SetAgentDimension("ken", "disposition.humiliation", 30m);
        view.SetAgentDimension("ken", "disposition.attentiveness", 20m);
        view.SetAgentDimension("ken", "disposition.encouragement", 0m);
        view.SetAgentDimension("ken", "disposition.voyeurism", 0m);
        view.SetAgentDimension("ken", "disposition.jealousy", 0m);
        view.SetAgentDimension("ken", "disposition.perceptiveness", 50m);
        view.SetAgentDimension("ken", "affect.jealousy", 10m);
        return view;
    }

    private static AgentRuntime With(AgentRuntime agent, params (string Path, decimal Value)[] dimensions)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dimensions)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static SparkCandidate Spark(string id, string theme, string themeClass, string? condition)
    {
        var storylet = new StoryletEntry(
            id,
            1,
            new Storylet(
                new StoryletInitiator("wife", null),
                new StoryletIntention("agent(wife).need.attention >= 0", "agent(wife).need.attention"),
                [new StoryletRole("wife", "true", true, 0), new StoryletRole("other", "true", true, 1)],
                "true",
                "7",
                ["theme:" + theme, "content:theme", "agenda:attention-seeking"],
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
                ThemeClass: themeClass,
                ThemeStage: "spark",
                ThemeCondition: condition));
        return new SparkCandidate(storylet, theme, themeClass, condition, true, null, "becky", "dean", "ken");
    }

    private static Fact Ignited(string theme, string slot, int step, string themeClass = "scene-transforming")
        => new(
            "fact:" + theme + ":" + step,
            ThemeIgnition.IgnitedFactType,
            Args(("theme", theme), ("slot", slot), ("class", themeClass), ("step", (decimal)step)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static Fact Honoured(string theme, int step)
        => new(
            "fact:" + theme + ":window:" + step,
            ThemeIgnition.WindowFactType,
            Args(
                ("theme", theme),
                ("window", ThemeIgnition.WindowActive),
                ("reservation", ThemeIgnition.ReservationHonoured),
                ("step", (decimal)step)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            args[pair.Key] = pair.Value;
        }

        return args;
    }
}
