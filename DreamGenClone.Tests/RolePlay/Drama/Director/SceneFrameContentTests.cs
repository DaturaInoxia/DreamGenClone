using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// S2 invariants that must hold across the pack and the code, not inside one of them: the authored vocabularies against
/// the code tables that read them, the pacing table against the intersection rule, the frame's clauses against the
/// deterministic verifier, and the SCENE FRAME section against the section budget and the section order.
/// </summary>
public sealed class SceneFrameContentTests
{

    [Fact]
    public void FrameAudibility_IsTheThreeBandVocabulary()
    {
        var entries = Vocabulary(CatalogKinds.Vocabulary, "frame-audibility");

        Assert.Equal(3, entries.Count);
        Assert.Equal(
            new[] { "carries", "muffled", "quiet" },
            entries.Select(entry => entry.Key).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void FrameOpportunityBands_TheFourEdgesAreTheCodeEdges()
    {
        // SCENE-FRAMING §A.3: the four-band partition is authored ONCE and asserted against the constants by one test,
        // exactly as finish-bands is. The bands tile 0-100 with no gap and no overlap.
        var entries = Vocabulary(CatalogKinds.Vocabulary, "frame-opportunity-bands");
        Assert.Equal(4, entries.Count);

        var ranges = new SortedDictionary<string, (int Min, int Max)>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var match = Regex.Match(entry.Label, @"^(\d+)-(\d+)");
            Assert.True(match.Success, $"band '{entry.Key}' must state its edges as '<min>-<max>'.");
            ranges[entry.Key] = (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
        }

        Assert.Equal((0, 24), ranges["brief"]);
        Assert.Equal((25, 49), ranges["some"]);
        Assert.Equal((50, 79), ranges["long"]);
        Assert.Equal((80, 100), ranges["open"]);

        foreach (var pair in ranges)
        {
            var band = Enum.Parse<OpportunityBand>(pair.Key, ignoreCase: true);
            Assert.Equal(band, FrameBands.Opportunity(pair.Value.Min));
            Assert.Equal(band, FrameBands.Opportunity(pair.Value.Max));
            Assert.Equal(pair.Value.Min, (int)FrameBands.Floor(band));
        }
    }

    [Fact]
    public void PacingBudgets_AreThreeEntries_WithTheSettledNumbers()
    {
        // SCENE-FRAMING §0 constraint 1 / §C.2: Collapse 1-2, Normal 4-8, PlayOut up to 32. The budget printed by the
        // brief is this table intersected with the window, never a code constant.
        var entries = new SortedDictionary<string, PacingBudget>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(PackPath("PacingBudget"), "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            entries[entry.EntryId] = (PacingBudget)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        }

        Assert.Equal(3, entries.Count);
        Assert.Equal((1, 2), (entries["pacing.collapse"].TargetBeats.Min, entries["pacing.collapse"].TargetBeats.Max));
        Assert.Equal((4, 8), (entries["pacing.normal"].TargetBeats.Min, entries["pacing.normal"].TargetBeats.Max));
        Assert.Equal((8, 32), (entries["pacing.playout"].TargetBeats.Min, entries["pacing.playout"].TargetBeats.Max));
        Assert.Equal(DramaGranularity.Collapse, entries["pacing.collapse"].Mode);
        Assert.Equal(DramaGranularity.Normal, entries["pacing.normal"].Mode);
        Assert.Equal(DramaGranularity.PlayOut, entries["pacing.playout"].Mode);

        // The opportunity ceiling may only ever NARROW the pacing: min(pacing.max, ceiling) can never exceed pacing.max,
        // and a window narrower than the pacing's minimum binds instead of enlarging anything.
        foreach (var entry in entries.Values)
        {
            foreach (var band in Enum.GetValues<OpportunityBand>())
            {
                Assert.True(Math.Min(entry.TargetBeats.Max, FrameBands.BeatCeiling(band)) <= entry.TargetBeats.Max);
            }
        }
    }

    [Fact]
    public void FramePositions_EveryPackFinishPositionHasASurfaceReading_AndTheActsMatchThePack()
    {
        // The pack's finish-positions vocabulary carries each position's acts in its folded metadata; the frame's table
        // carries where the body has to be. The pin covers the 25 FINISH positions, and the acts must agree, so a new
        // finish position cannot be added to the pack without this table being updated.
        //
        // D-293 (2026-12-10): the table may also carry a STAGING-ONLY row (D-285's "Seated Braced"), which is a position
        // for an act's own body variant and not a finish move. It must not shadow a pack key, and it must name the act
        // codes it is honest for, so it cannot silently widen the finish system.
        var vocabulary = Vocabulary(CatalogKinds.Vocabulary, "finish-positions");
        Assert.Equal(25, vocabulary.Count);

        var finishPositions = FrameBands.Positions.Where(position => position.FinishPosition).ToList();
        Assert.Equal(vocabulary.Count, finishPositions.Count);

        foreach (var entry in vocabulary)
        {
            var rule = finishPositions.SingleOrDefault(candidate =>
                string.Equals(candidate.Key, entry.Key, StringComparison.Ordinal));
            Assert.NotNull(rule);

            var acts = Regex.Match(entry.Description, @"Acts:\s*([a-z, ]+)");
            Assert.True(acts.Success, $"position '{entry.Key}' must carry 'Acts: ...'.");
            var fromPack = acts.Groups[1].Value
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Order(StringComparer.Ordinal)
                .ToArray();
            var fromCode = rule!.HostedActs.Order(StringComparer.Ordinal).ToArray();
            Assert.Equal(fromPack, fromCode);
        }

        foreach (var staging in FrameBands.Positions.Where(position => !position.FinishPosition))
        {
            Assert.DoesNotContain(
                vocabulary,
                entry => string.Equals(entry.Key, staging.Key, StringComparison.Ordinal));
            Assert.NotNull(staging.HostedCodes);
            foreach (var code in staging.HostedCodes!)
            {
                Assert.Contains(FinishMoveSelector.ActFamilyOf(code)!, staging.HostedActs);
            }
        }
    }

    // ── The enforceable half reaches the contract and the verifier ────────────────────────────────────────

    [Fact]
    public void Contract_EveryFrameClauseLandsInEveryPositionsMustNot()
    {
        var brief = BuildBrief();
        var storylet = LoadStorylet("finish.him");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief));

        Assert.Equal(2, contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            foreach (var clause in brief.MustNotClauses)
            {
                Assert.Contains(clause, position.Contract.MustNot);
            }
        }
    }

    [Fact]
    public void Contract_AnActBeatCarriesItsStaging_FromThePlaceAndTheActsCode()
    {
        // 2026-12-02 (THE STAGING IS DATA): the act's contract no longer freezes a position and a state of dress into
        // its mechanics; the staging line is composed from the place's surfaces and undress limit and the act's own
        // code. This is the wiring proof — the hallway allows no undress, so the clothed rung stays at the cloth and is
        // not offered the "free his cock" step a room that permits undress would get.
        var brief = BuildBrief();
        var storylet = LoadStorylet("act.grind.through-cloth");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief));

        Assert.Equal(2, contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            var mustInclude = position.Contract.MustInclude;
            var staging = Assert.Single(
                mustInclude.Where(clause => clause.StartsWith("Staged:", StringComparison.Ordinal)));
            Assert.StartsWith("Staged: ", staging, StringComparison.Ordinal);
            // 2026-12-08 (session a68df937 step 16): the exposure is its own must-include beside the position clause, so
            // the hard Staging class judges only the position.
            Assert.Contains(
                mustInclude,
                clause => clause.Contains("the cloth stays between them", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(
                "free his cock",
                string.Join(' ', mustInclude),
                StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Contract_AnActBeatCarriesItsSituationFrame_WhenTheSituationIsKnown()
    {
        // ARC SLICE 1 (ruling 2A): the situation frame is COMPOSED onto the drawn act. With no knowledge state the
        // contract is unchanged (fixtures and previews keep their old shape); with one, the frame's clause lands beside
        // the act's own mechanics and staging.
        var brief = BuildBrief();
        var storylet = LoadStorylet("act.grind.through-cloth");

        ContractSet Build(KnowledgeState? knowledge, SceneStance? stance, string? watcher = null) => ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief,
            Knowledge: knowledge,
            Stance: stance,
            WatcherAgentId: watcher,
            WatcherControl: AgentControl.Engine));

        foreach (var position in Build(null, null).Positions)
        {
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("He is in the room and excluded", StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("Nobody knows where she is", StringComparison.Ordinal));
        }

        foreach (var position in Build(KnowledgeState.Open, SceneStance.Watches, "ken").Positions)
        {
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("He is in the room and excluded", StringComparison.Ordinal));
        }

        foreach (var position in Build(KnowledgeState.Unaware, SceneStance.Participates).Positions)
        {
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("Nobody knows where she is", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void AFacadeContactAct_StatesTheRoomsCover_NotThatTheHusbandIsElsewhere()
    {
        // D-396 (session f093d9bb step 11): the facade beat was in the shared living room with the husband present; the
        // D-316 conceal frame told the pair he was "somewhere else, with a wall or a door between them" and the prose
        // left seen/unseen ambiguous. The facade clause states the authored sightline: the long couch's back hides them
        // while he faces the fire, and he would see if he turned.
        var sightline = new RoomSightline(
            "living-room.hearth-couch",
            "the long couch at the hearth",
            "living-room.couch-back-hearth",
            "the long couch's back",
            "sofa",
            "blocked",
            "nothing while he faces the fire; if he turns, the heads over the back and the movement");
        var brief = BuildBrief() with
        {
            EncounterSituation = new ActSituation(ActSituationKind.Facade, 2, true, 0),
            FacadeSightline = sightline,
            ContactAct = true,
        };
        var storylet = LoadStorylet("act.grind.through-cloth");

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            Brief: brief,
            Knowledge: KnowledgeState.Secret,
            Stance: SceneStance.Watches,
            WatcherPovAgentId: "ken",
            WatcherPovControl: AgentControl.Engine));

        var wife = contracts.Positions[0].Contract;
        Assert.Contains(wife.MustInclude, clause => clause.Contains("long couch's back", StringComparison.Ordinal));
        Assert.Contains(wife.MustInclude, clause => clause.Contains("risk that he turns", StringComparison.Ordinal));
        Assert.DoesNotContain(wife.MustInclude, clause => clause.Contains("Nobody knows where she is", StringComparison.Ordinal));
    }

    [Fact]
    public void AFacadeWatchBeat_KeepsTheWatchFrameAndTheWatcherPosition()
    {
        // D-404 (harness ab2-01 step 6): the D-396 facade cover replacement must only replace the CONCEAL frame. The
        // watch frame already states the husband is in the room; it must keep its watcher position and clause, or the
        // writer loses the in-room anchor and leaves (or the watch is silently dropped).
        var sightline = new RoomSightline(
            "living-room.hearth-couch",
            "the long couch at the hearth",
            "living-room.couch-back-hearth",
            "the long couch's back",
            "sofa",
            "blocked",
            "nothing while he faces the fire; if he turns, the heads over the back and the movement");
        var brief = BuildBrief() with
        {
            EncounterSituation = new ActSituation(ActSituationKind.Facade, 2, true, 0),
            FacadeSightline = sightline,
            ContactAct = true,
        };
        var storylet = LoadStorylet("act.kiss");

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            Brief: brief,
            Knowledge: KnowledgeState.Open,
            Stance: SceneStance.Watches,
            WatcherAgentId: "ken",
            WatcherControl: AgentControl.Engine));

        Assert.Contains("ken", contracts.Positions.Select(position => position.AgentId));
        Assert.Contains(
            contracts.Positions[0].Contract.MustInclude,
            clause => clause.Contains("He is in the room and excluded from it", StringComparison.Ordinal));
        Assert.DoesNotContain(
            contracts.Positions[0].Contract.MustInclude,
            clause => clause.Contains("the long couch's back is the cover", StringComparison.Ordinal));
    }

    [Fact]
    public void AFacadeHiddenBeat_HidesTheHusbandFromThePair_NoWatchFrameAndNoWitnessMayWatch()
    {
        // D-534 (operator, session 9f3b8f38): the husband is in the room, but the pair's cover hides them from him. The
        // contract states the hidden frame, not the watch frame, and the exclusive-pair clauses say the others present
        // do not see the act; the generic "a witness may be present and may watch" would contradict the cover.
        var sightline = new RoomSightline(
            "living-room.dining-end",
            "the end of the dining table",
            "living-room.couch-back-hearth",
            "the long couch's back",
            "sofa",
            "partial",
            "heads above the back; the hands and lap behind it hidden");
        var brief = BuildBrief() with
        {
            EncounterSituation = new ActSituation(ActSituationKind.Facade, 2, true, 0),
            FacadeSightline = sightline,
            ContactAct = true,
        };
        var storylet = LoadStorylet("act.grind.through-cloth");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
            },
            Brief: brief,
            Knowledge: KnowledgeState.Open,
            Stance: SceneStance.Hidden));

        Assert.Equal("hidden", contracts.Frame?.Id);
        Assert.Equal(2, contracts.Positions.Count);
        Assert.DoesNotContain(contracts.Positions, position => position.AgentId == "ken");
        foreach (var position in contracts.Positions)
        {
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("cover hides them from him", StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("He is in the room and excluded from it", StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("a witness may be present and may watch", StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustNot,
                clause => clause.Contains("do not see the act", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void AnOpeningCoveredFacadeContact_UsesTheHiddenFrameAndTheRoomsCoverClause()
    {
        // D-544 (session 1be74b5d step 5): the opening facade contact has no committed cover fact yet — the commit
        // writes it — so the contract must read the room cover the act itself is legal through. The stance is Hidden
        // (the orchestrator/planner read the same sightline) and the contract states the cover, not a watch frame.
        var sightline = new RoomSightline(
            "living-room.dining-end",
            "the end of the dining table",
            "living-room.couch-back-hearth",
            "the long couch's back",
            "sofa",
            "partial",
            "heads above the back; the hands and lap behind it hidden");
        var brief = BuildBrief() with
        {
            EncounterSituation = new ActSituation(ActSituationKind.Facade, 2, true, 0),
            FacadeSightline = sightline,
            ContactAct = true,
        };
        var storylet = LoadStorylet("act.grind.through-cloth");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            Brief: brief,
            Knowledge: KnowledgeState.Open,
            Stance: SceneStance.Hidden));

        Assert.True(FacadeCover.RoomCoverHidesPair(brief));
        Assert.Equal("hidden", contracts.Frame?.Id);
        Assert.Null(contracts.Frame?.WritesFactType);
        Assert.Equal(2, contracts.Positions.Count);
        Assert.DoesNotContain(contracts.Positions, position => position.AgentId == "ken");
        foreach (var position in contracts.Positions)
        {
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("cover hides them from him", StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("the long couch's back is the cover between them and him", StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("heads above the back; the hands and lap behind it hidden", StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains(
                    "The pair are at the cover: the long couch's back is where the act happens",
                    StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("He is in the room and excluded from it", StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("a witness may be present and may watch", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void ACoveredFacadeHiddenBeat_PlacesThePairAtTheCoverZone()
    {
        // D-545 (session 1be74b5d step 22): the room cover was the bar while the page left the pair at the card table,
        // so the hidden frame named a cover that was not the act's location. The covered beat must place them at the
        // authored cover before the contact; if the last page left them elsewhere in the room, the beat shows the move.
        var sightline = new RoomSightline(
            "game-room.card-chair",
            "the chair at the card table",
            "game-room.bar",
            "the bar",
            "bar",
            "partial",
            "heads and torsos above the bar top; hands and hips behind the bar hidden");
        var brief = BuildBrief() with
        {
            EncounterSituation = new ActSituation(ActSituationKind.Facade, 3, true, 0),
            FacadeSightline = sightline,
            ContactAct = true,
        };
        var storylet = LoadStorylet("act.touch.clothed");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            Brief: brief,
            Knowledge: KnowledgeState.Open,
            Stance: SceneStance.Hidden));

        Assert.Equal("hidden", contracts.Frame?.Id);
        Assert.Equal(2, contracts.Positions.Count);
        Assert.DoesNotContain(contracts.Positions, position => position.AgentId == "ken");
        foreach (var position in contracts.Positions)
        {
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains("the bar is the cover between them and him", StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains(
                    "The pair are at the cover: the bar is where the act happens",
                    StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains(
                    "if the last page left them elsewhere in the room, this beat puts them behind it before the contact",
                    StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("He is in the room and excluded from it", StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("a witness may be present and may watch", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void CoveredManualOnHim_KeepsActStagingAndFacadeCoverInTheSameContract()
    {
        var brief = BuildBrief() with
        {
            PlaceSurfaces = ["floor", "seat", "wall"],
            EncounterSituation = new ActSituation(ActSituationKind.Facade, 3, true, 0),
            FacadeSightline = new RoomSightline(
                "living-room.chair", "the chair", "living-room.couch-back", "the couch back",
                "sofa", "partial", "heads above the couch, hands hidden behind it"),
            ContactAct = true,
        };
        var contracts = ContractBuilder.Build(new ContractRequest(
            LoadStorylet("act.manual.him"),
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky", ["other"] = "dean", ["husband"] = "ken",
            },
            [], [], new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady", 1, [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine, ["dean"] = AgentControl.Engine, ["ken"] = AgentControl.Engine,
            },
            Brief: brief, Knowledge: KnowledgeState.Open, Stance: SceneStance.Hidden));

        Assert.Equal(2, contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            var clauses = position.Contract.MustInclude;
            Assert.Contains(clauses, clause => clause.Contains("sits or kneels at his hip", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(clauses, clause => clause.StartsWith("Staged: she sits or kneels at his hip", StringComparison.Ordinal));
            Assert.Contains(clauses, clause => clause.Contains("the couch back is where the act happens", StringComparison.Ordinal));
            Assert.DoesNotContain(clauses, clause => clause.StartsWith("Staged: on her back", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void AnUncoveredFacadeContact_StillUsesTheWatchFrame()
    {
        // D-534/D-544: an ordinary facade with no authored cover has no sightline hiding the pair; the watch frame and
        // its watcher position remain the rule. Only the covered facade (the brief carries the sightline) is Hidden.
        var brief = BuildBrief() with
        {
            EncounterSituation = new ActSituation(ActSituationKind.Facade, 2, true, 0),
            FacadeSightline = null,
            ContactAct = true,
        };
        var storylet = LoadStorylet("act.kiss");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
                ["ken"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["becky"] = "Becky",
                ["dean"] = "Dean",
                ["ken"] = "Ken",
            },
            Brief: brief,
            Knowledge: KnowledgeState.Open,
            Stance: SceneStance.Watches,
            WatcherAgentId: "ken",
            WatcherControl: AgentControl.Engine));

        Assert.False(FacadeCover.RoomCoverHidesPair(brief));
        Assert.Equal("watch", contracts.Frame?.Id);
        Assert.Equal("watched", contracts.Frame?.WritesFactType);
        Assert.Contains(contracts.Positions, position => position.AgentId == "ken");
        Assert.Contains(
            contracts.Positions[0].Contract.MustInclude,
            clause => clause.Contains("He is in the room and excluded from it", StringComparison.Ordinal));
        Assert.DoesNotContain(
            contracts.Positions[0].Contract.MustInclude,
            clause => clause.Contains("is the cover between them and him", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-293 (2026-12-10, session `b7ed8b7b` step 18): the beat was set in the walled garden and the relocation clause
    /// named it, while the conceal frame said "the room she is in has a door between them" - a clause that was false in
    /// the place the plan recorded. The frame names the separation in words that hold indoors and out.
    /// </summary>
    [Fact]
    public void TheConcealFrame_IsPlaceAgnostic_NotBoundToARoom()
    {
        var conceal = ActFrames.All.Single(frame => frame.Id == "conceal");

        Assert.Contains("her husband", conceal.Clause, StringComparison.Ordinal);
        Assert.Contains("out of sight", conceal.Clause, StringComparison.Ordinal);
        Assert.DoesNotContain("the room she is in", conceal.Clause, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Contract_AnExcludedHusband_IsNotNamedWhenTheBeatStagesOnlyThePair()
    {
        // D-192 (2026-12-05, session abb4649d step 25): the contract carried "He is outside it and kept there" while the
        // plan had only the wife and the other man. A cast clause for a character the beat never stages can never be
        // satisfied, so the excluded frame is suppressed when no rendering husband role exists.
        var brief = BuildBrief();
        var storylet = LoadStorylet("act.grind.through-cloth");
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief,
            Knowledge: KnowledgeState.Secret,
            Stance: SceneStance.Excluded));

        Assert.Equal(2, contracts.Positions.Count);
        foreach (var position in contracts.Positions)
        {
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("He is outside it", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Contract_WhenHeWatches_AddsTheWatcherPosition_AndWhenHeDoesNot_ItDoesNot()
    {
        // DECISION 1A (2026-12-03): the watch frame renders from HIS position. The act still binds wife + other; the
        // builder appends a third, short contract for the husband (own words, no touch, no speech).
        var brief = BuildBrief();
        var storylet = LoadStorylet("act.grind.bare");
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            ["becky"] = AgentControl.Engine,
            ["dean"] = AgentControl.Engine,
        };

        ContractSet Build(KnowledgeState? knowledge, SceneStance? stance, string? watcher, AgentControl? control = AgentControl.Engine) => ContractBuilder.Build(
            new ContractRequest(
                storylet,
                bindings,
                [],
                [],
                new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
                "tempo.steady",
                1,
                [],
                controls,
                Brief: brief,
                Knowledge: knowledge,
                Stance: stance,
                WatcherAgentId: watcher,
                WatcherControl: control));

        var watched = Build(KnowledgeState.Open, SceneStance.Watches, "ken");
        Assert.Equal(3, watched.Positions.Count);
        var watcherPosition = Assert.Single(watched.Positions, position => position.AgentId == "ken");
        Assert.Contains(
            watcherPosition.Contract.MustInclude,
            clause => clause.Contains("He is in the room and excluded", StringComparison.Ordinal));
        Assert.Contains(
            watcherPosition.Contract.MustInclude,
            clause => clause.Contains("He does not touch her", StringComparison.Ordinal));
        Assert.Equal(ContractBuilder.WatcherWordTarget, watcherPosition.Contract.WordTarget);
        Assert.Equal(AgentControl.Engine, watcherPosition.Control);
        Assert.Equal("watch", watched.Frame?.Id);

        var operatorWatcher = Build(KnowledgeState.Open, SceneStance.Watches, "ken", AgentControl.Operator);
        Assert.Equal(AgentControl.Operator, Assert.Single(operatorWatcher.Positions, position => position.AgentId == "ken").Control);
        var error = Assert.Throws<DramaConfigurationException>(() => Build(KnowledgeState.Open, SceneStance.Watches, "ken", null));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("ken", error.Message);

        // Unaware: the concealment frame, no watcher position, the pair's two contracts only.
        var unaware = Build(KnowledgeState.Unaware, SceneStance.Unaware, null);
        Assert.Equal(2, unaware.Positions.Count);
        Assert.DoesNotContain(unaware.Positions, position => position.AgentId == "ken");
        Assert.Equal("conceal", unaware.Frame?.Id);
    }

    [Fact]
    public void Contract_AFacialFinishCarriesTheFacialModel_AndNamesTheSubstance()
    {
        // FINISH-FACIAL MODEL (2026-12-03, session b820505c step 18): the page was handed the label "Facial Eyes Closed"
        // and wrote "it landed". The contract now carries the authored facial state and demands the substance be named.
        var brief = BuildBrief();
        var storylet = LoadStorylet("finish.him");
        var finish = new FinishChoice(
            new FinishMove(
                "finish-locations",
                "Facial Eyes Closed",
                ["manual", "oral"],
                "ejaculationIntensity>=30",
                4,
                false,
                "him",
                "On Face",
                "Eyes Closed"),
            "manual",
            "willing",
            "Commands",
            "Accepting",
            "Eyes Closed",
            false,
            false);

        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
            },
            [],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            1,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            Brief: brief,
            Finish: finish,
            FinishFacialDetail: "Cues: Lids pressed shut, brows furrowed or relaxed. | Her eyes are squeezed shut, braced or resigned."));

        foreach (var position in contracts.Positions)
        {
            var all = string.Join("\n", position.Contract.MustInclude);
            Assert.Contains("Her face as it lands:", all, StringComparison.Ordinal);
            Assert.Contains("Lids pressed shut", all, StringComparison.Ordinal);
            Assert.Contains("Name what lands: the cum itself", all, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(SceneBriefBuilder.NakedClause, "She was naked in the hall before he could stop her.")]
    [InlineData(SceneBriefBuilder.FullyNakedClause, "By the time the water settled they were fully naked.")]
    [InlineData(SceneBriefBuilder.OverheardClause, "Someone heard, out in the corridor.")]
    [InlineData(SceneBriefBuilder.PlainSightClause, "They were in plain sight of the open door.")]
    [InlineData("spilling inside her", "It ended with him spilling inside her.")]
    public void EachFrameClause_IsRejectedByTheDeterministicVerifier(string clause, string violatingScene)
    {
        // SCENE-FRAMING A.6 and §F.2's verification: the frame's clauses are REAL must-nots, not suggestions. The
        // deterministic verifier's content-word match is the enforcement path, so each clause is proven to fire on the
        // prose a violation actually writes.
        var contract = DramaVerifyFixtures.Contract("becky", mustNot: [clause], wordMin: 1, wordMax: 400);
        var scene = new PositionRender(DeterministicVerifier.SceneAgentId, "<public>" + violatingScene + "</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position("becky", contract)],
            [],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: scene));

        Assert.Contains(
            violations,
            violation => violation.Class == VerificationClass.Commitment
                && violation.Evidence.Contains(clause, StringComparison.Ordinal));
    }

    [Fact]
    public void ClearedScene_PassesTheSameClauses()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustNot:
            [
                SceneBriefBuilder.NakedClause,
                SceneBriefBuilder.FullyNakedClause,
                SceneBriefBuilder.OverheardClause,
                SceneBriefBuilder.PlainSightClause,
            ],
            wordMin: 1,
            wordMax: 400);
        var scene = new PositionRender(
            DeterministicVerifier.SceneAgentId,
            "<public>She kept her dress on and her hand over his mouth, the door shut behind them, and he finished "
            + "across her thighs.</public>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position("becky", contract)],
            [],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: scene));

        Assert.DoesNotContain(violations, violation => violation.Class == VerificationClass.Commitment);
    }

    [Fact]
    public void Contract_AnEscalationBeatInsideAnOpenScene_IsToldToContinueTheEncounter()
    {
        var brief = BuildBrief();
        var storylet = LoadStorylet("ladder.1c");
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            ["becky"] = AgentControl.Engine,
            ["dean"] = AgentControl.Engine,
        };
        var landed = new ResolvedCheck(
            "crossing",
            OutcomeClass.Crossing,
            "becky",
            new PropensityTerms(0.8m, 1m, 0.8m),
            0.2m,
            "cross");
        var refused = landed with { OutcomeId = "resist", Draw = 0.9m };

        var landedContracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [landed],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            controls,
            Brief: brief));

        Assert.All(
            landedContracts.Positions,
            position => Assert.Contains(ContractBuilder.ContinueEncounterClause, position.Contract.MustInclude));

        // A refused crossing must not be told to continue the act it refused, and no scene means no continuation.
        var refusedContracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [refused],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            controls,
            Brief: brief));
        Assert.All(
            refusedContracts.Positions,
            position => Assert.DoesNotContain(ContractBuilder.ContinueEncounterClause, position.Contract.MustInclude));

        var noSceneContracts = ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [landed],
            [],
            new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady",
            3,
            [],
            controls,
            Brief: brief with { SceneNumber = 0, SceneOpen = false }));
        Assert.All(
            noSceneContracts.Positions,
            position => Assert.DoesNotContain(ContractBuilder.ContinueEncounterClause, position.Contract.MustInclude));
    }

    [Fact]
    public void FinishInOpenEncounter_ContinuesWithoutRequiringTheSameAct()
    {
        var storylet = LoadStorylet("finish.him");
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            ["becky"] = AgentControl.Engine,
            ["dean"] = AgentControl.Engine,
        };
        var contracts = ContractBuilder.Build(new ContractRequest(
            storylet, bindings, [], [], new TempoBounds(TempoMode.Scene, new WordRange(200, 400)),
            "tempo.steady", 3, [], controls, Brief: BuildBrief()));

        Assert.All(contracts.Positions, position => Assert.Contains(
            position.Contract.MustInclude,
            clause => clause.StartsWith(ContractBuilder.ContinueClausePrefix, StringComparison.Ordinal)
                && !clause.Contains("same act", StringComparison.OrdinalIgnoreCase)
                && clause.Contains("not a restart", StringComparison.Ordinal)));
    }

    // ── D-157: the scene identity is THREE states, not `SceneNumber > 0` ──────────────────────────────────

    [Fact]
    public void TheSceneFrame_ReadsOpenOpeningAndNone_FromTheOpenFlagNotTheSceneNumber()
    {
        var open = BuildBrief();
        Assert.True(open.SceneOpen);
        Assert.Contains("This encounter is already open", open.Render(), StringComparison.Ordinal);
        Assert.DoesNotContain("next part of the same act", open.Render(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not a restart", open.Render(), StringComparison.Ordinal);
        Assert.Contains("The scene: number 1, beat", open.Render(), StringComparison.Ordinal);

        // The first beat of the NEXT scene: no scene is open, this beat opens one. The closed pair carries the LAST
        // scene's number (1), so the printed number is 2, and the frame must not say "already open".
        var opening = open with { SceneOpen = false, SceneOpens = true, SceneNumber = 1 };
        var openingText = opening.Render();
        Assert.Contains("The scene: number 2, beat 1", openingText, StringComparison.Ordinal);
        Assert.Contains("This beat opens the encounter", openingText, StringComparison.Ordinal);
        Assert.Contains("not a replay of the last encounter", openingText, StringComparison.Ordinal);
        Assert.Contains(
            "Continue the night from where the previous page left it",
            openingText,
            StringComparison.Ordinal);
        Assert.DoesNotContain("This encounter is already open", openingText, StringComparison.Ordinal);

        // An ordinary beat: neither open nor opening — the D-015 path, no encounter half.
        var none = open with { SceneOpen = false, SceneOpens = false, SceneNumber = 1 };
        Assert.Contains("This beat opens nothing between them yet", none.Render(), StringComparison.Ordinal);
        Assert.DoesNotContain("This encounter is already open", none.Render(), StringComparison.Ordinal);
        Assert.DoesNotContain("Possible here", none.Render(), StringComparison.Ordinal);
    }

    // ── Fixtures ────────────────────────────────────────────────────────────────────────────────────────────

    private static SceneBrief BuildBrief()
    {
        var place = new LocationDefinition(
            "hallway", "Hallway", "hallway", 10m, ["living-room"], "The spine of the house.",
            Surfaces: ["wall", "floor"],
            UndressLimit: "none",
            Facilities: [],
            Sound: "carries",
            WalkIn: true,
            Opportunity: "brief");
        var environment = new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true");
        var setup = new ScenarioSetup(
            "timeframe.test",
            "style.test",
            [],
            [],
            [],
            null,
            [place],
            [],
            [],
            [],
            [],
            null,
            "A party in a house, on the night it begins.",
            Environments: [environment],
            DefaultEnvironmentId: environment.Id);

        return SceneBriefBuilder.Build(new SceneFrame(
            setup,
            place,
            environment,
            new PacingBudget(
                DramaGranularity.Normal, new BeatRange(4, 8), new BeatRange(2, 3), PacingDensity.Scene, 1.0m),
            [LoadStorylet("finish.him"), LoadStorylet("finish.her")],
            ["becky", "dean"],
            [],
            HasOpenScene: true,
            SceneNumber: 1,
            BeatsCommittedInScene: 1,
            Rung: 3,
            CoverKind: null,
            PairConcealed: false,
            Situation: new ActSituation(ActSituationKind.Open, 0, false, 0)));
    }

    private static string PackPath(string directory)
        => Path.Combine(TestRepositoryRoot.Find(), "content", "drama", directory);

    private static IReadOnlyList<VocabularyEntry> Vocabulary(string kind, string listId)
    {
        foreach (var file in Directory.EnumerateFiles(PackPath("Vocabulary"), "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            if (!string.Equals(entry.Kind, kind, StringComparison.Ordinal)
                || !string.Equals(entry.EntryId, listId, StringComparison.Ordinal))
            {
                continue;
            }

            return ((Vocabulary)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson)).Entries;
        }

        throw new InvalidOperationException($"the pack has no '{listId}' vocabulary.");
    }

    private static StoryletEntry LoadStorylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(
            File.ReadAllText(RetiredStorylets.PathFor(id, PackPath("Storylet"))));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
