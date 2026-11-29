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
/// SECONDARY-THEMES (2026-11-23, operator decision: "both themes' acts can happen"). Five level proofs plus the night that
/// changes character:
/// <list type="a">
/// <item><b>A live secondary may act.</b> With a live dominant whose act is ineligible and a live secondary whose act is
/// eligible, the secondary's act owns the beat and the reservation journals <c>slot=secondary
/// reason=no-dominant-act-eligible</c>.</item>
/// <item><b>The dominant wins when it can.</b> When the dominant has an eligible act, it keeps the beat and the secondary's
/// eligible act is excluded by name.</item>
/// <item><b>The gate no longer starves a tableau.</b> A family whose only unmet condition is the scene/place/tableau state
/// ignites the beat its roll catches (<c>act=expected</c> on the spark line), and acts once the tableau exists; the same
/// family with a CAST-state precondition stays <c>no-act-available</c>.</item>
/// <item><b>The counters.</b> Dominant and secondary acts are reported separately (<c>secondary=N</c>), cumulative across
/// beats.</item>
/// <item><b>No third theme.</b> A third family's eligible act is never reserved and a third spark is refused
/// <c>slots-full</c> while both slots are live.</item>
/// <item><b>The night can change character.</b> A first theme ignites, acts, is released by its arc moving past it, and a
/// different theme ignites into the freed slot later and acts.</item>
/// </list>
/// The fixtures are the real pack's sparks and acts, driven through the real selector; only the cast numbers are set.
/// </summary>
public sealed class ThemeSecondaryActsTests
{
    private const string ExhibitionSpark = "theme.exhibitionism.spark";
    private const string ReawakeningSpark = "theme.wife-reawakening.spark";
    private const string FacadeSpark = "theme.public-facade.spark";
    private const string DisplayKneel = "display.kneel";
    private const string ReawakenAct = "reawaken.attention-lands";
    private const string FacadeAct = "publicfacade.under-cover";
    private const string Ordinary = "wife.socialize";
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    // ── (a) a live secondary theme may act when the dominant cannot ────────────────────────────────────────────────

    [Fact]
    public void ALiveSecondaryActs_WhenTheDominantHasNoEligibleAct_AndTheJournalSaysSo()
    {
        // The dominant (exhibitionism) is live, but NO act of its family is in the pool: on this beat it cannot play. The
        // secondary (wife-reawakening) is live and its act is eligible. Before SECONDARY-THEMES the reservation only ever
        // served the dominant, so this beat was ordinary and the secondary could not act at all.
        var themes = Live(
            ("exhibitionism", ThemeSlot.Dominant),
            ("wife-reawakening", ThemeSlot.Secondary));
        var outcome = Select(
            [Storylet(ExhibitionSpark), Storylet(ReawakeningSpark), Storylet(ReawakenAct), Storylet(Ordinary)],
            themes,
            step: 2);

        Assert.Equal(ReawakenAct, outcome.Result!.Storylet.Id);
        var report = outcome.Result.Ignition!;
        var reservation = report.Reservation!;
        Assert.Equal(ThemeReservationDecision.Honoured, reservation.Decision);
        Assert.Equal("wife-reawakening", reservation.Theme);
        Assert.Equal("secondary", reservation.ActSlot);
        Assert.Equal(ThemeActReason.NoDominantActEligible, reservation.ActReason);
        Assert.Contains("slot=secondary", reservation.Summary(), StringComparison.Ordinal);
        Assert.Contains("reason=no-dominant-act-eligible", reservation.Summary(), StringComparison.Ordinal);

        // The act is journaled with the slot and the reason, and counted as a secondary act.
        var record = Assert.Single(report.ActRecords);
        Assert.Equal("wife-reawakening", record.Family);
        Assert.Equal(ThemeSlot.Secondary, record.Slot);
        Assert.Equal(ThemeActReason.NoDominantActEligible, record.Reason);
        Assert.Equal("theme-act:no-dominant-act-eligible:wife-reawakening", record.Label);
        Assert.Contains("theme-act:no-dominant-act-eligible:wife-reawakening", report.Summary(), StringComparison.Ordinal);
        Assert.Equal(1, report.Counters.SecondaryActs);
        Assert.Equal(1, report.Counters.ActsByFamily["wife-reawakening"]);

        // The ordinary beat was excluded by the secondary's own reservation name, so nothing else could take the beat.
        var ordinary = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Ordinary);
        Assert.False(ordinary.Eligible);
        Assert.Contains(ThemeArc.ReservedFailure("wife-reawakening"), ordinary.Failed);
    }

    // ── (b) the dominant keeps first refusal ───────────────────────────────────────────────────────────────────────

    [Fact]
    public void AnEligibleDominantAct_KeepsTheBeat_EvenWhenTheSecondarysActIsAlsoEligible()
    {
        var themes = Live(
            ("exhibitionism", ThemeSlot.Dominant),
            ("wife-reawakening", ThemeSlot.Secondary));
        var outcome = Select(
            [
                Storylet(ExhibitionSpark),
                Storylet(ReawakeningSpark),
                Storylet(DisplayKneel),
                Storylet(ReawakenAct),
                Storylet(Ordinary),
            ],
            themes,
            step: 2);

        // The dominant's act wins, and it is journaled as the dominant's.
        Assert.Equal(DisplayKneel, outcome.Result!.Storylet.Id);
        var report = outcome.Result.Ignition!;
        Assert.Equal("dominant", report.Reservation!.ActSlot);
        Assert.Equal(ThemeActReason.Dominant, report.Reservation.ActReason);
        var record = Assert.Single(report.ActRecords);
        Assert.Equal("exhibitionism", record.Family);
        Assert.Equal(ThemeSlot.Dominant, record.Slot);
        Assert.Equal("theme-act:dominant:exhibitionism", record.Label);
        Assert.Equal(0, report.Counters.SecondaryActs);
        Assert.Equal(1, report.Counters.ActsByFamily["exhibitionism"]);

        // The secondary's eligible act was excluded by the dominant's reservation: a secondary never overrides.
        var secondaryAct = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == ReawakenAct);
        Assert.False(secondaryAct.Eligible);
        Assert.Contains(ThemeArc.ReservedFailure("exhibitionism"), secondaryAct.Failed);
    }

    // ── (c) the capability gate no longer starves a tableau ───────────────────────────────────────────────────────

    [Fact]
    public void AThemeWhoseOnlyUnmetConditionIsTheTableau_IgnitesAndActs_AndTheJournalSaysWhy()
    {
        // The facade cast: her nerve/thrill/risk (public-facade's wife half) and a present, inattentive husband. The party
        // has NOT reached the table yet: no at-table fact, concealment 10, so `publicfacade.under-cover`'s cover clause is
        // false. Its only unmet condition is that tableau — the gate must let the spark take the slot.
        var beat = FirstCatchingBeat(FacadeSpark, "public-facade", "scene-transforming", "Someone is watching.", from: 1);
        var pendingPool = new List<StoryletEntry>
        {
            Storylet(FacadeSpark),
            Storylet(FacadeAct),
            Storylet(Ordinary),
        };
        var ignited = Select(pendingPool, ThemeState.None, beat);
        Assert.NotNull(ignited.Result);
        var spark = Assert.Single(ignited.Result!.Ignition!.Sparks);
        Assert.Null(spark.Blocked);
        Assert.True(spark.ActExpected, "the spark must be journaled as taking the slot on an EXPECTED act");
        Assert.Contains("act=expected", ignited.Result.Ignition.Summary(), StringComparison.Ordinal);
        Assert.Equal("public-facade", ignited.Result.Ignition.IgnitedTheme);
        Assert.Equal(ThemeSlot.Dominant, ignited.Result.Ignition.IgnitedSlot);

        // Control: the SAME family, same beat, same roll — but the husband is attentive, so the act's unmet condition is a
        // CAST reading (`agent(husband).disposition.attentiveness <= 45`), not the tableau. The gate still refuses it by
        // name: "expected to become eligible" does not mean "wait for the cast to change".
        var attentive = Select(pendingPool, ThemeState.None, beat, husbandAttentiveness: 90m);
        Assert.Null(attentive.Result!.Ignition!.IgnitedTheme);
        Assert.Equal(ThemeIgnition.NoActFailure, Assert.Single(attentive.Result.Ignition.Sparks).Blocked);

        // The tableau arrives. Now the live facade theme's reservation hands the beat to its entry act, journaled as the
        // dominant's own act.
        var live = ThemeState.None with
        {
            Live = [new LiveTheme("public-facade", ThemeSlot.Dominant, "scene-transforming", beat, "ignited", beat)],
        };
        var acted = Select(
            [Storylet(FacadeSpark), Storylet(FacadeAct), Storylet(Ordinary)],
            live,
            beat + 1,
            tableau: true);
        Assert.Equal(FacadeAct, acted.Result!.Storylet.Id);
        var report = acted.Result.Ignition!;
        Assert.Equal(ThemeReservationDecision.Honoured, report.Reservation!.Decision);
        Assert.Equal(ThemeActReason.Dominant, report.Reservation.ActReason);
        Assert.Equal("theme-act:dominant:public-facade", Assert.Single(report.ActRecords).Label);
    }

    // ── (d) the counters, dominant vs secondary ───────────────────────────────────────────────────────────────────

    [Fact]
    public void TheCounters_ReportDominantAndSecondaryActsSeparately_AndCarryAcrossBeats()
    {
        var dominantAct = Select(
            [Storylet(ExhibitionSpark), Storylet(ReawakeningSpark), Storylet(DisplayKneel), Storylet(ReawakenAct), Storylet(Ordinary)],
            Live(("exhibitionism", ThemeSlot.Dominant), ("wife-reawakening", ThemeSlot.Secondary)),
            step: 2);
        var first = dominantAct.Result!.Ignition!;
        Assert.Equal(1, first.Counters.Acts);
        Assert.Equal(0, first.Counters.SecondaryActs);
        Assert.EndsWith(" secondary=0", first.Counters.Summary(), StringComparison.Ordinal);

        // The beat after: the dominant has ALREADY acted (its honoured window is committed), so the reservation hands the
        // beat to the live secondary — the other of the operator's two secondary reasons.
        var facts = new List<Fact>
        {
            Ignited("exhibitionism", "dominant", 1),
            Honoured("exhibitionism", 2),
            Ignited("wife-reawakening", "secondary", 1),
        };
        var state = ThemeIgnition.Read(facts, 3) with { Counters = first.Counters };
        var secondaryAct = Select(
            [Storylet(ExhibitionSpark), Storylet(ReawakeningSpark), Storylet(ReawakenAct), Storylet(Ordinary)],
            state,
            step: 3,
            facts: facts);
        var second = secondaryAct.Result!.Ignition!;
        Assert.Equal(ReawakenAct, secondaryAct.Result.Storylet.Id);
        Assert.Equal("secondary", second.Reservation!.ActSlot);
        Assert.Equal(ThemeActReason.Secondary, second.Reservation.ActReason);
        Assert.Equal("theme-act:secondary:wife-reawakening", Assert.Single(second.ActRecords).Label);

        // The counters: one dominant act and one secondary act, the totals carried from the previous beat. (The live
        // state is supplied, so neither of these beats spends an ignition: the ignition total stays where it was.)
        Assert.Equal(0, first.Counters.Ignitions);
        Assert.Equal(2, second.Counters.Acts);
        Assert.Equal(1, second.Counters.ActsByFamily["exhibitionism"]);
        Assert.Equal(1, second.Counters.ActsByFamily["wife-reawakening"]);
        Assert.Equal(1, second.Counters.SecondaryActs);
        Assert.Contains("(exhibitionism=1,wife-reawakening=1)", second.Counters.Summary(), StringComparison.Ordinal);
        Assert.EndsWith(" secondary=1", second.Counters.Summary(), StringComparison.Ordinal);
    }

    /// <summary>
    /// (d, continued) The secondary counter must survive the journal: a resumed session reads its running totals from the
    /// last committed plan (<see cref="ThemeCounters.ReadFromPlan"/>), so the field name has to be the one the plan's
    /// serializer writes. A journal row written before the field existed reads as zero rather than throwing.
    /// </summary>
    [Fact]
    public void TheSecondaryCounter_RoundTripsThroughTheJournaledPlan_AndAnOlderRowReadsAsZero()
    {
        var prior = new ThemeCounters(
            2,
            1,
            0,
            new SortedDictionary<string, int>(StringComparer.Ordinal) { ["exhibitionism"] = 2 })
        {
            SecondaryActs = 1,
        };

        // The same serializer the plan uses (camelCase), so the key `secondaryActs` is the one on the wire.
        var planJson = System.Text.Json.JsonSerializer.Serialize(
            new { ignition = new { counters = prior } },
            DramaJson.Options);
        var read = ThemeCounters.ReadFromPlan(planJson);
        Assert.NotNull(read);
        Assert.Equal(1, read!.SecondaryActs);
        Assert.Equal(prior.Summary(), read.Summary());
        Assert.EndsWith(" secondary=1", read.Summary(), StringComparison.Ordinal);

        var older = ThemeCounters.ReadFromPlan(
            "{\"ignition\":{\"counters\":{\"ignitions\":1,\"noActRefusals\":0,\"duds\":0,\"actsByFamily\":{}}}}");
        Assert.NotNull(older);
        Assert.Equal(0, older!.SecondaryActs);
        Assert.Equal(0, older.Acts);
    }

    // ── (e) no third theme acts ───────────────────────────────────────────────────────────────────────────────────
    [Fact]
    public void AThirdTheme_NeitherIgnitesNorActs_WhileBothSlotsAreLive()
    {
        // Both slots are live; a third family (public-facade) has an eligible act and an eligible spark on the same beat.
        var outcome = Select(
            [
                Storylet(ExhibitionSpark),
                Storylet(ReawakeningSpark),
                Storylet(FacadeSpark),
                Storylet(DisplayKneel),
                Storylet(ReawakenAct),
                Storylet(FacadeAct),
                Storylet(Ordinary),
            ],
            Live(("exhibitionism", ThemeSlot.Dominant), ("wife-reawakening", ThemeSlot.Secondary)),
            step: 2,
            tableau: true);

        // The third theme's spark is refused by the slot count, not by its capability.
        var facadeSpark = outcome.Result!.Ignition!.Sparks.Single(spark => spark.Theme == "public-facade");
        Assert.Equal("slots-full", facadeSpark.Blocked);
        Assert.False(facadeSpark.Caught);

        // The third theme's ACT was excluded by the dominant's reservation and can never be the beat.
        var facadeAct = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == FacadeAct);
        Assert.False(facadeAct.Eligible);
        Assert.Contains(ThemeArc.ReservedFailure("exhibitionism"), facadeAct.Failed);
        Assert.Equal(DisplayKneel, outcome.Result.Storylet.Id);
        // Only the dominant's family is counted as a theme act: the third family did not act.
        Assert.Equal(new[] { "exhibitionism" }, outcome.Result.Ignition.ActFamilies);
        Assert.DoesNotContain("public-facade", outcome.Result.Ignition.Counters.ActsByFamily.Keys);
    }

    // ── (f) the night changes character ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ANightChangesCharacter_FirstThemeIgnitesActsAndReleases_ThenADifferentThemeIgnitesAndActs()
    {
        // Beat 1: the wife-reawakening spark ignites the dominant slot (its roll catches here; the beat is found, not pinned).
        var pool = new List<StoryletEntry>
        {
            Storylet(ReawakeningSpark),
            Storylet(ReawakenAct),
            Storylet(ExhibitionSpark),
            Storylet(DisplayKneel),
            Storylet(Ordinary),
        };
        var birthBeat = FirstCatchingBeat(ReawakeningSpark, "wife-reawakening", "ambient", "She notices the neglect.", from: 1);
        var birth = Select(pool, ThemeState.None, birthBeat);
        Assert.Equal("wife-reawakening", birth.Result!.Ignition!.IgnitedTheme);
        Assert.Equal(ThemeSlot.Dominant, birth.Result.Ignition.IgnitedSlot);
        Assert.Equal(1, birth.Result.Ignition.Counters.Ignitions);

        // Beat 2: it acts — the reservation hands the beat to its own act, journaled as the dominant's.
        var firstActBeat = birthBeat + 1;
        var afterBirth = ThemeIgnition.Read([Ignited("wife-reawakening", "dominant", birthBeat)], firstActBeat) with
        {
            Counters = birth.Result.Ignition.Counters,
        };
        var firstAct = Select(pool, afterBirth, firstActBeat, facts: [Ignited("wife-reawakening", "dominant", birthBeat)]);
        Assert.Equal(ReawakenAct, firstAct.Result!.Storylet.Id);
        Assert.Equal("theme-act:dominant:wife-reawakening", Assert.Single(firstAct.Result.Ignition!.ActRecords).Label);

        // The theme releases because its own arc moves past it (a confession on arc.affair). The slot is handed back and the
        // cooldown starts at the release beat.
        var releaseBeat = firstActBeat + 1;
        var facts = new List<Fact>
        {
            Ignited("wife-reawakening", "dominant", birthBeat),
            Honoured("wife-reawakening", firstActBeat),
        };
        var affairPast = new[] { Arc("arc.affair", ("confession", "fact:9")) };
        var released = ThemeIgnition.Read(facts, releaseBeat, affairPast);
        Assert.Empty(released.Live);
        Assert.Contains("wife-reawakening", released.Decayed);
        Assert.Equal(releaseBeat + ThemeIgnition.CooldownBeats, released.CooldownUntil["wife-reawakening"]);

        // A different theme ignites into the freed DOMINANT slot after the cooldown. The session has already spent one
        // ignition; under the retired cap a second ignition was the last one, and the night could not change character.
        var nextBeat = FirstCatchingBeat(ExhibitionSpark, "exhibitionism", "scene-transforming", "Someone is watching.",
            from: released.CooldownUntil["wife-reawakening"]);
        var free = released with
        {
            Counters = firstAct.Result.Ignition!.Counters,
            StepIndex = nextBeat,
        };
        var second = Select(
            [Storylet(ReawakeningSpark), Storylet(ExhibitionSpark), Storylet(DisplayKneel), Storylet(ReawakenAct), Storylet(Ordinary)],
            free,
            nextBeat,
            facts: facts);
        Assert.Equal("exhibitionism", second.Result!.Ignition!.IgnitedTheme);
        Assert.Equal(ThemeSlot.Dominant, second.Result.Ignition.IgnitedSlot);
        Assert.Equal(2, second.Result.Ignition.Counters.Ignitions);

        // ... and it acts ON the ignition beat: the reservation serves the theme that just took the freed slot, so the new
        // dominant is not a theme that ignites and does nothing.
        Assert.Equal(DisplayKneel, second.Result.Storylet.Id);
        Assert.Equal("theme-act:dominant:exhibitionism", Assert.Single(second.Result.Ignition.ActRecords).Label);

        // The night's journal end to end: two ignitions (one after the other, the first released by its arc), one act each,
        // no dud, no secondary act.
        var final = second.Result.Ignition.Counters;
        Assert.Equal(2, final.Ignitions);
        Assert.Equal(2, final.Acts);
        Assert.Equal(1, final.ActsByFamily["wife-reawakening"]);
        Assert.Equal(1, final.ActsByFamily["exhibitionism"]);
        Assert.Equal(0, final.Duds);
        Assert.Equal(0, final.SecondaryActs);
        Assert.Equal(
            "ignitions=2 acts=2 (exhibitionism=1,wife-reawakening=1) duds=0 no-act=0 secondary=0",
            final.Summary());
    }

    // ── fixtures ───────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One selection run: the real storylets, the cast, the live theme state and the beat's facts.</summary>
    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        int step,
        decimal husbandAttentiveness = 10m,
        bool tableau = false,
        IReadOnlyList<Fact>? facts = null,
        IReadOnlyList<ArcInstance>? arcs = null)
    {
        var agents = Cast(husbandAttentiveness);
        var dyad = new DyadRuntime(
            Wife,
            Other,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m,
                ["attraction"] = 60m,
                ["concealment"] = 10m,
                ["opportunity"] = 50m,
            });

        var stateFacts = new List<Fact>();
        if (facts is not null)
        {
            stateFacts.AddRange(facts);
        }

        // The live themes' ignition facts are committed state in a real night; an act whose precondition reads
        // `exists(fact('theme-ignited', {theme: ...}))` must see them.
        foreach (var theme in themes.Live)
        {
            stateFacts.Add(Ignited(theme.Theme, theme.Slot == ThemeSlot.Dominant ? "dominant" : "secondary", theme.IgnitedStep));
        }

        if (tableau)
        {
            stateFacts.Add(DramaFixtures.MakeFact(
                "at-table-" + step,
                "at-table",
                clockMinute: 120,
                ("a", Wife),
                ("b", Other),
                ("c", Husband)));
        }

        var state = DramaFixtures.State(agents: agents, dyads: [dyad], facts: stateFacts.Concat([DramaFixtures.MakeFact("hidden-wife", "concealed", 100, ("agent", "becky"), ("cover", "curtain"))]).ToList(), clockMinute: 300, stepIndex: step);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            step,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            new SceneSelectionContext(IsOpen: false, PairTogether: true, GapActive: false),
            Affair: null,
            Themes: themes,
            Arcs: arcs));
    }

    /// <summary>
    /// The cast: her nerve/thrill/appetite (the facade and exhibitionism wife halves), his presence-without-attention (the
    /// husband half of every family here), and the other man's state the acts' interests read.
    /// </summary>
    private static List<AgentRuntime> Cast(decimal husbandAttentiveness)
        => [
            With(
                DramaFixtures.Agent(Wife, "wife", arousal: 60m),
                ("affect.thrill", 60m),
                ("disposition.exhibitionism", 60m),
                ("disposition.selfRegard", 50m),
                ("disposition.receptivity", 50m),
                ("disposition.guiltProneness", 50m),
                ("disposition.boundaryFirmness", 40m),
                ("disposition.riskTolerance", 50m),
                ("need.intimacy", 50m),
                ("affect.confidence", 50m)),
            With(
                DramaFixtures.Agent(Other, "other"),
                ("affect.arousal", 50m),
                ("affect.thrill", 40m),
                ("drive.pursuit", 60m),
                ("need.intimacy", 50m)),
            With(
                DramaFixtures.Agent(Husband, "husband"),
                ("disposition.attentiveness", husbandAttentiveness),
                ("disposition.compersion", 40m),
                ("disposition.humiliation", 30m),
                ("affect.tension", 10m)),
        ];

    /// <summary>
    /// The first beat in [from, from + 120) whose roll catches for one spark, found exactly as the ignition pass would (same
    /// stream, same probability), so a proof never depends on a hand-picked lucky beat.
    /// </summary>
    private static int FirstCatchingBeat(
        string sparkId,
        string family,
        string themeClass,
        string? condition,
        int from)
    {
        var spark = Spark(sparkId, family, themeClass, condition);
        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [family] = 1m };
        var state = DramaFixtures.State(agents: Cast(10m), clockMinute: 300, stepIndex: from);
        var view = DramaFixtures.View(state);
        for (var beat = from; beat < from + 120; beat++)
        {
            var plan = ThemeIgnition.Plan([spark], ThemeState.None, view, sceneOpen: false, weights, beat, 42UL);
            if (plan.Report.IgnitedTheme is not null)
            {
                return beat;
            }
        }

        throw new InvalidOperationException($"no {family} ignition roll caught in [{from}, {from + 120})");
    }

    private static ThemeState Live(params (string Family, ThemeSlot Slot)[] slots)
    {
        var live = new List<LiveTheme>(slots.Length);
        foreach (var (family, slot) in slots)
        {
            live.Add(new LiveTheme(family, slot, family == "wife-reawakening" ? "ambient" : "scene-transforming", 1, "ignited", 1));
        }

        return ThemeState.None with { Live = live };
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
        return new SparkCandidate(storylet, theme, themeClass, condition, true, null, Wife, Other, Husband);
    }

    private static Fact Ignited(string theme, string slot, int step)
        => new(
            "fact:" + theme + ":" + slot + ":" + step,
            ThemeIgnition.IgnitedFactType,
            Args(("theme", theme), ("slot", slot), ("class", "scene-transforming"), ("step", (decimal)step)),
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
                (ThemeIgnition.ReservationArg, ThemeIgnition.ReservationHonoured),
                ("step", (decimal)step)),
            FactProvenance.Engine,
            FactChannels.Private,
            true,
            step * 10,
            step,
            false,
            null,
            null);

    private static ArcInstance Arc(string recognizerId, params (string Id, string FactId)[] milestones)
    {
        var recorded = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var milestone in milestones)
        {
            recorded[milestone.Id] = milestone.FactId;
        }

        return new ArcInstance(
            "arc:" + recognizerId,
            recognizerId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            1,
            recorded,
            null);
    }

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
