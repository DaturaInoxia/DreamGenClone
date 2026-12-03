using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// PUBLIC-FACADE ACTS (2026-11-23). The family the operator reported as "it ignites and does nothing" now has its own
/// acts, and this file is the five level proofs the fix was specified against:
/// <list type="letter">
/// <item><b>(a)</b> at least one entry act is reachable from state alone (no prior fact of its own family) and it
/// requires the husband PRESENT and UNAWARE.</item>
/// <item><b>(b)</b> the concealed-in-plain-sight act is eligible with the husband in conversational range and
/// concealment ≥ 20, and ineligible when he is absent — and the table path is anchored on the ARENA model's
/// <c>gathered</c> fact, not the retired ordered evening.</item>
/// <item><b>(c)</b> the adjacent-space act requires the separation, and the composed-return act writes
/// <c>facade-held</c>.</item>
/// <item><b>(d)</b> the composite <c>tendency.public-facade-exhibition</c> appears in the Party's tendencies at 1 and a
/// session's own list overrides it.</item>
/// <item><b>(e)</b> a discovery act (<c>noticed</c>/<c>evidence-found</c>) is not tagged public-facade — the discovery
/// theme is where he notices or finds out, the facade theme is where he stays unaware.</item>
/// </list>
/// UNDER-HIS-NOSE (2026-11-23) adds the two knowledge variants — <c>publicfacade.pretends</c> and
/// <c>publicfacade.knows-she-does-not</c> — and the <c>facade-seen</c> fact they write; the uncovered-in-plain-sight
/// proofs above are the UNAWARE variant (i) and stay exactly as they were.
/// The pack is the source of truth: every assertion loads the generated <c>content/drama</c> entries, never the converter's
/// in-memory tables.
/// </summary>
public sealed class PublicFacadeActTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";

    private const string PartyScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string PartyBecky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string PartyDean = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string PartyKen = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private static readonly string[] OwnActs =
    [
        "publicfacade.under-cover",
        "publicfacade.under-cover.composed",
        "publicfacade.under-cover.shaken",
        "publicfacade.slip-aside",
        "publicfacade.composed-return",
        "publicfacade.composed-return.practised",
        "publicfacade.composed-return.shaken",
        "publicfacade.display-unseen",
        "publicfacade.display-unseen.composed",
        "publicfacade.display-unseen.shaken",
        "publicfacade.pretends",
        "publicfacade.knows-she-does-not",
        "publicfacade.composure",
    ];

    [Fact]
    public void TheFamilyActs_EachTaggedWithItsFactAndThread()
    {
        var storylets = Storylets();
        var expected = new (string Id, string Fact, string Thread)[]
        {
            ("publicfacade.under-cover", "facade-cover-touch", SceneThread.Conceal),
            ("publicfacade.slip-aside", "facade-stepped-aside", SceneThread.Conceal),
            ("publicfacade.composed-return", "facade-held", SceneThread.Conceal),
            ("publicfacade.display-unseen", "facade-display", SceneThread.Exposure),
            ("publicfacade.pretends", "facade-seen", SceneThread.Conceal),
            ("publicfacade.knows-she-does-not", "facade-seen", SceneThread.Conceal),
            ("publicfacade.composure", "facade-held", SceneThread.Conceal),
            // EROTIC-ARC PHASE 3 (2026-12-02): the two opposed registers of each of the family's three shared-top-dim
            // pairs. Each writes the SAME fact as its base (and so the base's one-shot guard closes whichever fired), and
            // each keeps the base's thread.
            ("publicfacade.under-cover.composed", "facade-cover-touch", SceneThread.Conceal),
            ("publicfacade.under-cover.shaken", "facade-cover-touch", SceneThread.Conceal),
            ("publicfacade.display-unseen.composed", "facade-display", SceneThread.Exposure),
            ("publicfacade.display-unseen.shaken", "facade-display", SceneThread.Exposure),
            ("publicfacade.composed-return.practised", "facade-held", SceneThread.Conceal),
            ("publicfacade.composed-return.shaken", "facade-held", SceneThread.Conceal),
        };

        foreach (var (id, fact, thread) in expected)
        {
            Assert.True(storylets.TryGetValue(id, out var payload), $"no public-facade act '{id}'.");
            Assert.Contains("theme:public-facade", payload.Tags, StringComparer.Ordinal);
            Assert.True(ThemeArc.IsAct(payload), $"{id} is not a theme act");
            Assert.Null(payload.ThemeStage);
            Assert.Empty(payload.Checks);
            Assert.Contains(payload.Effects, effect => effect.Contains($"fact('{fact}'", StringComparison.Ordinal));
            Assert.Equal(thread, SceneThread.KindOf(payload, id));
        }

        // The four fact types the unaware acts write exist with their args, the table affordance is a fact too, and the
        // knowledge variants' own act record exists with its `how`.
        var facts = FactTypes();
        Assert.Contains("how", facts["facade-cover-touch"].Args.Select(arg => arg.Name));
        Assert.Contains("where", facts["facade-stepped-aside"].Args.Select(arg => arg.Name));
        Assert.Contains("what", facts["facade-display"].Args.Select(arg => arg.Name));
        Assert.Contains("how", facts["facade-held"].Args.Select(arg => arg.Name));
        Assert.Contains("how", facts["facade-seen"].Args.Select(arg => arg.Name));
        Assert.Contains("c", facts["at-table"].Args.Select(arg => arg.Name));
    }

    [Fact]
    public void TheTableauBeat_SeatsTheThreeAtTheTable_AndWritesTheAffordanceTheConcealedActReads()
    {
        var storylets = Storylets();
        var beat = storylets["world.at-the-table"];

        // The beat that puts them at the table is a WORLD beat, and its gate is the tableau: all three present, the wife
        // together with BOTH men (the husband included) after the ARENA gather.
        Assert.True(beat.Initiator.World);
        Assert.Contains("present(husband)", beat.Preconditions, StringComparison.Ordinal);
        Assert.Contains("present(other)", beat.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, husband)", beat.Preconditions, StringComparison.Ordinal);
        Assert.Contains("together(wife, other)", beat.Preconditions, StringComparison.Ordinal);
        // UNDER-HIS-NOSE (2026-11-23): the predecessor is the arena model's `gathered` fact (world.join-the-party /
        // world.gather-back), never the retired ordered evening's `world.gather` scene-beat — the concurrency slice made
        // the arrival the night's gather, and a table that needed world.gather would depend on a beat that never plays.
        Assert.Contains("fact('gathered'", beat.Preconditions, StringComparison.Ordinal);
        Assert.DoesNotContain("world.gather'", beat.Preconditions, StringComparison.Ordinal);
        // TABLEAU-REACH (2026-11-23): the beat requires the room's TABLE affordance (the scenario's own `surfaces`
        // vocabulary), checked by the engine's placement pass. It is not a clock gate: a party has a table at 00:30.
        Assert.Equal("table", beat.RequiresSurface);
        Assert.DoesNotContain("world.clock.minute", beat.Preconditions, StringComparison.Ordinal);
        Assert.Contains(beat.Effects, effect => effect.Contains("fact('at-table'", StringComparison.Ordinal));

        // The arena arrival writes the gather the tableau reads.
        var arrival = storylets["world.join-the-party"];
        Assert.Contains(arrival.Effects, effect => effect.Contains("fact('gathered'", StringComparison.Ordinal));
        Assert.Contains(arrival.Effects, effect => effect.Contains("fact('scene-beat'", StringComparison.Ordinal));

        // The concealed act reads the fact — a location's surfaces cannot be read from CEL, so the table is state.
        var act = storylets["publicfacade.under-cover"];
        Assert.Contains("fact('at-table'", act.Preconditions, StringComparison.Ordinal);
        Assert.Contains("location(wife).privacy", act.Preconditions, StringComparison.Ordinal);
    }

    // ── LEVEL PROOF (a) ─────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheEntryAct_IsReachableFromStateAlone_AndRequiresTheHusbandPresentAndUnaware()
    {
        var act = Storylets()["publicfacade.under-cover"];

        // No facade fact of any kind is committed: the only facts in play are the engine's ignition marker. The act is
        // eligible — the family is NOT self-gated.
        var state = PublicFacadeState();
        Assert.True(Evaluate(act.Preconditions, state), "the entry act must fire from state alone");

        // The husband PRESENT is required: the facade is about a man who is in the room.
        Assert.Contains("present(husband)", act.Preconditions, StringComparison.Ordinal);
        state.RemovePresence(Ken);
        Assert.False(Evaluate(act.Preconditions, state), "without the husband there is no facade");

        // The husband UNAWARE is required: the moment he has noticed, found evidence, discovered or reached either
        // knowledge state, this UNAWARE act is not eligible. The knowledge states do not kill the family — the two
        // variants open instead (PublicFacadeCompleteTests) — but they close this act.
        foreach (var factType in new[] { "noticed", "evidence-found", "discovered", "hides-knows", "knows-she-does-not" })
        {
            var aware = PublicFacadeState();
            aware.AddFact(factType, FactArgs(("a", Ken), ("b", Becky)), clockMinute: 40);
            Assert.False(
                Evaluate(act.Preconditions, aware),
                $"the unaware entry act must not fire when the husband has '{factType}'");
        }
    }

    // ── LEVEL PROOF (b) ─────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheConcealedAct_NeedsConversationalRangeAndCover_AndFailsWithTheHusbandAbsent()
    {
        var act = Storylets()["publicfacade.under-cover"];

        // Husband in conversational range (same place), concealment exactly at the floor: eligible.
        var atFloor = PublicFacadeState(concealment: 20m);
        Assert.True(Evaluate(act.Preconditions, atFloor), "concealment 20 with the husband in range must be eligible");

        // Below the floor and no cover fact: ineligible.
        var belowFloor = PublicFacadeState(concealment: 19m);
        Assert.False(Evaluate(act.Preconditions, belowFloor), "concealment 19 with no cover must not be eligible");

        // The furniture/cover affordance satisfies it instead of the number.
        var covered = PublicFacadeState(concealment: 0m);
        covered.AddFact("cover", FactArgs(("a", Becky), ("b", Dean), ("kind", "table")), clockMinute: 30);
        Assert.True(Evaluate(act.Preconditions, covered), "a cover fact must satisfy the cover gate");

        // Husband absent: ineligible even with the best cover.
        var absent = PublicFacadeState(concealment: 90m);
        absent.RemovePresence(Ken);
        Assert.False(Evaluate(act.Preconditions, absent), "the concealed act must not fire with the husband absent");

        // Husband present but in ANOTHER room (not conversational range): ineligible.
        var elsewhere = PublicFacadeState(concealment: 90m);
        elsewhere.SetPresence(Ken, "kitchen");
        Assert.False(Evaluate(act.Preconditions, elsewhere), "the concealed act needs him within conversational range");
    }

    [Fact]
    public void TheTablePath_IsEligibleWithNoConcealment_FallsOutsideThePartyRooms_AndNeedsTheHusband()
    {
        // ADDITION (operator, 2026-11-23): the concealed-in-plain-sight mode is anchored at a TABLE. CEL cannot read a
        // location's declared surfaces, so `world.at-the-table` writes the `at-table` fact and the act accepts it as an
        // equivalent of the concealment floor — provided the scene is still in the party's shared rooms (privacy <= 45).
        var act = Storylets()["publicfacade.under-cover"];

        // At the table, in the living room (privacy 20), no concealment and no cover fact: eligible.
        var atTable = PublicFacadeState(concealment: 0m);
        atTable.AddFact(
            "at-table",
            FactArgs(("a", Becky), ("b", Dean), ("c", Ken)),
            clockMinute: 65);
        Assert.True(Evaluate(act.Preconditions, atTable), "the table is the cover: no concealment number needed");

        // The husband is at the table but the tableau is stale — they have moved out to the garden (privacy 90): the
        // table fact no longer makes the act eligible (and with no cover/concealment it is ineligible outright).
        var garden = PublicFacadeState(concealment: 0m);
        garden.SetPresence(Becky, "garden");
        garden.SetPresence(Dean, "garden");
        garden.SetPresence(Ken, "garden");
        garden.SetLocationPrivacy(Becky, 90m);
        garden.AddFact("at-table", FactArgs(("a", Becky), ("b", Dean), ("c", Ken)), clockMinute: 65);
        Assert.False(Evaluate(act.Preconditions, garden), "a stale table fact must not carry the act into the garden");

        // The husband is still the gate: at the table with him absent, no facade.
        var alone = PublicFacadeState(concealment: 0m);
        alone.RemovePresence(Ken);
        alone.AddFact("at-table", FactArgs(("a", Becky), ("b", Dean), ("c", Ken)), clockMinute: 65);
        Assert.False(Evaluate(act.Preconditions, alone), "the table tableau still needs the husband");
    }

    // ── LEVEL PROOF (c) ─────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TheAdjacentSpaceAct_RequiresTheSeparation_AndTheComposedReturnWritesFacadeHeld()
    {
        var slip = Storylets()["publicfacade.slip-aside"];
        var ret = Storylets()["publicfacade.composed-return"];

        // Together with the husband: no separation, so the adjacent-space act is not eligible.
        var together = PublicFacadeState();
        Assert.False(Evaluate(slip.Preconditions, together), "the adjacent-space act needs the separation");

        // Briefly separated at the party: she and the other man through the door, the husband still in the party room.
        var separated = PublicFacadeState();
        separated.SetPresence(Becky, "hallway");
        separated.SetPresence(Dean, "hallway");
        separated.SetPresence(Ken, "living-room");
        Assert.True(Evaluate(slip.Preconditions, separated), "the separation is the adjacent-space act's gate");

        // The composed return needs the separation fact the slip wrote, plus being back with the husband.
        Assert.False(Evaluate(ret.Preconditions, PublicFacadeState()), "the return needs the separation first");
        var returned = PublicFacadeState();
        returned.AddFact(
            "facade-stepped-aside",
            FactArgs(("a", Becky), ("b", Dean), ("where", "the hallway")),
            clockMinute: 45);
        Assert.True(Evaluate(ret.Preconditions, returned), "the return fires once she is back and the slip is committed");

        // It writes facade-held: the state the discovery side reads.
        Assert.Contains("facade-held", ret.Effects.Single(effect => effect.Contains("facade-held", StringComparison.Ordinal)), StringComparison.Ordinal);

        // The composure is the other mode's closing beat: it needs the concealed touch or the display, and writes the
        // same fact. It is deliberately not reachable from the adjacent-space slip (the return is that mode's close).
        var composure = Storylets()["publicfacade.composure"];
        Assert.False(Evaluate(composure.Preconditions, returned), "the composure is not the adjacent mode's close");
        var touched = PublicFacadeState();
        touched.AddFact("facade-cover-touch", FactArgs(("a", Becky), ("b", Dean), ("how", "her hand")), clockMinute: 50);
        Assert.True(Evaluate(composure.Preconditions, touched), "the composure follows the concealed mode");
        Assert.Contains(composure.Effects, effect => effect.Contains("fact('facade-held'", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryFactTheActsWrite_IsReadByAnotherEntry()
    {
        // The "state, not prose" guard: a fact only its own act reads is a sentence with a schema. facade-cover-touch,
        // facade-display and facade-seen are the composure's three closes, facade-stepped-aside is the composed return's,
        // and facade-held is the discovery family's evidence beat. `watched` is a knowledge fact and its consumer is the
        // acceptance ladder (a C# pass, not a storylet), so it is asserted separately below.
        string[] readFacts = ["facade-cover-touch", "facade-stepped-aside", "facade-display", "facade-seen", "facade-held"];
        var storylets = Storylets();
        var readers = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        foreach (var (id, payload) in storylets)
        {
            foreach (var factType in readFacts)
            {
                if (payload.Preconditions.Contains($"fact('{factType}'", StringComparison.Ordinal)
                    && !payload.Effects.Any(effect => effect.Contains($"fact('{factType}'", StringComparison.Ordinal)))
                {
                    if (!readers.TryGetValue(factType, out var set))
                    {
                        set = new SortedSet<string>(StringComparer.Ordinal);
                        readers[factType] = set;
                    }

                    set.Add(id);
                }
            }
        }

        foreach (var factType in readFacts)
        {
            Assert.True(readers.ContainsKey(factType), $"{factType} is written but no other entry reads it");
        }

        // facade-held is the one the discovery side consumes; the two knowledge variants' act record is closed by the
        // composure like the unaware modes.
        Assert.Contains("discovery.evidence-appears", readers["facade-held"]);
        Assert.Contains("publicfacade.composure", readers["facade-seen"]);

        // `watched` is written only by the two seeing variants, on Covert, and its consumer outside the writer is the
        // acceptance ladder's evidence reading.
        foreach (var id in new[] { "publicfacade.pretends", "publicfacade.knows-she-does-not" })
        {
            var payload = storylets[id];
            var watched = Assert.Single(payload.Effects, effect => effect.Contains("fact('watched'", StringComparison.Ordinal));
            Assert.Contains("channel: 'Covert'", watched, StringComparison.Ordinal);
            Assert.Contains(payload.Contract.CovertActions, action => action.ActorRole == "husband");
        }

        Assert.Equal(
            HusbandAcceptance.Suspects,
            HusbandAcceptance.EvidenceRung(
                [DramaFixtures.MakeFact("watched-1", "watched", clockMinute: 30, ("a", Ken), ("b", Becky))],
                Ken,
                Becky));
    }

    // ── LEVEL PROOF (d) ─────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task ThePartyDeclaresNoTendencies_AndASessionMayStillChooseOne()
    {
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the Party's four-tendency lean is GONE (two of its four
        // were not themes any more), and the model's principle 2 is that the engine picks the theme from the cast. The
        // create screen therefore has nothing to offer for the Party. A session may still declare an explicit nudge, and
        // that list — not the scenario's — is what the settings carry.
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var setup = LoadScenarioSetup();
        Assert.Empty(setup.Tendencies);

        var scenario = new Scenario
        {
            Id = PartyScenarioId,
            Characters =
            [
                new Character { Id = PartyBecky, Name = "Becky" },
                new Character { Id = PartyDean, Name = "Dean" },
                new Character { Id = PartyKen, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        Assert.Empty(options.Tendencies);

        // The catalog really holds the bundle a session may choose, so the options step can resolve it.
        var facade = LoadTendencyBundle("tendency.public-facade");
        Assert.Contains(facade.TagWeights, weight => weight.Tag == "theme:public-facade");

        var chosen = new[]
        {
            new DramaTendencyOption("tendency.public-facade", "Under his nose", 3m, DramaOptionSource.Operator),
        };
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            chosen,
            options.AgentControl,
            PartyKen,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);
        Assert.Equal(new[] { new TendencySetting("tendency.public-facade", 3m) }, settings.Tendencies);
    }

    // ── LEVEL PROOF (e) ─────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void DiscoveryActs_AreBranchActs_AndTheArcReadsStaySeparate()
    {
        var storylets = Storylets();

        // Every storylet that writes a discovery fact is tagged with the branch, never with the public-facade theme.
        foreach (var (id, payload) in storylets)
        {
            var writes = string.Join(";", payload.Effects);
            if (writes.Contains("fact('noticed'", StringComparison.Ordinal)
                || writes.Contains("fact('evidence-found'", StringComparison.Ordinal))
            {
                Assert.DoesNotContain("theme:public-facade", payload.Tags);
            }
        }

        foreach (var id in new[] { "discovery.someone-notices", "discovery.evidence-appears" })
        {
            Assert.Contains("branch:discovery", storylets[id].Tags, StringComparer.Ordinal);
            Assert.DoesNotContain(storylets[id].Tags, tag => tag.StartsWith("theme:", StringComparison.Ordinal));
            Assert.DoesNotContain("theme-ignited", storylets[id].Preconditions, StringComparison.Ordinal);
        }

        // And no facade act writes a discovery fact.
        foreach (var id in OwnActs)
        {
            var writes = string.Join(";", storylets[id].Effects);
            Assert.DoesNotContain("fact('noticed'", writes, StringComparison.Ordinal);
            Assert.DoesNotContain("fact('evidence-found'", writes, StringComparison.Ordinal);
            Assert.DoesNotContain("fact('discovered'", writes, StringComparison.Ordinal);
        }

        // The ENGINE half of the boundary: a facade act must not record the discovery arc's evidence milestone, which the
        // arc's own pattern defines as `evidence-found(husband, wife)` — something the husband found.
        var facadeRule = ThemeArc.RuleFor("public-facade");
        Assert.NotNull(facadeRule);
        Assert.Empty(facadeRule!.Milestones);
        Assert.Empty(ThemeArc.MilestoneEffects(storylets["publicfacade.under-cover"]));

        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the branch act has NO family, so it records no engine
        // milestone; the arc's `suspicion` milestone is recognized from the fact the act writes. The pattern is what proves
        // the branch still reaches the arc, without a theme slot.
        Assert.Empty(ThemeArc.MilestoneEffects(storylets["discovery.someone-notices"]));
        var recognizer = LoadArcRecognizer("arc.discovery");
        var suspicion = Assert.Single(recognizer.Milestones, milestone => milestone.Id == "suspicion");
        Assert.Contains("noticed", suspicion.FactPattern, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDistinctionCarriesTheLegacyDefinitionVerbatim()
    {
        var bundle = LoadTendencyBundle("tendency.public-facade");
        var text = bundle.ScenarioDistinction;

        // The legacy V4 definition's four claims, in the bundle an operator actually reads.
        Assert.Contains("unaware", text, StringComparison.Ordinal);
        Assert.Contains("nearby or within conversational range", text, StringComparison.Ordinal);
        Assert.Contains("adjacent space", text, StringComparison.Ordinal);
        Assert.Contains("concealed in plain sight", text, StringComparison.Ordinal);
        Assert.Contains("Exhibitionist behaviour", text, StringComparison.Ordinal);
        Assert.Contains("facade of normalcy", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// EROTIC-ARC PHASE 3 (2026-12-02): the concealed touch's two opposed registers are the SAME moment as the base act —
    /// the base's state makes all three eligible, and the one committed <c>facade-cover-touch</c> record closes all three,
    /// so a night plays one of them. `composed` reads her nerve (confidence + self-regard), `shaken` what it costs her
    /// (tension + guilt); the base reads her thrill.
    /// </summary>
    [Fact]
    public void TheConcealedTouchRegisters_AreTheSameMomentAsTheBase_AndOneShowingClosesThemAll()
    {
        var storylets = Storylets();
        var state = PublicFacadeState();

        string[] members =
        [
            "publicfacade.under-cover",
            "publicfacade.under-cover.composed",
            "publicfacade.under-cover.shaken",
        ];

        foreach (var id in members)
        {
            Assert.True(Evaluate(storylets[id].Preconditions, state), $"{id} must be legal at the same moment as the base");
        }

        // The registers write the SAME fact: the base's own one-shot guard is the registers' guard too.
        foreach (var id in members)
        {
            Assert.Contains(
                storylets[id].Effects,
                effect => effect.Contains("fact('facade-cover-touch'", StringComparison.Ordinal));
            Assert.Contains(
                "not exists(fact('facade-cover-touch', {a: wife, b: other}))",
                storylets[id].Preconditions,
                StringComparison.Ordinal);
        }

        state.AddFact("facade-cover-touch", FactArgs(("a", Becky), ("b", Dean), ("how", "her hand under the table")), clockMinute: 40);
        foreach (var id in members)
        {
            Assert.False(Evaluate(storylets[id].Preconditions, state), $"{id} must close once the touch is on the record");
        }

        // And the register is named in the contract, so the page shows WHY the hand was steady (or was not).
        Assert.Contains("The register is composed: ", string.Join(" ", storylets["publicfacade.under-cover.composed"].Contract.MustInclude), StringComparison.Ordinal);
        Assert.Contains("The register is shaken: ", string.Join(" ", storylets["publicfacade.under-cover.shaken"].Contract.MustInclude), StringComparison.Ordinal);
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static FakeCelState PublicFacadeState(decimal concealment = 30m)
    {
        var state = new FakeCelState();
        state.SetPresence(Becky, "living-room");
        state.SetPresence(Dean, "living-room");
        state.SetPresence(Ken, "living-room");
        // The Party's living room (privacy 20) is the shared room the table tableau happens in.
        state.SetLocationPrivacy(Becky, 20m);
        state.SetSession("scene.number", 0m);
        state.SetAgentDimension(Becky, "affect.thrill", 30m);
        state.SetAgentDimension(Becky, "disposition.exhibitionism", 40m);
        state.SetAgentDimension(Becky, "disposition.receptivity", 24m);
        state.SetAgentDimension(Becky, "need.novelty", 45m);
        state.SetAgentDimension(Becky, "affect.confidence", 50m);
        state.SetAgentDimension(Becky, "affect.guilt", 20m);
        state.SetAgentDimension(Becky, "need.attention", 50m);
        state.SetAgentDimension(Ken, "affect.tension", 15m);
        // The model's husband component: the unaware variant is the man whose attention is elsewhere.
        state.SetAgentDimension(Ken, "disposition.attentiveness", 20m);
        state.SetDyadDimension(Becky, Dean, "concealment", concealment);
        state.AddFact(
            "theme-ignited",
            FactArgs(("theme", "public-facade"), ("slot", "dominant"), ("class", "scene-transforming"), ("step", 1m)),
            clockMinute: 30);
        return state;
    }

    private static bool Evaluate(string precondition, FakeCelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Becky,
            ["other"] = Dean,
            ["husband"] = Ken,
        };
        return (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);
    }

    private static SortedDictionary<string, object> FactArgs(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    private static SortedDictionary<string, Storylet> Storylets()
    {
        var storylets = new SortedDictionary<string, Storylet>(StringComparer.Ordinal);
        foreach (var entry in LoadPack())
        {
            if (entry.Kind == CatalogKinds.Storylet && entry.Payload is Storylet payload)
            {
                storylets[entry.EntryId] = payload;
            }
        }

        return storylets;
    }

    private static SortedDictionary<string, FactType> FactTypes()
    {
        var facts = new SortedDictionary<string, FactType>(StringComparer.Ordinal);
        foreach (var entry in LoadPack())
        {
            if (entry.Kind == CatalogKinds.FactType && entry.Payload is FactType payload)
            {
                facts[entry.EntryId] = payload;
            }
        }

        return facts;
    }

    private static TendencyBundle LoadTendencyBundle(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "TendencyBundle", entryId + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<TendencyBundle>(payload);
    }

    private static DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer LoadArcRecognizer(string entryId)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ArcRecognizer", entryId + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer>(payload);
    }

    private static ScenarioSetup LoadScenarioSetup()
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", PartyScenarioId + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return Assert.IsType<ScenarioSetup>(payload);
    }

    private static IReadOnlyList<CatalogEntryPayload> LoadPack()
    {
        var packDir = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var entries = new List<CatalogEntryPayload>();
        foreach (var file in Directory.EnumerateFiles(packDir, "*.md", SearchOption.AllDirectories)
                     .Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            entries.Add(new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson, payload));
        }

        return entries;
    }
}
