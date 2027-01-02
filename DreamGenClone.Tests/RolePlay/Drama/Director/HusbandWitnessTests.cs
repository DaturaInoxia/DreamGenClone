using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-621 Slice 1: the plan-time public-surface husband witness. The tests pin the resolved sees/hears/miss decision,
/// its explicit miss reason and miss suppression, and the D-534/concealment exclusions.
/// </summary>
public sealed class HusbandWitnessTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void AnObservantHusband_SeesThePublicBeat_AndWritesAnEngineWitnessFact()
    {
        var decision = Resolve(husbandPerceptiveness: 100m, husbandAttentiveness: 100m);

        Assert.NotNull(decision);
        Assert.Equal(HusbandWitness.PerceptionSees, decision!.Perception);
        Assert.Equal(HusbandWitness.KnowledgeKnows, decision.Knowledge);
        var effect = Assert.Single(decision.Effects);
        Assert.Contains("fact('witness-response'", effect, StringComparison.Ordinal);
        Assert.Contains("perception: 'sees'", effect, StringComparison.Ordinal);
        // D-621 R2-07: the witness origin is recorded on a sees beat even when the room's sound does not carry.
        Assert.Equal(DramaFixtures.LivingRoom, decision.LocationId);
        Assert.Contains($"loc: '{DramaFixtures.LivingRoom}'", effect, StringComparison.Ordinal);
    }

    [Fact]
    public void AnObliviousHusband_Misses_WithAnExplicitReason()
    {
        var decision = Resolve(husbandPerceptiveness: 0m, husbandAttentiveness: 0m);

        Assert.NotNull(decision);
        Assert.Equal(HusbandWitness.PerceptionMisses, decision!.Perception);
        Assert.Equal(HusbandWitness.KnowledgeMiss, decision.Knowledge);
        Assert.Equal(HusbandWitness.MissAttentionElsewhere, decision.MissReason);
        var effect = Assert.Single(decision.Effects);
        Assert.Contains("missReason: 'attention-elsewhere'", effect, StringComparison.Ordinal);
        // D-621 R2-07: a decided miss also records where the beat happened.
        Assert.Equal(DramaFixtures.LivingRoom, decision.LocationId);
        Assert.Contains($"loc: '{DramaFixtures.LivingRoom}'", effect, StringComparison.Ordinal);
    }

    [Fact]
    public void ADecidedMiss_SuppressesDiscoveryObservation()
    {
        var storylet = Storylet("world.join-the-party", ["observable:public-exchange"]);
        var state = StateWith(husbandPerceptiveness: 0m, husbandAttentiveness: 0m);
        var bindings = Bindings();
        var witness = HusbandWitness.Resolve(
            storylet,
            bindings,
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy())!;
        var plan = DramaFixtures.Plan(storylet.Id) with { HusbandWitness = witness };
        var facts = new List<Fact>
        {
            new(
                "courted-1",
                "courted",
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = Other,
                    ["b"] = Wife,
                },
                FactProvenance.Prose,
                FactChannels.Public,
                true,
                300,
                1,
                false,
                null,
                null),
        };
        var written = DiscoveryObservation.Apply(
            state,
            facts,
            plan,
            storylet.Payload,
            LocationMap.From(DramaFixtures.Locations()),
            new SortedDictionary<string, string?>(StringComparer.Ordinal)
            {
                [Wife] = DramaFixtures.LivingRoom,
                [Other] = DramaFixtures.LivingRoom,
                [Husband] = DramaFixtures.LivingRoom,
            },
            ConcealmentState.InForce(state.Facts, 2),
            () => "obs-1");

        Assert.Empty(written);
    }

    [Fact]
    public void AWitnessedPublicFlirt_GroundsAnObservedInteraction_EvenWhenTheBeatWroteNoLegacyPublicFact()
    {
        var storylet = Storylet("om.flirt", ["agenda:pursue", "content:flirt"]);
        var state = StateWith(husbandPerceptiveness: 100m, husbandAttentiveness: 100m);
        var witness = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy())!;
        var plan = DramaFixtures.Plan(storylet.Id) with { HusbandWitness = witness };

        var written = DiscoveryObservation.Apply(
            state,
            [],
            plan,
            storylet.Payload,
            LocationMap.From(DramaFixtures.Locations()),
            new SortedDictionary<string, string?>(StringComparer.Ordinal)
            {
                [Wife] = DramaFixtures.LivingRoom,
                [Other] = DramaFixtures.LivingRoom,
                [Husband] = DramaFixtures.LivingRoom,
            },
            ConcealmentState.InForce(state.Facts, 2),
            () => "obs-1");

        var observed = Assert.Single(written);
        Assert.Equal("observed-interaction", observed.FactTypeId);
        Assert.Equal("public-exchange", observed.Args["kind"]);
        Assert.Equal(Husband, observed.Args["a"]);
    }

    [Fact]
    public void APrivateRelocation_WitnessesAtTheOrigin_AndWritesAGroundedDepartureCue()
    {
        // IG-01: sceneLocation is the destination; the wife/husband are still at the origin in driftState.
        var storylet = DramaFixtures.MakeStorylet(
            "world.commit.test",
            tags: ["content:relocation", "witness:public-surface"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "20",
            relocation: "private-if-needed");
        var state = StateWith(husbandPerceptiveness: 100m, husbandAttentiveness: 100m);
        var map = LocationMap.From(DramaFixtures.Locations());
        var witness = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            state,
            DramaFixtures.Kitchen,
            map,
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

        Assert.NotNull(witness);
        Assert.Equal(HusbandWitness.PerceptionSees, witness!.Perception);
        // D-621 R2-07: the record is the pair's origin (LivingRoom), not the relocation destination (Kitchen).
        Assert.Equal(DramaFixtures.LivingRoom, witness.LocationId);
        Assert.Contains($"loc: '{DramaFixtures.LivingRoom}'", Assert.Single(witness.Effects), StringComparison.Ordinal);

        var plan = DramaFixtures.Plan(storylet.Id) with { HusbandWitness = witness };
        var written = DiscoveryObservation.Apply(
            state,
            [],
            plan,
            storylet.Payload,
            map,
            new SortedDictionary<string, string?>(StringComparer.Ordinal)
            {
                [Wife] = DramaFixtures.Kitchen,
                [Other] = DramaFixtures.Kitchen,
                [Husband] = DramaFixtures.LivingRoom,
            },
            ConcealmentState.InForce(state.Facts, 2),
            () => "obs-1");

        var departure = Assert.Single(written, fact =>
            fact.FactTypeId == "observed-interaction"
            && fact.Args.TryGetValue("kind", out var kind)
            && kind is string kindText
            && kindText == "departure");
        Assert.Equal(DramaFixtures.Kitchen, departure.Args["loc"]);
        Assert.Equal(Husband, departure.Args["a"]);
    }

    [Fact]
    public void TheSecondOtherMan_IsAWitnessTarget_WhenHeIsTheBoundOther()
    {
        // IG-13: the witness binds whatever other-man role the plan used, including the second other man.
        var storylet = DramaFixtures.MakeStorylet(
            "om.public-banter.test",
            tags: ["content:om", "witness:public-surface"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other2", order: 1)],
            preconditions: "true",
            interest: "20");
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("sam", "other2", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.LivingRoom),
            ]);
        var witness = HusbandWitness.Resolve(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other2"] = "sam",
            },
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

        Assert.NotNull(witness);
        Assert.Equal("sam", witness!.OtherAgentId);
    }

    [Theory]
    [InlineData("om.touch")]
    [InlineData("act.touch.clothed.other")]
    public void CoveredContact_RendersAnOpenObserversPrivateProseWithoutRevealingContact(string storyletId)
    {
        var storylet = Load(storyletId);
        var decision = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            StateWith(husbandPerceptiveness: 100m, husbandAttentiveness: 100m),
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

        Assert.NotNull(decision);
        Assert.Equal("facade-surface", decision!.SourceKind);
        var observer = Assert.Single(Contract(storylet, decision, bindHusband: true), position => position.AgentId == Husband);
        Assert.NotNull(observer.Contract.PrivateWordTarget);
        Assert.Contains(observer.Contract.MustNot, clause => clause.Contains("hidden hands", StringComparison.Ordinal));
    }

    [Fact]
    public void ACaringNonVoyeurHusband_GivesSpaceRatherThanPretending()
    {
        var state = StateWith(
            husbandPerceptiveness: 100m,
            husbandAttentiveness: 100m,
            compersion: 88m,
            voyeurism: 20m);

        var decision = HusbandWitness.Resolve(
            Storylet("om.public-banter", ["observable:public-exchange"]),
            Bindings(),
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

        Assert.NotNull(decision);
        Assert.Equal(HusbandWitness.ResponseDoesNotCare, decision!.Response);
    }

    [Fact]
    public void TheAuthoredResponsePolicy_ChangesTheGiveSpaceDecision()
    {
        // D-621 R2-04 (Option 3): the give-space branch reads the authored shared husbandResponse policy, not a private
        // code constant. Lowering the voyeurism ceiling below the husband's voyeurism turns give-space into the fallthrough.
        var state = StateWith(
            husbandPerceptiveness: 100m,
            husbandAttentiveness: 100m,
            compersion: 88m,
            voyeurism: 20m);
        var policy = DramaFixtures.HusbandResponsePolicy() with { GiveSpaceVoyeurismCeiling = 10m };

        var decision = HusbandWitness.Resolve(
            Storylet("om.public-banter", ["observable:public-exchange"]),
            Bindings(),
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(),
            policy);

        Assert.NotNull(decision);
        Assert.Equal(HusbandWitness.ResponsePretends, decision!.Response);
    }

    [Fact]
    public void AThrillingPublicWitness_GetsHisOwnScenePosition_WithThePrivateObserverChannel()
    {
        var storylet = Storylet("om.public-banter", ["observable:public-exchange"]);
        var state = StateWith(
            husbandPerceptiveness: 100m,
            husbandAttentiveness: 100m,
            voyeurism: 90m,
            riskTolerance: 90m);
        var witness = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy())!;
        Assert.Equal(HusbandWitness.ResponseThrills, witness.Response);
        Assert.True(witness.InScene);

        var positions = Contract(storylet, witness, bindHusband: true);

        var husband = Assert.Single(positions, position => position.AgentId == Husband);
        Assert.Equal(PositionKind.Scene, husband.Kind);
        Assert.Equal(AgentControl.Engine, husband.Control);
        Assert.Contains(husband.Contract.MustInclude, clause =>
            clause.Contains("The husband is present and sees the interaction", StringComparison.Ordinal));
        Assert.Contains(husband.Contract.MustNot, clause =>
            clause.Contains("the husband confronting her or joining in this beat", StringComparison.Ordinal));
    }

    [Fact]
    public void ARelocatingWitnessAtTheOrigin_StaysOutOfTheDestinationScene()
    {
        // R3-05: the husband sees the pair leave from the origin and receives an origin-anchored private position,
        // while the committed relocation still keeps him out of the destination scene.
        var storylet = DramaFixtures.MakeStorylet(
            "world.commit.test",
            tags: ["content:relocation", "witness:public-surface"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "20",
            relocation: "private-if-needed");
        var witness = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            StateWith(
                husbandPerceptiveness: 100m,
                husbandAttentiveness: 100m,
                voyeurism: 90m,
                riskTolerance: 90m),
            DramaFixtures.Kitchen,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy())!;
        Assert.Equal(HusbandWitness.ResponseThrills, witness.Response);
        Assert.True(witness.InScene);
        Assert.True(HusbandWitness.RendersObserverPosition(witness));

        var positions = Contract(storylet, witness, bindHusband: false);

        Assert.Contains(positions, position => position.AgentId == Husband);
    }

    [Fact]
    public void ASameRoomCoverRelocation_StillGivesTheWitnessHisPosition()
    {
        // F9 recurred at step 6 (cover.pair.take): the relocation stays in the husband's room, so he is in the scene and
        // the renderable reaction still earns his private channel.
        var storylet = DramaFixtures.MakeStorylet(
            "cover.pair.take.test",
            tags: ["content:route", "agenda:conceal", "content:concealment", "observable:public-exchange",
                "witness:public-surface"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            preconditions: "true",
            interest: "20",
            relocation: "covered");
        var witness = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            StateWith(
                husbandPerceptiveness: 100m,
                husbandAttentiveness: 100m,
                voyeurism: 90m,
                riskTolerance: 90m),
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy())!;
        Assert.Equal(HusbandWitness.ResponseThrills, witness.Response);
        Assert.True(witness.InScene);
        Assert.True(HusbandWitness.RendersObserverPosition(witness));

        var positions = Contract(storylet, witness, bindHusband: true);

        Assert.Single(positions, position => position.AgentId == Husband);
    }

    [Fact]
    public void AMissedPublicWitness_KeepsPrivateProseWithoutInventingPerception()
    {
        var storylet = Storylet("om.public-banter", ["observable:public-exchange"]);
        var witness = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            StateWith(husbandPerceptiveness: 0m, husbandAttentiveness: 0m),
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy())!;
        Assert.Equal(HusbandWitness.ResponseMisses, witness.Response);

        var positions = Contract(storylet, witness, bindHusband: false);

        Assert.Single(positions, position => position.AgentId == Husband);
    }

    [Fact]
    public void ACaringNonVoyeurWitness_KeepsHisOwnPrivateReaction()
    {
        var storylet = Storylet("om.public-banter", ["observable:public-exchange"]);
        var witness = HusbandWitness.Resolve(
            storylet,
            Bindings(),
            StateWith(
                husbandPerceptiveness: 100m,
                husbandAttentiveness: 100m,
                compersion: 88m,
                voyeurism: 20m),
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy())!;
        Assert.Equal(HusbandWitness.ResponseDoesNotCare, witness.Response);

        var positions = Contract(storylet, witness, bindHusband: false);

        Assert.Single(positions, position => position.AgentId == Husband);
    }

    [Fact]
    public void AConcealedHusband_IsOwnedByTheWatcherLane_NotThisWitness()
    {
        var state = StateWith(
            husbandPerceptiveness: 100m,
            husbandAttentiveness: 100m,
            facts:
            [
                DramaFixtures.MakeFact(
                    "concealed-1",
                    "concealed",
                    args: [("agent", (object)Husband), ("cover", (object)"dark")]),
            ]);

        var decision = HusbandWitness.Resolve(
            Storylet("om.public-banter", ["observable:public-exchange"]),
            Bindings(),
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

        Assert.Null(decision);
    }

    [Fact]
    public void ACoveredFacadeAct_IsExcludedFromThePublicSurface()
    {
        var act = Storylet("act.touch.clothed", ["ladder", "content:act"]);

        var decision = HusbandWitness.Resolve(
            act,
            Bindings(),
            StateWith(husbandPerceptiveness: 100m, husbandAttentiveness: 100m),
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

        Assert.Null(decision);
    }

    [Fact]
    public void TheSameSeedAndDraw_ResolveTheSameWitnessDecision()
    {
        var storylet = Storylet("om.public-banter", ["observable:public-exchange"]);
        var state = StateWith(husbandPerceptiveness: 70m, husbandAttentiveness: 60m);
        var map = LocationMap.From(DramaFixtures.Locations());

        var first = HusbandWitness.Resolve(
            storylet, Bindings(), state, DramaFixtures.LivingRoom, map, 42UL, 7, DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());
        var second = HusbandWitness.Resolve(
            storylet, Bindings(), state, DramaFixtures.LivingRoom, map, 42UL, 7, DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

        Assert.Equal(first!.Perception, second!.Perception);
        Assert.Equal(first.Knowledge, second.Knowledge);
        Assert.Equal(first.Response, second.Response);
        Assert.Equal(first.MissReason, second.MissReason);
        Assert.Equal(first.Effects, second.Effects);
    }

    [Fact]
    public void ASoundAdjacentOffSceneWitness_RecordsWitnessFact_WithoutInjectingAnImpossibleSceneMustInclude()
    {
        // D-637 (session c477a2ba step 7): Ken is in adjacent garden while Becky and Dean are in living-room
        // (Sound == "carries"). He hears from outside (InScene == false), commits witness-response, and must NOT
        // inject "The husband hears..." into the living-room scene contract (which deadlocks knowledgeOutsideView vs Continuity).
        var livingWithSound = DramaFixtures.Locations().Single(l => l.Id == DramaFixtures.LivingRoom) with
        {
            Sound = "carries",
            Adjacent = [DramaFixtures.Garden, DramaFixtures.Kitchen],
        };
        var gardenAdjacent = DramaFixtures.Locations().Single(l => l.Id == DramaFixtures.Garden) with
        {
            Adjacent = [DramaFixtures.LivingRoom],
        };
        var locations = DramaFixtures.Locations().Select(l =>
            l.Id == DramaFixtures.LivingRoom ? livingWithSound
            : l.Id == DramaFixtures.Garden ? gardenAdjacent
            : l).ToList();

        var baseState = StateWith(
            husbandPerceptiveness: 100m,
            husbandAttentiveness: 100m,
            voyeurism: 90m,
            riskTolerance: 90m);
        var agentsWithGardenKen = new SortedDictionary<string, AgentRuntime>(baseState.Agents, StringComparer.Ordinal)
        {
            [Husband] = baseState.Agents[Husband] with { LocationId = DramaFixtures.Garden },
        };
        var state = baseState with { Agents = agentsWithGardenKen };

        var coverTake = Storylet("cover.pair.take", ["content:route", "observable:public-exchange", "witness:public-surface"]);
        var witness = HusbandWitness.Resolve(
            coverTake,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other },
            state,
            DramaFixtures.LivingRoom,
            LocationMap.From(locations),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(),
            DramaFixtures.HusbandResponsePolicy());

        Assert.NotNull(witness);
        Assert.Equal(HusbandWitness.PerceptionHeard, witness!.Perception);
        Assert.False(witness.InScene);
        Assert.False(HusbandWitness.RendersObserverPosition(witness));
        Assert.Contains("perception: 'heard'", Assert.Single(witness.Effects), StringComparison.Ordinal);

        Assert.Empty(witness.MustInclude);
        var positions = Contract(coverTake, witness, bindHusband: false);
        Assert.DoesNotContain(positions, p => p.AgentId == Husband);
        var sceneContract = ContractBuilder.SceneContractFor(
            positions[0].Contract,
            new WordRange(200, 400),
            husbandWitness: witness,
            storyletId: coverTake.Id);
        Assert.DoesNotContain(sceneContract.MustInclude, clause =>
            clause.Contains("The husband hears", StringComparison.Ordinal));
        Assert.Contains(sceneContract.MustNot, clause =>
            clause.Contains("confronting her", StringComparison.Ordinal));
    }

    private static HusbandWitnessDecision? Resolve(decimal husbandPerceptiveness, decimal husbandAttentiveness)
        => HusbandWitness.Resolve(
            Storylet("om.public-banter", ["observable:public-exchange"]),
            Bindings(),
            StateWith(husbandPerceptiveness, husbandAttentiveness),
            DramaFixtures.LivingRoom,
            LocationMap.From(DramaFixtures.Locations()),
            42UL,
            0,
            DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void AColocatedObserverKeepsPrivateProseAcrossFlirtAndCoveredContact(int perception)
    {
        foreach (var id in new[] { "om.flirt", "act.touch.clothed.other" })
        {
            var storylet = Load(id);
            var witness = HusbandWitness.Resolve(storylet, Bindings(), StateWith(perception, perception),
                DramaFixtures.LivingRoom, LocationMap.From(DramaFixtures.Locations()), 42UL, 0,
                DramaFixtures.HusbandWitnessPolicy(), DramaFixtures.HusbandResponsePolicy());
            Assert.NotNull(witness);
            Assert.Single(Contract(storylet, witness!, false), position => position.AgentId == Husband);
            if (perception == 0)
            {
                Assert.Equal(HusbandWitness.PerceptionMisses, witness!.Perception);
            }
        }
    }

    private static SortedDictionary<string, string> Bindings() => new(StringComparer.Ordinal)
    {
        ["wife"] = Wife,
        ["other"] = Other,
        ["husband"] = Husband,
    };

    private static IReadOnlyList<PositionPlan> Contract(
        StoryletEntry storylet,
        HusbandWitnessDecision witness,
        bool bindHusband)
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
        };
        if (bindHusband)
        {
            bindings["husband"] = Husband;
        }

        var controls = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
        {
            [Wife] = AgentControl.Engine,
            [Other] = AgentControl.Engine,
            [Husband] = AgentControl.Engine,
        };
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [Wife] = "Becky",
            [Other] = "Dean",
            [Husband] = "Ken",
        };

        return ContractBuilder.Build(new ContractRequest(
            storylet,
            bindings,
            [],
            [],
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            controls,
            names,
            HusbandWitness: witness,
            PrivateTarget: DramaFixtures.PrivateTargetPolicy())).Positions;
    }

    private static DramaState StateWith(
        decimal husbandPerceptiveness,
        decimal husbandAttentiveness,
        IReadOnlyList<Fact>? facts = null,
        decimal compersion = 0m,
        decimal voyeurism = 20m,
        decimal riskTolerance = 30m)
    {
        var wife = DramaFixtures.Agent(Wife, "wife", location: DramaFixtures.LivingRoom);
        var other = DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom);
        var husband = DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.LivingRoom) with
        {
            Dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["disposition.attentiveness"] = husbandAttentiveness,
                ["disposition.perceptiveness"] = husbandPerceptiveness,
                ["affect.tension"] = 10m,
                ["disposition.jealousy"] = 0m,
                ["disposition.discretion"] = 50m,
                ["disposition.compersion"] = compersion,
                ["disposition.assertiveness"] = 50m,
                ["disposition.voyeurism"] = voyeurism,
                ["disposition.riskTolerance"] = riskTolerance,
                ["disposition.acceptance"] = 0m,
            },
        };
        return DramaFixtures.State(
            agents: [wife, other, husband],
            facts: facts ?? [],
            stepIndex: 1);
    }

    private static StoryletEntry Load(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return new StoryletEntry(
            entry.EntryId,
            1,
            (Storylet)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static StoryletEntry Storylet(string id, IReadOnlyList<string> tags)
        => DramaFixtures.MakeStorylet(
            id,
            tags: tags,
            roles:
            [
                DramaFixtures.Role("wife"),
                DramaFixtures.Role("other", order: 1),
            ],
            preconditions: "true",
            interest: "20");
}
