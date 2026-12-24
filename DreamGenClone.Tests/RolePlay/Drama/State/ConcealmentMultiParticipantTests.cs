using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.State;

/// <summary>
/// D-527 Phase 1 Slice 1A (Handoff 03 §3, Handoff 08 §2 row #1): multi-participant <c>cover</c> facts unite wife + 2+
/// active men into one <see cref="ConcealmentRecord"/> group via the optional <c>participants</c> argument without
/// overwriting <c>byAgent[wife]</c>, release all named agents on <c>kind: "none"</c>, preserve legacy <c>(a, b)</c>
/// dyad cover and single-agent <c>concealed</c> semantics for v1 replay, and propagate cleanly through real consumers
/// (<see cref="CelFunctions"/>, <see cref="SightingWriter"/>, <see cref="WatcherPov"/>).
/// </summary>
public sealed class ConcealmentMultiParticipantTests
{
    private const string Wife = "becky";
    private const string ManA = "dean";
    private const string ManB = "sam";
    private const string Husband = "ken";
    private const string Room = DramaFixtures.LivingRoom;

    [Fact]
    public void ThreePersonCover_WithParticipants_UnitesAllThreeInOneGroup_AndHidesFromOutsider()
    {
        var cover = DramaFixtures.MakeFact(
            "f-cover-3",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("a", Wife),
            ("b", ManA),
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", "sofa"));

        var concealment = ConcealmentState.InForce([cover]);

        var record = Assert.Single(concealment.Records);
        Assert.Equal("f-cover-3", record.GroupId);
        Assert.Equal("sofa", record.Cover);
        Assert.Equal([Wife, ManA, ManB], record.Agents);

        // Every covered participant is concealed in the exact same group; the outsider is not.
        Assert.True(concealment.IsConcealed(Wife));
        Assert.True(concealment.IsConcealed(ManA));
        Assert.True(concealment.IsConcealed(ManB));
        Assert.False(concealment.IsConcealed(Husband));

        Assert.Equal("sofa", concealment.CoverOf(Wife));
        Assert.Equal("sofa", concealment.CoverOf(ManA));
        Assert.Equal("sofa", concealment.CoverOf(ManB));
        Assert.Equal("f-cover-3", concealment.GroupOf(Wife));
        Assert.Equal("f-cover-3", concealment.GroupOf(ManA));
        Assert.Equal("f-cover-3", concealment.GroupOf(ManB));

        // All pairs within the trio share the group and perceive each other.
        Assert.True(concealment.SharesGroupWith(Wife, ManA));
        Assert.True(concealment.SharesGroupWith(Wife, ManB));
        Assert.True(concealment.SharesGroupWith(ManA, ManB));
        Assert.True(concealment.SharesGroupWith(ManB, Wife));
        Assert.True(concealment.Perceives(Wife, ManA));
        Assert.True(concealment.Perceives(Wife, ManB));
        Assert.True(concealment.Perceives(ManA, ManB));
        Assert.True(concealment.Perceives(ManB, ManA));

        // The outsider cannot perceive any of the three, while they still perceive the uncovered outsider.
        Assert.False(concealment.SharesGroupWith(Husband, Wife));
        Assert.False(concealment.SharesGroupWith(Husband, ManA));
        Assert.False(concealment.SharesGroupWith(Husband, ManB));
        Assert.False(concealment.Perceives(Husband, Wife));
        Assert.False(concealment.Perceives(Husband, ManA));
        Assert.False(concealment.Perceives(Husband, ManB));
        Assert.True(concealment.Perceives(Wife, Husband));
        Assert.True(concealment.Perceives(ManA, Husband));
        Assert.True(concealment.Perceives(ManB, Husband));
    }

    [Fact]
    public void ThreePersonCover_MergesValidABArgsWithoutDuplicates_AndSupportsParticipantsOnly()
    {
        var merged = DramaFixtures.MakeFact(
            "f-cover-merge",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("a", Wife),
            ("b", ManA),
            ("participants", $" {ManB} ; ; {ManA} ; {ManB} "),
            ("kind", "blanket"));

        var mergedState = ConcealmentState.InForce([merged]);
        var mergedRecord = Assert.Single(mergedState.Records);
        Assert.Equal([ManB, ManA, Wife], mergedRecord.Agents);
        Assert.True(mergedState.SharesGroupWith(Wife, ManB));
        Assert.True(mergedState.SharesGroupWith(ManA, ManB));

        var participantsOnly = DramaFixtures.MakeFact(
            "f-cover-only",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", "table"));

        var onlyState = ConcealmentState.InForce([participantsOnly]);
        var onlyRecord = Assert.Single(onlyState.Records);
        Assert.Equal([Wife, ManA, ManB], onlyRecord.Agents);
        Assert.True(onlyState.SharesGroupWith(Wife, ManB));
        Assert.False(onlyState.Perceives(Husband, ManB));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("NONE")]
    [InlineData("None")]
    public void CoverReleaseWithKindNone_AndParticipants_ReleasesAllThree(string releaseKind)
    {
        var take = DramaFixtures.MakeFact(
            "f-cover-take",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("a", Wife),
            ("b", ManA),
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", "sofa")) with { StepIndex = 1 };

        var release = DramaFixtures.MakeFact(
            "f-cover-release",
            ConcealmentState.DyadCoverFactType,
            1205,
            ("a", Wife),
            ("b", ManA),
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", releaseKind)) with { StepIndex = 2 };

        var concealment = ConcealmentState.InForce([take, release]);

        Assert.Empty(concealment.Records);
        Assert.Empty(concealment.ConcealedAgents);
        Assert.False(concealment.IsConcealed(Wife));
        Assert.False(concealment.IsConcealed(ManA));
        Assert.False(concealment.IsConcealed(ManB));
        Assert.True(concealment.Perceives(Husband, Wife));
        Assert.True(concealment.Perceives(Husband, ManA));
        Assert.True(concealment.Perceives(Husband, ManB));
    }

    [Fact]
    public void PartialRelease_DoesNotResurrectReleasedAgentsInSharedGroup()
    {
        var take = DramaFixtures.MakeFact(
            "f-cover-take",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("a", Wife),
            ("b", ManA),
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", "sofa")) with { StepIndex = 1 };

        var partialRelease = DramaFixtures.MakeFact(
            "f-cover-release-pair",
            ConcealmentState.DyadCoverFactType,
            1205,
            ("a", Wife),
            ("b", ManA),
            ("kind", "none")) with { StepIndex = 2 };

        var concealment = ConcealmentState.InForce([take, partialRelease]);

        Assert.False(concealment.IsConcealed(Wife));
        Assert.False(concealment.IsConcealed(ManA));
        Assert.True(concealment.IsConcealed(ManB));
        Assert.False(concealment.SharesGroupWith(Wife, ManB));
        var remaining = Assert.Single(concealment.Records);
        Assert.Equal([ManB], remaining.Agents);
    }

    [Fact]
    public void CelFunctions_TogetherSeesAndHidden_HonorThreePersonCoverGroup()
    {
        var cover = DramaFixtures.MakeFact(
            "f-cover-3",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("a", Wife),
            ("b", ManA),
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", "sofa"));

        var celState = new StateCelView(
            DramaFixtures.State(
                agents:
                [
                    DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Room),
                    DramaFixtures.Agent(ManA, DramaRoles.Other, location: Room),
                    DramaFixtures.Agent(ManB, "other2", location: Room),
                    DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Room),
                ],
                facts: [cover]),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));

        Assert.True(CelFunctions.Together(celState, Wife, ManA));
        Assert.True(CelFunctions.Together(celState, Wife, ManB));
        Assert.True(CelFunctions.Together(celState, ManA, ManB));
        Assert.False(CelFunctions.Together(celState, Husband, Wife));
        Assert.False(CelFunctions.Together(celState, Husband, ManA));
        Assert.False(CelFunctions.Together(celState, Husband, ManB));
        Assert.False(CelFunctions.Sees(celState, Husband, ManB));
        Assert.True(CelFunctions.Hidden(celState, Wife));
        Assert.True(CelFunctions.Hidden(celState, ManA));
        Assert.True(CelFunctions.Hidden(celState, ManB));
        Assert.False(CelFunctions.Hidden(celState, Husband));
    }

    [Fact]
    public void SightingWriter_DoesNotEmitSightingsForAnyOfTheThreeCoveredParticipants_ToVisibleOutsider()
    {
        var cover = DramaFixtures.MakeFact(
            "f-cover-3",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("a", Wife),
            ("b", ManA),
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", "sofa")) with { StepIndex = 1 };

        var locations = new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            [Wife] = Room,
            [ManA] = Room,
            [ManB] = Room,
            [Husband] = Room,
        };

        var concealment = ConcealmentState.InForce([cover], beatIndex: 1);
        var result = SightingWriter.Write(
            existingFacts: [],
            stepFacts: [cover],
            workingLocations: locations,
            concealment: concealment,
            sceneLocationId: Room,
            stepIndex: 1,
            clockMinute: 1200,
            nextFactId: DramaFixtures.FactIds());

        // None of the 3 covered participants may be sighted (especially not by the visible outsider in the same room).
        Assert.DoesNotContain(result.Facts, fact => (string)fact.Args[SightingWriter.TargetArg] == Wife);
        Assert.DoesNotContain(result.Facts, fact => (string)fact.Args[SightingWriter.TargetArg] == ManA);
        Assert.DoesNotContain(result.Facts, fact => (string)fact.Args[SightingWriter.TargetArg] == ManB);
        Assert.DoesNotContain(result.Facts, fact => (string)fact.Args[SightingWriter.ObserverArg] == Husband);

        // The 3 covered participants still see the uncovered outsider.
        Assert.Equal(3, result.Facts.Count);
        Assert.All(result.Facts, fact => Assert.Equal(Husband, fact.Args[SightingWriter.TargetArg]));
        Assert.Contains(result.Facts, fact => (string)fact.Args[SightingWriter.ObserverArg] == Wife);
        Assert.Contains(result.Facts, fact => (string)fact.Args[SightingWriter.ObserverArg] == ManA);
        Assert.Contains(result.Facts, fact => (string)fact.Args[SightingWriter.ObserverArg] == ManB);
    }

    [Fact]
    public void WatcherPov_LetsConcealedHusbandSeeUncoveredTrio_AndHidesCoveredTrioFromHim()
    {
        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, DramaRoles.Wife, location: Room),
            DramaFixtures.Agent(ManA, DramaRoles.Other, location: Room),
            DramaFixtures.Agent(ManB, "other2", location: Room),
            DramaFixtures.Agent(Husband, DramaRoles.Husband, location: Room),
        };
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = ManA,
            ["other2"] = ManB,
            [DramaRoles.Husband] = Husband,
        };
        var encounter = DramaFixtures.MakeStorylet(
            "act.group.touch",
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife, order: 0),
                DramaFixtures.Role(DramaRoles.Other, order: 1),
                DramaFixtures.Role("other2", order: 2),
            ],
            effects:
            [
                "fact('intimacy-step', {a: wife, b: other, code: '2a', scene: world.scene.number}, channel: 'Private')",
            ]);
        var husbandConcealed = DramaFixtures.MakeFact(
            "f-concealed-ken",
            ConcealmentState.AgentConcealmentFactType,
            1200,
            ("agent", Husband),
            ("cover", "dark"));

        // Uncovered trio: the concealed husband watches them.
        var uncoveredState = DramaFixtures.State(agents: agents, facts: [husbandConcealed]);
        Assert.Equal(
            Husband,
            WatcherPov.AgentId(uncoveredState, Room, encounter, bindings, ConcealmentState.InForce(uncoveredState)));

        // Legacy 2-person cover only hides Wife + ManA, leaving ManB visible to the watcher.
        var twoPersonCover = DramaFixtures.MakeFact(
            "f-cover-2",
            ConcealmentState.DyadCoverFactType,
            1201,
            ("a", Wife),
            ("b", ManA),
            ("kind", "sofa"));
        var twoPersonState = DramaFixtures.State(agents: agents, facts: [husbandConcealed, twoPersonCover]);
        Assert.Equal(
            Husband,
            WatcherPov.AgentId(twoPersonState, Room, encounter, bindings, ConcealmentState.InForce(twoPersonState)));

        // 3-person cover with participants hides ALL 3 from the concealed husband.
        var threePersonCover = DramaFixtures.MakeFact(
            "f-cover-3",
            ConcealmentState.DyadCoverFactType,
            1202,
            ("a", Wife),
            ("b", ManA),
            ("participants", $"{Wife};{ManA};{ManB}"),
            ("kind", "sofa"));
        var coveredState = DramaFixtures.State(agents: agents, facts: [husbandConcealed, threePersonCover]);
        Assert.Null(
            WatcherPov.AgentId(coveredState, Room, encounter, bindings, ConcealmentState.InForce(coveredState)));
    }

    [Fact]
    public void LegacyDyadCoverAndSingleAgentConcealed_RemainUnchanged()
    {
        var dyadCover = DramaFixtures.MakeFact(
            "f-dyad",
            ConcealmentState.DyadCoverFactType,
            1200,
            ("a", Wife),
            ("b", ManA),
            ("kind", "table")) with { StepIndex = 1 };

        var watcherConcealed = DramaFixtures.MakeFact(
            "f-watch",
            ConcealmentState.AgentConcealmentFactType,
            1201,
            ("agent", Husband),
            ("cover", "curtain")) with { StepIndex = 2 };

        var atStep1 = ConcealmentState.InForce([dyadCover, watcherConcealed], beatIndex: 1);
        Assert.True(atStep1.IsConcealed(Wife));
        Assert.True(atStep1.IsConcealed(ManA));
        Assert.False(atStep1.IsConcealed(ManB));
        Assert.False(atStep1.IsConcealed(Husband));
        Assert.True(atStep1.SharesGroupWith(Wife, ManA));
        Assert.False(atStep1.SharesGroupWith(Wife, ManB));
        Assert.Equal("table", atStep1.CoverOf(Wife));

        var atStep2 = ConcealmentState.InForce([dyadCover, watcherConcealed], beatIndex: 2);
        Assert.True(atStep2.IsConcealed(Husband));
        Assert.Equal("curtain", atStep2.CoverOf(Husband));
        Assert.False(atStep2.SharesGroupWith(Husband, Wife));
        Assert.False(atStep2.Perceives(Husband, Wife));
        Assert.False(atStep2.Perceives(Wife, Husband));

        var dyadRelease = DramaFixtures.MakeFact(
            "f-dyad-release",
            ConcealmentState.DyadCoverFactType,
            1202,
            ("a", Wife),
            ("b", ManA),
            ("kind", "none")) with { StepIndex = 3 };

        var atStep3 = ConcealmentState.InForce([dyadCover, watcherConcealed, dyadRelease], beatIndex: 3);
        Assert.False(atStep3.IsConcealed(Wife));
        Assert.False(atStep3.IsConcealed(ManA));
        Assert.True(atStep3.IsConcealed(Husband));
        Assert.True(atStep3.Perceives(Husband, Wife));
    }

    [Fact]
    public void CoverFactTypePackEntry_DeclaresOptionalParticipantsTextArg()
    {
        var file = Path.Combine(
            TestRepositoryRoot.Find(),
            "content",
            "drama",
            CatalogKinds.FactType,
            "cover.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
        var payload = Assert.IsType<FactType>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

        var participants = Assert.Single(payload.Args, arg => arg.Name == ConcealmentState.ParticipantsArg);
        Assert.Equal(FactArgType.Text, participants.Type);
        Assert.False(participants.Required);
    }
}
