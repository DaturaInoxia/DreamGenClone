using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 4 (amended a second time 2026-11-10): a <c>Depart</c> with no destination is not an
/// exit from the story.
/// <para>
/// THE DEFECT: session <c>3b52193b-96f6-4dd5-a29e-4a307195c101</c>'s prologue said "they left the room / went up",
/// extraction emitted <c>left</c> with no <c>loc</c>, and the old rule read that as off stage. Becky and Ken were
/// <c>LocationId</c> null from step 2 onward, 82 of about 116 candidates failed eligibility with <c>presence:scene</c>,
/// and nine of twelve committed beats were ambient/world because nothing else could be cast. No error, no warning.
/// </para>
/// <para>
/// The amended semantics pinned here: a resolvable destination moves and is adjacency-checked; a missing destination
/// (<c>DRAMA-PRES-006</c>) or one that does not resolve to a declared place moves nobody; and going off stage requires
/// the explicit reserved destination <c>off-stage</c>. Nothing sets a null location by omission.
/// </para>
/// </summary>
public sealed class DeparturePresenceTests
{
    private const string Becky = "becky";
    private const string Ken = "ken";

    [Fact]
    public void DepartureWithNoDestination_MovesNobody_AndJournalsPres006()
    {
        var working = Working();
        var result = PresenceResolver.Apply(
            [DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky)])],
            working,
            DramaFixtures.LivingRoom,
            DramaFixtures.LocationMap(),
            (factTypeId, _) => string.Equals(factTypeId, "left", StringComparison.Ordinal) ? DepartFactType() : null);

        Assert.Empty(result.Moves);
        var rejection = Assert.Single(result.Rejections);
        Assert.Equal(PresenceCodes.DepartureWithoutDestination, rejection.Code);
        Assert.Equal("DRAMA-PRES-006", rejection.Code);
        Assert.Contains("departure from the scene's room", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("off-stage", rejection.Reason, StringComparison.Ordinal);

        // The character is still where they were; the prose stands, the state's map did not move anyone.
        Assert.Equal(DramaFixtures.LivingRoom, working[Becky]);
        Assert.Equal(DramaFixtures.LivingRoom, working[Ken]);
    }

    [Fact]
    public void DepartureWithADeclaredDestination_MovesThere_AndChecksAdjacency()
    {
        var working = Working();
        var result = PresenceResolver.Apply(
            [DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky), ("loc", DramaFixtures.Kitchen)])],
            working,
            DramaFixtures.LivingRoom,
            DramaFixtures.LocationMap(),
            (factTypeId, _) => string.Equals(factTypeId, "left", StringComparison.Ordinal) ? DepartFactType() : null);

        var move = Assert.Single(result.Moves);
        Assert.Equal(Becky, move.AgentId);
        Assert.Equal(DramaFixtures.Kitchen, move.LocationId);
        Assert.Empty(result.Rejections);
        Assert.Equal(DramaFixtures.Kitchen, working[Becky]);
    }

    [Fact]
    public void DepartureWithAnUnresolvableDestination_MovesNobody_AndNamesThePlace()
    {
        var working = Working();
        var result = PresenceResolver.Apply(
            [DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky), ("loc", "the hedge maze")])],
            working,
            DramaFixtures.LivingRoom,
            DramaFixtures.LocationMap(),
            (factTypeId, _) => string.Equals(factTypeId, "left", StringComparison.Ordinal) ? DepartFactType() : null);

        Assert.Empty(result.Moves);
        var rejection = Assert.Single(result.Rejections);
        Assert.Equal("DRAMA-PRES-002", rejection.Code);
        Assert.Equal(DramaFixtures.LivingRoom, working[Becky]);
    }

    [Fact]
    public void DepartureWithAnUnreachableDestination_MovesNobody()
    {
        // The attic is declared but sits on no adjacency: the route from the kitchen to it is empty.
        var locations = LocationMap.From(
        [
            new LocationDefinition(DramaFixtures.LivingRoom, "Living room", null, 40m, [DramaFixtures.Kitchen], "a room"),
            new LocationDefinition(DramaFixtures.Kitchen, "Kitchen", null, 15m, [DramaFixtures.LivingRoom], "a room"),
            new LocationDefinition("attic", "Attic", null, 80m, [], "a place with no way in"),
        ]);
        var working = new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            [Becky] = DramaFixtures.Kitchen,
            [Ken] = DramaFixtures.LivingRoom,
        };

        var result = PresenceResolver.Apply(
            [DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky), ("loc", "attic")])],
            working,
            DramaFixtures.LivingRoom,
            locations,
            (factTypeId, _) => string.Equals(factTypeId, "left", StringComparison.Ordinal) ? DepartFactType() : null);

        Assert.Empty(result.Moves);
        Assert.Equal("DRAMA-PRES-004", Assert.Single(result.Rejections).Code);
        Assert.Equal(DramaFixtures.Kitchen, working[Becky]);
    }

    [Fact]
    public void DepartureToTheExplicitOffStageDestination_TakesTheCharacterOffStage()
    {
        var working = Working();
        var result = PresenceResolver.Apply(
            [DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky), ("loc", "Off-Stage")])],
            working,
            DramaFixtures.LivingRoom,
            DramaFixtures.LocationMap(),
            (factTypeId, _) => string.Equals(factTypeId, "left", StringComparison.Ordinal) ? DepartFactType() : null);

        var move = Assert.Single(result.Moves);
        Assert.Equal(Becky, move.AgentId);
        Assert.Null(move.LocationId);
        Assert.Empty(result.Rejections);
        Assert.Null(working[Becky]);
    }

    /// <summary>
    /// The commit half, through the real committer: the bare departure is refused with <c>DRAMA-PRES-006</c>, no move
    /// is journaled, the fact still commits, and replaying the journaled delta reproduces the state hash exactly.
    /// </summary>
    [Fact]
    public void Committer_RefusesADestinationlessDeparture_JournalsPres006_AndReplaysIdentically()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Becky, "wife"),
                DramaFixtures.Agent(Ken, "husband"),
            ]);
        var storylet = DramaFixtures.MakeStorylet(
            "beat.one",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            effects: []);
        var fact = DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky)]);

        var result = StateCommitter.Commit(
            new CommitInput(
                state,
                DramaFixtures.Plan("beat.one", sceneLocationId: DramaFixtures.LivingRoom),
                storylet,
                [new FactTypeEntry("left", DepartFactType())],
                [],
                [storylet],
                [],
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                Privacy(),
                DramaFixtures.LocationMap(),
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                DramaFixtures.LivingRoom,
                DramaFixtures.FactIds()),
            [fact]);

        Assert.Empty(result.Moves);
        var rejection = Assert.Single(result.PresenceRejections);
        Assert.Equal(PresenceCodes.DepartureWithoutDestination, rejection.Code);
        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents[Becky].LocationId);
        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents[Ken].LocationId);
        Assert.Contains(result.State.Facts, committed => string.Equals(committed.FactId, "f:1", StringComparison.Ordinal));

        var replayed = StateCommitter.ApplyDelta(
            state,
            new StateDelta(
                result.DimensionUpdates,
                result.NewFacts,
                result.BeliefUpdates,
                [],
                result.Cooldowns,
                result.Moves),
            result.State.StepIndex,
            result.State.Clock.Minute,
            result.Arcs,
            result.Completion,
            []);
        Assert.Equal(StateHasher.Compute(result.State), StateHasher.Compute(replayed));
        Assert.Equal(DramaFixtures.LivingRoom, replayed.Agents[Becky].LocationId);
    }

    /// <summary>
    /// The other half through the real committer: an EXPLICIT off-stage departure still takes the character off stage,
    /// journals the move, and replay reproduces the null location from the journaled delta.
    /// </summary>
    [Fact]
    public void Committer_ExplicitOffStageDeparture_StillGoesOffStage_AndReplaysIdentically()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Becky, "wife"),
                DramaFixtures.Agent(Ken, "husband"),
            ]);
        var storylet = DramaFixtures.MakeStorylet(
            "beat.one",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            effects: []);
        var fact = DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky), ("loc", "off-stage")]);

        var result = StateCommitter.Commit(
            new CommitInput(
                state,
                DramaFixtures.Plan("beat.one", sceneLocationId: DramaFixtures.LivingRoom),
                storylet,
                [new FactTypeEntry("left", DepartFactType())],
                [],
                [storylet],
                [],
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                Privacy(),
                DramaFixtures.LocationMap(),
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                DramaFixtures.LivingRoom,
                DramaFixtures.FactIds()),
            [fact]);

        var move = Assert.Single(result.Moves);
        Assert.Equal(Becky, move.AgentId);
        Assert.Null(move.LocationId);
        Assert.Empty(result.PresenceRejections);
        Assert.Null(result.State.Agents[Becky].LocationId);
        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents[Ken].LocationId);

        var replayed = StateCommitter.ApplyDelta(
            state,
            new StateDelta(
                result.DimensionUpdates,
                result.NewFacts,
                result.BeliefUpdates,
                [],
                result.Cooldowns,
                result.Moves),
            result.State.StepIndex,
            result.State.Clock.Minute,
            result.Arcs,
            result.Completion,
            []);
        Assert.Equal(StateHasher.Compute(result.State), StateHasher.Compute(replayed));
        Assert.Null(replayed.Agents[Becky].LocationId);
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 16.1 rule 4, fourth amendment (2026-11-17): a PROSE-originated off-stage destination for a
    /// PRINCIPAL is refused with <c>DRAMA-PRES-007</c>. Nobody moves, the fact still commits, and replaying the journaled
    /// delta reproduces the state hash exactly - the refusal is a journaled deviation like every other
    /// <c>DRAMA-PRES-*</c> rejection, not a failed step.
    /// </summary>
    [Fact]
    public void Committer_RefusesAProseOffStageDepartureForAPrincipal_JournalsPres007_AndReplaysIdentically()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Becky, "wife"),
                DramaFixtures.Agent(Ken, "husband"),
            ]);
        var storylet = DramaFixtures.MakeStorylet(
            "beat.one",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            effects: []);
        var fact = DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky), ("loc", "off-stage")])
            with { Provenance = FactProvenance.Prose };

        var result = StateCommitter.Commit(
            new CommitInput(
                state,
                DramaFixtures.Plan("beat.one", sceneLocationId: DramaFixtures.LivingRoom),
                storylet,
                [new FactTypeEntry("left", DepartFactType())],
                [],
                [storylet],
                [],
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                Privacy(),
                DramaFixtures.LocationMap(),
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                DramaFixtures.LivingRoom,
                DramaFixtures.FactIds()),
            [fact]);

        Assert.Empty(result.Moves);
        var rejection = Assert.Single(result.PresenceRejections);
        Assert.Equal("DRAMA-PRES-007", rejection.Code);
        Assert.Equal(PresenceCodes.ProsePrincipalOffStage, rejection.Code);
        Assert.Contains("prose may not take a principal off stage", rejection.Reason, StringComparison.Ordinal);
        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents[Becky].LocationId);
        Assert.Contains(result.State.Facts, committed => string.Equals(committed.FactId, "f:1", StringComparison.Ordinal));

        var replayed = StateCommitter.ApplyDelta(
            state,
            new StateDelta(
                result.DimensionUpdates,
                result.NewFacts,
                result.BeliefUpdates,
                [],
                result.Cooldowns,
                result.Moves),
            result.State.StepIndex,
            result.State.Clock.Minute,
            result.Arcs,
            result.Completion,
            []);
        Assert.Equal(StateHasher.Compute(result.State), StateHasher.Compute(replayed));
        Assert.Equal(DramaFixtures.LivingRoom, replayed.Agents[Becky].LocationId);
    }

    /// <summary>
    /// A prose exit for a BACKGROUND character stays legal: the host may leave the page without ending the story. The
    /// fourth amendment is about the principals the story is told through, and the decision is reported with the fix.
    /// </summary>
    [Fact]
    public void Committer_AllowsAProseOffStageDepartureForABackgroundCharacter()
    {
        const string Host = "host";
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Becky, "wife"),
                DramaFixtures.Agent(Host, "background", principal: false),
            ]);
        var storylet = DramaFixtures.MakeStorylet(
            "beat.one",
            roles: [DramaFixtures.Role("wife")],
            effects: []);
        var fact = DramaFixtures.MakeFact("f:1", "left", args: [("a", Host), ("loc", "off-stage")])
            with { Provenance = FactProvenance.Prose };

        var result = StateCommitter.Commit(
            new CommitInput(
                state,
                DramaFixtures.Plan("beat.one", sceneLocationId: DramaFixtures.LivingRoom),
                storylet,
                [new FactTypeEntry("left", DepartFactType())],
                [],
                [storylet],
                [],
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                Privacy(),
                DramaFixtures.LocationMap(),
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                DramaFixtures.LivingRoom,
                DramaFixtures.FactIds()),
            [fact]);

        var move = Assert.Single(result.Moves);
        Assert.Equal(Host, move.AgentId);
        Assert.Null(move.LocationId);
        Assert.Empty(result.PresenceRejections);
        Assert.Null(result.State.Agents[Host].LocationId);
        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents[Becky].LocationId);
    }

    /// <summary>
    /// An OPERATOR-authored exit for a principal stays legal: the fourth amendment refuses MODEL prose, not a human
    /// explicitly steering the story (A-29). Engine/effect facts are covered by the existing off-stage committer test.
    /// </summary>
    [Fact]
    public void Committer_AllowsAnOperatorOffStageDepartureForAPrincipal()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Becky, "wife"),
                DramaFixtures.Agent(Ken, "husband"),
            ]);
        var storylet = DramaFixtures.MakeStorylet(
            "beat.one",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            effects: []);
        var fact = DramaFixtures.MakeFact("f:1", "left", args: [("a", Becky), ("loc", "off-stage")])
            with { Provenance = FactProvenance.Operator };

        var result = StateCommitter.Commit(
            new CommitInput(
                state,
                DramaFixtures.Plan("beat.one", sceneLocationId: DramaFixtures.LivingRoom),
                storylet,
                [new FactTypeEntry("left", DepartFactType())],
                [],
                [storylet],
                [],
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                Privacy(),
                DramaFixtures.LocationMap(),
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                DramaFixtures.LivingRoom,
                DramaFixtures.FactIds()),
            [fact]);

        var move = Assert.Single(result.Moves);
        Assert.Equal(Becky, move.AgentId);
        Assert.Null(move.LocationId);
        Assert.Empty(result.PresenceRejections);
        Assert.Null(result.State.Agents[Becky].LocationId);
    }

    private static SortedDictionary<string, string?> Working()
        => new(StringComparer.Ordinal)
        {
            [Becky] = DramaFixtures.LivingRoom,
            [Ken] = DramaFixtures.LivingRoom,
        };

    private static SortedDictionary<string, decimal> Privacy()
        => new(StringComparer.Ordinal)
        {
            [DramaFixtures.LivingRoom] = 40m,
            [DramaFixtures.Kitchen] = 15m,
            [DramaFixtures.Garden] = 80m,
        };

    private static FactType DepartFactType()
        => new(
            FactCategory.LoadBearing,
            FactObservability.Observable,
            OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("loc", FactArgType.Location, false)],
            [],
            [],
            true,
            "A character leaves for the named place; 'off-stage' is the explicit exit.",
            PresenceEffect: PresenceEffect.Depart);
}
