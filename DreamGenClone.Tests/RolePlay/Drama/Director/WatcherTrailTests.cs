using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-316 option A (operator ruling 2026-12-11): the catch-up beat a slip-first night needs. Session `9ca16636` slipped
/// away at step 6 (`slipped-away`, unnoticed), he heard them at step 8 (`overheard "her laugh, and then a man answering
/// it"`), and the designed order Ã¢â‚¬â€ take while together, then follow when they leave Ã¢â‚¬â€ could never start: the take
/// requires `together(husband, wife)` and the follow requires `concealed(husband)`, and nothing ever makes him hidden.
/// <see cref="Trail"/> is the pre-act sibling: he crosses to where they went and hides there, so the ACT that follows is
/// one he is in the room for (and, with D-316, one the reader gets his POV of).
/// </summary>
public sealed class WatcherTrailTests
{
    private const string Husband = "ken";
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Trail = "conceal.watcher.trail";

    [Theory]
    [InlineData(false, "carries", false)]
    [InlineData(true, "quiet", false)]
    [InlineData(true, "carries", true)]
    [InlineData(true, "unconfigured", false)]
    public void HearingRequiresTheConcretePairsOpenActAndAuthoredSoundPath(bool hasAct, string sound, bool eligible)
    {
        var facts = new List<Fact>();
        if (hasAct)
        {
            facts.Add(DramaFixtures.MakeFact("open", "scene-open", 1200, ("a", Wife), ("b", Dean), ("scene", 1m)));
            facts.Add(DramaFixtures.MakeFact("act", "intimacy-step", 1201,
                ("a", Wife), ("b", Dean), ("code", "1f"), ("scene", 1m)));
        }
        var locations = DramaFixtures.Locations().Select(place => place.Id == DramaFixtures.Garden
            ? place with { Sound = sound }
            : place).ToList();
        if (sound == "unconfigured")
        {
            var error = Assert.Throws<DramaConfigurationException>(() => Select(false,
                storylets: [LoadStorylet("husband.hears-something")],
                factsOverride: facts, locationsOverride: locations));
            Assert.Equal("DRAMA-CFG-002", error.Code);
            Assert.Contains("sound setting", error.Message, StringComparison.Ordinal);
            return;
        }

        var outcome = Select(false, storylets: [LoadStorylet("husband.hears-something")],
            factsOverride: facts, locationsOverride: locations);
        var hearing = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == "husband.hears-something");
        if (eligible)
        {
            Assert.True(hearing.Eligible, string.Join(", ", hearing.Failed.Concat(hearing.FailedClauses)));
            Assert.Equal("husband.hears-something", outcome.Result?.Storylet.Id);
        }

        else
        {
            Assert.False(hearing.Eligible);
        }
    }

    [Fact]
    public void PublicPairCover_DoesNotBecomeAPrivateTrailEvenWithAnOldDepartureCue()
    {
        var outcome = Select(false, storylets: [LoadStorylet(Trail)], factsOverride:
        [
            DramaFixtures.MakeFact("slip", "slipped-away", 1200, ("a", Wife), ("b", Dean), ("how", "slipped")),
            DramaFixtures.MakeFact("departure", "observed-interaction", 1200,
                ("a", Husband), ("b", Wife), ("kind", "departure")),
            DramaFixtures.MakeFact("cover", "cover", 1201,
                ("a", Wife), ("b", Dean), ("kind", "structural"), ("scope", "facade")),
        ]);

        var trail = Assert.Single(outcome.Report.Candidates, candidate => candidate.StoryletId == Trail);
        Assert.False(trail.Eligible);
        Assert.True(trail.Failed.Contains("watcher:public-cover-not-departure", StringComparer.Ordinal),
            string.Join(", ", trail.Failed.Concat(trail.FailedClauses)));
    }

    [Fact]
    public void TheTrailStorylet_IsThePreActCatchUp()
    {
        var storylet = LoadStorylet(Trail);

        // Only the watcher renders: the pair are bound (their ids feed the effects and the CEL) but have no position, so
        // no pair-side prompt can carry his contract.
        Assert.Equal([DramaRoles.Husband], storylet.Payload.Roles.Where(role => role.Renders).Select(role => role.Name));

        // The cue: they left (a slip-away) or he heard them Ã¢â‚¬â€ and it is a PRE-ACT beat, so no intimacy-step is required.
        Assert.Contains("not colocated(husband, wife)", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, other)", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("slipped-away", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("overheard", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("intimacy-step", storylet.Payload.Preconditions, StringComparison.Ordinal);
        // D-486: the "not already concealed" gate reads the CURRENT concealment (not hidden), not the existence of any
        // earlier concealed fact; the session-wide form made the watcher watch only the first encounter.
        Assert.Contains("not hidden(husband)", storylet.Payload.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("not exists(fact('concealed'", storylet.Payload.Preconditions, StringComparison.Ordinal);

        // What it does: he hides (the fact the follow and the POV predicate both need) and moves to where they are.
        Assert.Contains(storylet.Payload.Effects, effect => effect.Contains("fact('concealed'", StringComparison.Ordinal));
        Assert.Contains(storylet.Payload.Effects, effect => effect.Contains("move_to('husband', 'wife')", StringComparison.Ordinal));

        // The contract stays place-agnostic: the pair may be in a garden, a hall or a room, and it never stages a
        // discovery (that is the decided `watch.confront` beat's business).
        Assert.DoesNotContain("room", string.Join(" ", storylet.Payload.Contract.MustInclude), StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            storylet.Payload.Contract.MustInclude,
            clause => clause.Contains("first new movement is the husband's", StringComparison.Ordinal));
        Assert.Contains(storylet.Payload.Contract.MustNot, clause => clause.Contains("discovery", StringComparison.Ordinal));
    }

    [Fact]
    public void ASlippedAwayPair_LeavesTheTrailEligible_BeforeAnyAct()
    {
        var outcome = Select(trailPending: true);

        var trail = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Trail);
        Assert.True(trail.Eligible, string.Join(",", trail.Failed));
        Assert.DoesNotContain(trail.Failed, failure => failure.StartsWith("thread:", StringComparison.Ordinal));

        // A+B: he is still free and the pair left last step, so the catch-up takes the beat. Without it the party/act
        // draw wins (the probe below) and he stays in the living room â€” session 9ca16636 steps 7-9.
        Assert.Equal(Trail, outcome.Result?.Storylet.Id);
    }

    [Fact]
    public void ASlippedAwayPair_WithAnOpenAct_StillGetsTheTrail()
    {
        // D-397 (session f093d9bb steps 12-13): the pair slipped away while an act was open. The trail was eligible,
        // but D-363/D-365's open-act ownership ran before the one-shot catch-up and zeroed it; the trail did not fire
        // until after the second encounter. The specific post-slip catch-up must run before the open-act ownership.
        var outcome = Select(trailPending: true, openAct: true);

        var trail = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == Trail);
        Assert.True(trail.Eligible, string.Join(",", trail.Failed));
        Assert.Equal(Trail, outcome.Result?.Storylet.Id);
    }

    [Fact]
    public void AfterTheTrail_WithAConcealedWatcher_ThePairActTakesTheBeat_AndCarriesHisPov()
    {
        var act = LoadStorylet("act.neck.performative");
        var watchful = LoadStorylet("husband.watchful");

        var outcome = Select(
            trailPending: false,
            concealed: true,
            threads: StateFor(SceneThread.Watch, beat: 1),
            storylets: [act, watchful]);

        var watchRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "husband.watchful");
        Assert.False(watchRow.Eligible, string.Join(",", watchRow.Failed));
        Assert.Contains(SceneThread.WatchYieldsToActFailure, watchRow.Failed);
        Assert.Equal("act.neck.performative", outcome.Result?.Storylet.Id);
        Assert.Contains(act.Payload.Effects, effect => effect.Contains("fact('intimacy-step'", StringComparison.Ordinal));

        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, DramaRoles.Wife, location: DramaFixtures.Garden),
            DramaFixtures.Agent(Dean, DramaRoles.Other, location: DramaFixtures.Garden),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: DramaFixtures.Garden),
        };
        var state = DramaFixtures.State(
            agents: agents,
            facts: [DramaFixtures.MakeFact("hidden", "concealed", 1200, ("agent", Husband), ("cover", "dark"))],
            stepIndex: 7);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
        };
        var husbandPov = WatcherPov.AgentId(
            state,
            DramaFixtures.Garden,
            act,
            bindings,
            ConcealmentState.InForce(state.Facts));
        Assert.Equal(Husband, husbandPov);
    }

    [Fact]
    public void BeforeTheTrail_WithoutAConcealedWatcher_TheGenericWatchIsNotSuppressed()
    {
        var outcome = Select(
            trailPending: false,
            concealed: false,
            husbandInGarden: true,
            threads: StateFor(SceneThread.Watch, beat: 1),
            storylets: [LoadStorylet("act.neck.performative"), LoadStorylet("husband.watchful")]);

        var watchRow = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "husband.watchful");
        Assert.True(watchRow.Eligible, string.Join(",", watchRow.Failed));
        Assert.DoesNotContain(SceneThread.WatchYieldsToActFailure, watchRow.Failed);
    }

    [Fact]
    public void WithoutThePendingFlag_TheTrailTakesNoBeat()
    {
        // The reservation is one-shot and cue-driven: with no slip on the previous step the catch-up is an ordinary
        // candidate (eligible here, because the state still shows the slip), and nothing else is excluded by the watcher.
        var outcome = Select(trailPending: false);

        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.DoesNotContain(StoryletSelector.WatcherTrailFailure, party.Failed);
        Assert.NotEqual(Trail, outcome.Result?.Storylet.Id);
    }

    [Theory]
    [InlineData("conceal.watcher.trail")]
    [InlineData("conceal.watcher.take")]
    [InlineData("conceal.watcher.take.predatory")]
    [InlineData("conceal.watcher.take.reluctant")]
    public void TheConcealmentBeats_ReadCurrentConcealment_NotTheFirstWatch(string id)
    {
        // D-486 (run 8 85f9b71c): the voyeur watcher concealed himself for the first encounter only. The trail/take
        // gates read `not exists(fact('concealed', {agent: husband, cover: 'dark'}))` over the whole session, so after
        // the first conceal the husband could never conceal again even after the watcher-return released him.
        var storylet = LoadStorylet(id);

        if (id.StartsWith("conceal.watcher.take", StringComparison.Ordinal))
        {
            Assert.Contains("not hidden(husband)", storylet.Payload.Preconditions, StringComparison.Ordinal);
        }
        else
        {
            Assert.Contains("not hidden(husband)", storylet.Payload.Preconditions, StringComparison.Ordinal);
        }
        Assert.DoesNotContain("not exists(fact('concealed'", storylet.Payload.Preconditions, StringComparison.Ordinal);
    }

    [Fact]
    public void ASecondWatch_IsEligibleAgain_AfterTheFirstReturnReleasedTheHusband()
    {
        var trail = LoadStorylet(Trail);
        var state = new FakeCelState { StepIndex = 30 };
        state.AddAgent(Husband);
        state.AddAgent(Wife);
        state.AddAgent(Dean);
        state.SetPresence(Husband, "game-room");
        state.SetPresence(Wife, DramaFixtures.Garden);
        state.SetPresence(Dean, DramaFixtures.Garden);
        state.SetAgentDimension(Husband, "disposition.voyeurism", 84m);
        state.SetAgentDimension(Husband, "disposition.attentiveness", 77m);
        state.AddFactAtStep("slipped-away", Args(("a", Wife), ("b", Dean), ("how", "slipped")), 1200, 8);
        state.AddFactAtStep("concealed", Args(("agent", Husband), ("cover", "dark")), 1300, 9);
        state.AddFactAtStep("concealed", Args(("agent", Husband), ("cover", "none")), 1400, 14);
        state.AddFactAtStep("watcher-returned", Args(("a", Husband)), 1400, 14);

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [DramaRoles.Husband] = Husband,
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
        };
        Assert.True((bool)CelEvaluator.Evaluate(CelParser.Parse(trail.Payload.Preconditions), state, bindings)!);

        // Currently hidden: the trail is not a second conceal; the follow/take cover that.
        state.AddFactAtStep("concealed", Args(("agent", Husband), ("cover", "dark")), 1500, 20);
        Assert.False((bool)CelEvaluator.Evaluate(CelParser.Parse(trail.Payload.Preconditions), state, bindings)!);
    }

    [Fact]
    public void TheWatcherReturn_IsScopedToTheCurrentEncounter_NotTheFirstReturn()
    {
        var ret = LoadStorylet("conceal.watcher.return");
        Assert.DoesNotContain("not exists(fact('watcher-returned'", ret.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("beats_since(fact('finish', {}), none: 99) <= 3", ret.Payload.Preconditions, StringComparison.Ordinal);
        Assert.Contains("beats_since(fact('finish-resolved', {a: wife}), none: 99) <= 2", ret.Payload.Preconditions, StringComparison.Ordinal);

        var state = new FakeCelState { StepIndex = 22 };
        state.AddAgent(Husband);
        state.AddAgent(Wife);
        state.AddAgent(Dean);
        state.SetPresence(Husband, DramaFixtures.Garden);
        state.SetPresence(Wife, DramaFixtures.Garden);
        state.SetPresence(Dean, DramaFixtures.Garden);
        state.AddFactAtStep("finish", Args(("a", Dean), ("b", Wife), ("place", "On Tits"), ("scene", 1m)), 1200, 12);
        state.AddFactAtStep("scene-close", Args(("a", Wife), ("b", Dean), ("scene", 1m)), 1200, 12);
        state.AddFactAtStep("finish-resolved", Args(("a", Wife), ("b", Dean), ("how", "leave")), 1210, 13);
        state.AddFactAtStep("concealed", Args(("agent", Husband), ("cover", "dark")), 1250, 9);
        state.AddFactAtStep("concealed", Args(("agent", Husband), ("cover", "none")), 1260, 14);
        state.AddFactAtStep("watcher-returned", Args(("a", Husband)), 1260, 14);
        state.AddFactAtStep("concealed", Args(("agent", Husband), ("cover", "dark")), 1300, 20);

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [DramaRoles.Husband] = Husband,
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
        };

        // During the second encounter, before its finish: the old finish/resolve are too old.
        Assert.False((bool)CelEvaluator.Evaluate(CelParser.Parse(ret.Payload.Preconditions), state, bindings)!);

        // After the second finish and resolve: the return is this encounter's, not the first one's.
        state.AddFactAtStep("finish", Args(("a", Dean), ("b", Wife), ("place", "On Tits"), ("scene", 2m)), 1350, 24);
        state.AddFactAtStep("scene-close", Args(("a", Wife), ("b", Dean), ("scene", 2m)), 1350, 24);
        state.AddFactAtStep("finish-resolved", Args(("a", Wife), ("b", Dean), ("how", "leave")), 1360, 25);
        state.StepIndex = 26;
        Assert.True((bool)CelEvaluator.Evaluate(CelParser.Parse(ret.Payload.Preconditions), state, bindings)!);

        // Once this encounter's watcher-return has committed, the beat does not repeat.
        state.AddFactAtStep("watcher-returned", Args(("a", Husband)), 1370, 26);
        state.StepIndex = 27;
        Assert.False((bool)CelEvaluator.Evaluate(CelParser.Parse(ret.Payload.Preconditions), state, bindings)!);
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            values[key] = value;
        }

        return values;
    }

    private static SelectionOutcome Select(
        bool trailPending,
        bool openAct = false,
        bool concealed = false,
        bool husbandInGarden = false,
        SceneThreadState? threads = null,
        IReadOnlyList<StoryletEntry>? storylets = null,
        IReadOnlyList<Fact>? factsOverride = null,
        IReadOnlyList<LocationDefinition>? locationsOverride = null)
    {
        var agents = new List<AgentRuntime>
        {
            WithTension(DramaFixtures.Agent(Wife, DramaRoles.Wife, arousal: 50m, location: DramaFixtures.Garden), 20m),
            WithTension(DramaFixtures.Agent(Dean, DramaRoles.Other, location: DramaFixtures.Garden), 30m),
            // 9ca16636's husband: voyeurism 84.01, attentiveness 77.5 — far above the trail's 20/25. In the D-463
            // regression he is in the garden and already concealed by the trail.
            WithTension(
                DramaFixtures.Agent(
                    Husband,
                    DramaRoles.Husband,
                    location: concealed || husbandInGarden ? DramaFixtures.Garden : DramaFixtures.LivingRoom) with
                {
                    Dims = WithDims(
                        DramaFixtures.Agent(
                            Husband,
                            DramaRoles.Husband,
                            location: concealed || husbandInGarden ? DramaFixtures.Garden : DramaFixtures.LivingRoom).Dims,
                        ("disposition.voyeurism", 84.01m),
                        ("disposition.attentiveness", 77.5m)),
                },
                40m),
        };

        var facts = new List<Fact>
        {
            // Step 6 of 9ca16636: the pair left the party unnoticed.
            DramaFixtures.MakeFact("slip", "slipped-away", 1200, ("a", Wife), ("b", Dean), ("how", "unnoticed")),
            // Step 8: he heard them.
            DramaFixtures.MakeFact("heard", "overheard", 1200, ("a", Wife), ("b", Dean), ("by", Husband), ("kind", "encounter"), ("what", "their breath")),
            // D-554: the pair have crossed, so the ladder act's pre-encounter gate is satisfied and the D-463
            // watch-yields-to-act fixture measures the watch lane, not the pre-encounter gate.
            DramaFixtures.MakeFact("crossed", "crossed", 1200, ("a", Wife), ("b", Dean)),
        };
        if (concealed)
        {
            facts.Add(DramaFixtures.MakeFact("hidden", "concealed", 1200, ("agent", Husband), ("cover", "dark")));
            facts.Add(DramaFixtures.MakeFact(
                "vantage",
                "vantage",
                1200,
                ("agent", Husband),
                ("detail", "the place he has found hides him; the garden's own cover breaks their view of him")));
        }

        var state = DramaFixtures.State(agents: agents, facts: factsOverride ?? facts, stepIndex: 7);
        var candidates = storylets ?? new List<StoryletEntry>
        {
            LoadStorylet(Trail),
            // The competition that matters: the first act is LEGAL in this state (the pair are together in the garden),
            // so the pre-scene stand-down must not silence the watcher's catch-up.
            LoadStorylet("act.gaze"),
            DramaFixtures.MakeStorylet(
                "party.smalltalk",
                tags: ["agenda:attention-seeking"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "50"),
        };

        return StoryletSelector.TrySelect(new SelectionRequest(
            candidates,
            agents,
            IntentionCalculator.Compute(agents, candidates, DramaFixtures.View(state)),
            DramaFixtures.View(state),
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            7,
            42UL,
            0,
            0,
            locationsOverride ?? DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: openAct, PairTogether: openAct, GapActive: false)
            {
                Phase = EncounterPhase.None,
                OpenActCode = openAct ? "1g" : null,
            },
            Threads: threads,
            WatcherTrailPending: trailPending,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy()));
    }


    /// <summary>The fixture carries no <c>affect.tension</c>; the trail's interest reads it (and the packet's tension is real).</summary>
    private static SceneThreadState StateFor(string kind, int beat)
        => new(new LiveSceneThread(kind, 0, Wife, Dean, Husband, 5, beat), null);

    private static AgentRuntime WithTension(AgentRuntime agent, decimal tension)
        => agent with { Dims = WithDims(agent.Dims, ("affect.tension", tension)) };

    private static SortedDictionary<string, decimal> WithDims(
        SortedDictionary<string, decimal> dims,
        params (string Path, decimal Value)[] additions)
    {
        var copy = new SortedDictionary<string, decimal>(dims, StringComparer.Ordinal);
        foreach (var (path, value) in additions)
        {
            copy[path] = value;
        }

        return copy;
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
