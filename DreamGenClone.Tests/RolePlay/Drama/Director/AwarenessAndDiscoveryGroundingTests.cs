using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-592 (2026-12-27): plan-time observation grounding, verified discovery-linked acceptance,
/// display-miss observation suppression, and deterministic husband awareness gains.
/// </summary>
public sealed class AwarenessAndDiscoveryGroundingTests
{
    private const string Husband = "ken";
    private const string Wife = "becky";
    private const string Other1 = "dean";
    private const string Other2 = "sam";

    [Fact]
    public void GenericNoticed_DoesNotBlockDiscoverySomeoneNotices_AndDoesNotRaiseAcceptance()
    {
        var genericNoticed = new Fact(
            "f:prose-noticed",
            "noticed",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Husband, ["b"] = Wife },
            FactProvenance.Prose,
            FactChannels.Public,
            true,
            100,
            10,
            false,
            null,
            "There's a mark on your cuff");
        var observed = ObservedFact("f:obs:1", Other1, "saw", "f:courted:1", "courted", stepIndex: 11);
        var state = BuildState([genericNoticed, observed]);

        var view = DramaFixtures.View(state);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["husband"] = Husband, ["wife"] = Wife };

        foreach (var id in new[] { "discovery.someone-notices", "discovery.someone-notices.suspicious", "discovery.someone-notices.wounded" })
        {
            var storylet = LoadStorylet(id);
            Assert.True(
                Assert.IsType<bool>(CelEvaluator.Evaluate(CelParser.Parse(storylet.Preconditions), view, bindings)),
                $"{id} must remain eligible after a generic prose noticed fact");
        }

        Assert.Equal(0m, HusbandAcceptance.EvidenceRung([genericNoticed, observed], Husband, Wife));
    }

    [Fact]
    public void DiscoveryLinkedNoticed_WithVerifiedObservationId_RaisesAcceptanceAndBlocksRepetition()
    {
        var observed = ObservedFact("f:obs:1", Other1, "saw", "f:courted:1", "courted", stepIndex: 5);
        var linkedNotice = new Fact(
            "f:disc-noticed",
            "noticed",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Husband,
                ["b"] = Wife,
                ["source"] = DiscoveryGround.DiscoverySourceValue,
                ["observationId"] = "f:obs:1",
                ["other"] = Other1,
            },
            StateCommitter.Provenance,
            FactChannels.Public,
            true,
            110,
            6,
            false,
            null,
            null);

        var validIds = HusbandAcceptance.ObservationIdsFor([observed], Husband, Wife);
        Assert.Equal(HusbandAcceptance.Suspects, HusbandAcceptance.EvidenceRung([linkedNotice], Husband, Wife, validIds));

        // Forged or unverified observationId does not count.
        var unverifiedNotice = linkedNotice with
        {
            Args = new SortedDictionary<string, object>(linkedNotice.Args, StringComparer.Ordinal)
            {
                ["observationId"] = "f:obs:missing",
            },
        };
        Assert.Equal(0m, HusbandAcceptance.EvidenceRung([unverifiedNotice], Husband, Wife, validIds));

        // Once discovery-linked noticed is in state, discovery.someone-notices* repetition guard blocks re-firing.
        var state = BuildState([observed, linkedNotice]);
        var view = DramaFixtures.View(state);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["husband"] = Husband, ["wife"] = Wife };
        Assert.False(Assert.IsType<bool>(CelEvaluator.Evaluate(
            CelParser.Parse(LoadStorylet("discovery.someone-notices").Preconditions), view, bindings)));
    }

    [Fact]
    public void ProseSuspected_DoesNotRaiseAcceptance_WhileEngineAffairSuspicionDoes()
    {
        var proseSuspected = new Fact(
            "f:prose-susp",
            "suspected",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Husband, ["b"] = Wife, ["how"] = "excuse" },
            FactProvenance.Prose,
            FactChannels.Public,
            true,
            100,
            10,
            false,
            null,
            "He wondered where she had been");
        var engineSuspected = proseSuspected with { FactId = "f:eng-susp", Provenance = StateCommitter.Provenance };

        Assert.Equal(0m, HusbandAcceptance.EvidenceRung([proseSuspected], Husband, Wife));
        Assert.Equal(HusbandAcceptance.Suspects, HusbandAcceptance.EvidenceRung([engineSuspected], Husband, Wife));
    }

    [Fact]
    public void DiscoveryGround_SelectsMostRecentObservation_FailsFastWhenMissing_AndGroundsContract()
    {
        var older = ObservedFact("f:obs:1", Other1, "saw", "f:c:1", "courted", stepIndex: 4);
        var newer = ObservedFact("f:obs:2", Other2, "heard", "f:c:2", "intimacy-step", stepIndex: 7);
        var entry = new StoryletEntry("discovery.someone-notices", 1, LoadStorylet("discovery.someone-notices"));
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["husband"] = Husband, ["wife"] = Wife };
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [Husband] = "Ken",
            [Wife] = "Becky",
            [Other1] = "Dean",
            [Other2] = "Sam",
        };

        var ground = DiscoveryGround.Resolve(entry, bindings, BuildState([older, newer]), names);
        Assert.NotNull(ground);
        Assert.Equal("f:obs:2", ground!.ObservationFactId);
        Assert.Equal(Other2, ground.OtherAgentId);
        Assert.Equal("Sam", ground.OtherDisplayName);
        Assert.Equal("heard", ground.How);

        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            [Husband] = AgentControl.Engine,
            [Wife] = AgentControl.Engine,
        };
        var built = ContractBuilder.Build(new ContractRequest(
            entry,
            bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            controls,
            names,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
            DiscoveryGround: ground));

        Assert.Contains(built.Positions[0].Contract.MustInclude, c => c.Contains("Sam", StringComparison.Ordinal) && c.Contains("heard", StringComparison.Ordinal));
        Assert.Contains(built.Positions[0].Contract.MustNot, c => c.Contains("unrelated sign or a different man", StringComparison.Ordinal));

        var missingError = Assert.Throws<DramaConfigurationException>(
            () => DiscoveryGround.Resolve(entry, bindings, BuildState([]), names));
        Assert.Equal("DRAMA-CFG-002", missingError.Code);
    }

    [Fact]
    public void DisplayWitnessMiss_SuppressesObservedInteraction_EvenWithClearSightline()
    {
        var place = ClearSightlineRoom();
        var locations = LocationMap.From([place]);
        var state = BuildState([]);
        var working = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [Husband] = place.Id,
            [Wife] = place.Id,
            [Other1] = place.Id,
        };
        var courted = new Fact(
            "f:courted:1",
            "courted",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Other1, ["b"] = Wife },
            StateCommitter.Provenance,
            FactChannels.Public,
            true,
            100,
            3,
            false,
            null,
            null);
        var miss = new DisplayWitnessDecision(
            Husband, Wife, Other1, "display.reach-up", "auto", 0.5m,
            DisplayWitness.PerceptionMiss, DisplayWitness.KnowledgeMiss, DisplayWitness.Misses,
            "perception", 0.5m, 0.5m, 0m, AgentControl.Engine, [], [], [], null);
        var plan = new StepPlan(
            "s:3", 3, 95, 100, "display.reach-up", 1, place.Id, [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["husband"] = Husband, ["wife"] = Wife, ["other"] = Other1 },
            [], [], 1, "tempo.steady", [], DisplayWitness: miss);
        var storylet = LoadStorylet("om.public-banter");

        var written = DiscoveryObservation.Apply(
            state, [courted], plan, storylet, locations, working, ConcealmentState.InForce(state, 3), () => "f:obs:new");
        Assert.Empty(written);
    }

    [Fact]
    public void AwarenessPass_RaisesAttentivenessAndPerceptiveness_Deduplicates_Caps_AndRejectsNonQualifying()
    {
        var policy = DramaFixtures.AwarenessPolicy();
        var state = BuildState([], attentiveness: 68m, perceptiveness: 55m);
        var plan = MinimalPlan("social.chat", stepIndex: 10);

        // Single generic noticed -> +5 att, +2 perc.
        var noticed = PublicFact("f:1", "noticed", Husband, Wife, evidence: "mark on her cuff");
        var single = AwarenessPass.Apply(state, [noticed], plan, policy);
        Assert.NotNull(single);
        Assert.Equal(5m, single!.AttentivenessDelta);
        Assert.Equal(2m, single.PerceptivenessDelta);

        // Duplicate extraction of same sign in one step -> still +5 / +2, not +10 / +4.
        var dup = PublicFact("f:2", "noticed", Husband, Wife, evidence: "  MARK ON HER CUFF ");
        var deduped = AwarenessPass.Apply(state, [noticed, dup], plan, policy);
        Assert.NotNull(deduped);
        Assert.Equal(1, deduped!.NoticedCount);
        Assert.Equal(5m, deduped.AttentivenessDelta);
        Assert.Equal(2m, deduped.PerceptivenessDelta);

        // Distinct noticed + 2 near-discoveries -> raw att = 5+3+3=11 capped to 10; raw perc = 2+1+1=4 capped to 4.
        var near1 = new Fact("f:n1", "near-discovery",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Husband, ["b"] = Wife, ["how"] = "heard", ["what"] = "whisper" },
            FactProvenance.Prose, FactChannels.Public, true, 100, 10, false, null, "whisper behind door");
        var near2 = new Fact("f:n2", "near-discovery",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = Husband, ["b"] = Wife, ["how"] = "saw", ["what"] = "hand on waist" },
            FactProvenance.Prose, FactChannels.Public, true, 100, 10, false, null, "hand on waist");
        var capped = AwarenessPass.Apply(state, [noticed, near1, near2], plan, policy);
        Assert.NotNull(capped);
        Assert.Equal(10m, capped!.AttentivenessDelta);
        Assert.Equal(4m, capped.PerceptivenessDelta);

        // Private, Backstory, Genesis, and non-couple facts do not qualify.
        var priv = noticed with { FactId = "f:p", Channel = FactChannels.Private };
        var back = noticed with { FactId = "f:b", Channel = FactChannels.Backstory };
        var gen = noticed with { FactId = "f:g", Provenance = FactProvenance.Genesis };
        var otherPair = PublicFact("f:o", "noticed", Wife, Other1, evidence: "something");
        Assert.Null(AwarenessPass.Apply(state, [priv, back, gen, otherPair], plan, policy));

        // Clamped at 100.
        var highState = BuildState([], attentiveness: 98m, perceptiveness: 99m);
        var clamped = AwarenessPass.Apply(highState, [noticed], plan, policy);
        Assert.NotNull(clamped);
        Assert.Equal(2m, clamped!.AttentivenessDelta);
        Assert.Equal(1m, clamped.PerceptivenessDelta);
    }

    [Fact]
    public void StateCommitter_StampsObservationLink_RunsAwarenessPass_AndFailsFastWithoutAwarenessPolicy()
    {
        var observed = ObservedFact("f:obs:1", Other1, "saw", "f:courted:1", "courted", stepIndex: 5);
        var state = BuildState([observed], attentiveness: 60m, perceptiveness: 50m);
        var storylet = new StoryletEntry("discovery.someone-notices", 1, LoadStorylet("discovery.someone-notices"));
        var ground = new DiscoveryGround("f:obs:1", "f:courted:1", Husband, Wife, Other1, "Dean", "saw", "courted");
        var plan = MinimalPlan("discovery.someone-notices", stepIndex: 6, ground: ground);
        var locations = LocationMap.From([ClearSightlineRoom()]);
        var factTypes = LoadFactTypes("noticed", "observed-interaction", "near-discovery");
        var recent = new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal));

        var id = 0;
        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            factTypes,
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 20m },
            locations,
            recent,
            DramaFixtures.LivingRoom,
            () => $"f:step6:{++id}",
            Awareness: DramaFixtures.AwarenessPolicy()));

        var noticedFact = Assert.Single(commit.NewFacts, f => f.FactTypeId == "noticed");
        Assert.Equal("discovery", noticedFact.Args["source"]);
        Assert.Equal("f:obs:1", noticedFact.Args["observationId"]);
        Assert.Equal(Other1, noticedFact.Args["other"]);
        Assert.Equal(65m, commit.State.Agents[Husband].Dims["disposition.attentiveness"]);
        Assert.Equal(52m, commit.State.Agents[Husband].Dims["disposition.perceptiveness"]);
        Assert.True(commit.State.Agents[Husband].Dims["disposition.acceptance"] >= HusbandAcceptance.Suspects);

        // Replay determinism: identical input yields identical state.
        var id2 = 0;
        var replay = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            factTypes,
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 20m },
            locations,
            recent,
            DramaFixtures.LivingRoom,
            () => $"f:step6:{++id2}",
            Awareness: DramaFixtures.AwarenessPolicy()));
        Assert.Equal(commit.State.Agents[Husband].Dims["disposition.attentiveness"], replay.State.Agents[Husband].Dims["disposition.attentiveness"]);
        Assert.Equal(commit.State.Agents[Husband].Dims["disposition.acceptance"], replay.State.Agents[Husband].Dims["disposition.acceptance"]);

        // Missing Awareness policy fails fast with DRAMA-CFG-002 when a qualifying noticed fact commits.
        var id3 = 0;
        var err = Assert.Throws<DramaConfigurationException>(() => StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            factTypes,
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 20m },
            locations,
            recent,
            DramaFixtures.LivingRoom,
            () => $"f:step6:{++id3}",
            Awareness: null)));
        Assert.Equal("DRAMA-CFG-002", err.Code);
    }

    private static Fact ObservedFact(string id, string otherId, string how, string sourceId, string kind, int stepIndex)
        => new(
            id,
            DiscoveryObservation.FactTypeId,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Husband,
                ["b"] = Wife,
                ["c"] = otherId,
                ["how"] = how,
                ["source"] = sourceId,
                ["kind"] = kind,
            },
            StateCommitter.Provenance,
            FactChannels.Backstory,
            true,
            stepIndex * 10,
            stepIndex,
            false,
            null,
            null);

    private static Fact PublicFact(string id, string type, string a, string b, string evidence)
        => new(
            id,
            type,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["a"] = a, ["b"] = b },
            FactProvenance.Prose,
            FactChannels.Public,
            true,
            100,
            10,
            false,
            null,
            evidence);

    private static StepPlan MinimalPlan(string storyletId, int stepIndex, DiscoveryGround? ground = null)
        => new(
            $"s:{stepIndex}",
            stepIndex,
            stepIndex * 10 - 5,
            stepIndex * 10,
            storyletId,
            1,
            DramaFixtures.LivingRoom,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["husband"] = Husband,
                ["wife"] = Wife,
            },
            [],
            [],
            2,
            "tempo.steady",
            [],
            DiscoveryGround: ground);

    private static DramaState BuildState(
        IReadOnlyList<Fact> facts,
        decimal attentiveness = 68m,
        decimal perceptiveness = 55m)
    {
        var husband = DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom);
        husband.Dims["disposition.attentiveness"] = attentiveness;
        husband.Dims["disposition.perceptiveness"] = perceptiveness;
        husband.Dims["disposition.acceptance"] = 0m;
        husband.Dims["disposition.jealousy"] = 45m;
        husband.Dims["disposition.compersion"] = 10m;
        husband.Dims["disposition.discretion"] = 50m;
        husband.Dims["affect.tension"] = 20m;

        var wife = DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom);
        var other1 = DramaFixtures.Agent(Other1, "other", location: DramaFixtures.LivingRoom);
        var other2 = DramaFixtures.Agent(Other2, "other", location: DramaFixtures.LivingRoom);

        var couples = new[]
        {
            new CoupleRuntime(Husband, Wife, "married", 50m, 50m, 50m, new SortedDictionary<string, decimal>(StringComparer.Ordinal)),
        };

        return DramaFixtures.State(
            agents: [husband, wife, other1, other2],
            dyads: [DramaFixtures.Dyad(Wife, Other1), DramaFixtures.Dyad(Wife, Other2)],
            couples: couples,
            facts: facts,
            clockMinute: 120);
    }

    private static LocationDefinition ClearSightlineRoom()
        => new(
            DramaFixtures.LivingRoom,
            "Living Room",
            null,
            20m,
            [],
            "Shared party room.",
            Surfaces: ["table"],
            UndressLimit: "none",
            Facilities: [],
            Sound: "carries",
            WalkIn: true,
            Opportunity: "brief",
            OwnerRole: "shared",
            CoverZones:
            [
                new CoverZone("table", "the dining table", "table", "waist", "opaque", "fixed", ["lap"], "by the window"),
            ],
            Vantages:
            [
                new Vantage("hearth", "the hearth couch", "seat", "seated", [DramaRoles.Husband], "the room", "west wall"),
                new Vantage("table-side", "beside the dining table", "standing", "standing", [DramaRoles.Wife, DramaRoles.Other], "the room", "by the window"),
            ],
            Sightlines:
            [
                new Sightline("hearth->table-side", "hearth", "table-side", [], "clear", "open view across the room"),
            ]);

    private static Storylet LoadStorylet(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static IReadOnlyList<FactTypeEntry> LoadFactTypes(params string[] ids)
    {
        var list = new List<FactTypeEntry>(ids.Length);
        foreach (var id in ids)
        {
            var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md");
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
            var payload = Assert.IsType<FactType>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            list.Add(new FactTypeEntry(id, payload));
        }

        return list;
    }
}
