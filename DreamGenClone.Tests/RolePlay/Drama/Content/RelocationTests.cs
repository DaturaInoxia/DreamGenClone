using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Tests.RolePlay.Drama.Director;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// ITERATION 3 (2026-11-19): the escalation has to GO somewhere private.
/// <para>
/// Measured blocker, session <c>e7df8a76</c> (nymphomaniac, 25 beats): the ladder climbed 1a-1e, but every intimacy beat
/// rendered at rung 2-3 and the prose stayed sensual. The cause is heat and heat is dominated by privacy: beat 20 had
/// arousal 49.6, three prior rungs and band <c>[2,4]</c>, but <c>location.privacy</c> was <b>20</b> (the living room),
/// so heat was 0.69 and the rung 3; the same state in the guest room (75) is heat &lt; 0.86 and rung 4. 18 of 25 beats
/// were in the living room: nothing in the content ever asked the pair to leave it.
/// </para>
/// <para>
/// The fix is <c>Storylet.relocation: "private"</c>: a scenario-relative declared destination
/// (<see cref="StoryletRelocations.Private"/>) resolved against the scenario's authored locations, with the beat's own
/// movement recorded as <c>ArrivedAgentIds</c> and staged by the contract. These tests pin the mechanism, the pick, the
/// movement, the contract clause, and the ladder's threshold - not a rung or a heat number.
/// </para>
/// </summary>
public sealed class RelocationTests
{
    // ── the ladder threshold ────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// 1a (pre-touch tension) is the only rung that stays where they are: a relocation on it would move a wife whose line
    /// still holds, before she has decided anything. From 1b (first contact through fabric, iteration 8) every rung takes
    /// the pair somewhere private, so a refused first kiss happens IN private rather than forfeiting the night.
    /// </summary>
    [Theory(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    [InlineData("1a", false)]
    [InlineData("1b", true)]
    [InlineData("1c", true)]
    [InlineData("1g", true)]
    [InlineData("2a", true)]
    
    [InlineData("4d", true)]
    [InlineData("8g", true)]
    public void Ladder_RelocatesFromTheFirstContactOnward(string code, bool relocates)
    {
        var payload = Payload("ladder." + code);

        if (relocates)
        {
            // S4b: the ladder declares the CONDITIONAL policy, not the unconditional one. It relocates from a place
            // that is not private enough and stays in one that is (see the PrivateIfNeeded tests below).
            Assert.Equal(StoryletRelocations.PrivateIfNeeded, payload.Relocation);
            return;
        }

        Assert.Null(payload.Relocation);
    }

    /// <summary>
    /// The relocation REPLACES the gather effect from the threshold up: it takes both of them to the same place, so the
    /// old <c>move_to('other', 'wife')</c> would be a second movement of the same character in the same beat (two
    /// journaled moves for one walk). Below the threshold - 1a only since iteration 8 - the gather is still what keeps the
    /// ladder playable.
    /// </summary>
    [Theory(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    [InlineData("1a", 1)]
    [InlineData("1b", 0)]
    [InlineData("1c", 0)]
    [InlineData("5a", 0)]
    [InlineData("8g", 0)]
    public void Ladder_GathersBelowTheThresholdAndRelocatesFromIt(string code, int gatherEffects)
    {
        var payload = Payload("ladder." + code);

        Assert.Equal(
            gatherEffects,
            payload.Effects.Count(effect => effect.Contains("move_to('other', 'wife')", StringComparison.Ordinal)));
    }

    // ── the destination pick ───────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The destination is chosen by PRIVACY, from the places the scenario authors: the highest authored privacy wins.
    /// The scenario is never hard-coded into the content (the ladder is <c>Global</c>), so a party with a guest room and
    /// a campground with trailers each get their own most private place.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void MostPrivate_IsTheHighestAuthoredPrivacy()
    {
        var map = LocationMap.From(DramaFixtures.Locations());

        // The fixture declares living-room 40, kitchen 15, garden 80.
        Assert.Equal(DramaFixtures.Garden, map.MostPrivate(DramaFixtures.LivingRoom, "test").Id);
        Assert.Equal(80m, map.MostPrivate(DramaFixtures.LivingRoom, "test").Privacy);
    }

    /// <summary>
    /// A privacy tie is broken by the walk: from the living room the adjacent private place beats the one on the far side
    /// of the house. The room they are in also wins its own tie (distance 0), so a pair already somewhere private is not
    /// walked out of it.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void MostPrivate_BreaksAPrivacyTieByTheShortestWalk()
    {
        var map = LocationMap.From(
        [
            new LocationDefinition("living-room", "Living room", null, 20m, ["hallway"], "The party."),
            new LocationDefinition("hallway", "Hallway", null, 10m, ["living-room", "den", "far-den"], "The spine."),
            new LocationDefinition("far-den", "Far den", null, 90m, ["hallway"], "A den at the back."),
            new LocationDefinition("den", "Den", null, 90m, ["hallway"], "A den off the hall."),
        ]);

        // Both dens are 90; from the hall the nearer one is picked only by distance when privacy ties, and both are one
        // step, so the ordinal id decides - which is deterministic.
        Assert.Equal("den", map.MostPrivate("hallway", "test").Id);

        // From inside the far den, the place they are in wins the tie (distance 0).
        Assert.Equal("far-den", map.MostPrivate("far-den", "test").Id);
    }

    // ── selection: scene and arrivals ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// A relocating beat's recorded scene is the private place, and BOTH bound roles are recorded as arrived - the plan's
    /// <c>ArrivedAgentIds</c> is what the committer moves and what the contract stages (ARCHITECTURE-V2 section 16.1
    /// rule 3). The beat is therefore never a silent teleport.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Selection_RelocationRecordsThePrivateSceneAndBothArrivals()
    {
        var storylet = Relocating();

        var result = Select(storylet, dramaFixturesAgentsIn(DramaFixtures.LivingRoom));

        Assert.Equal(DramaFixtures.Garden, result.SceneLocationId);
        Assert.Equal(
            new[] { "becky", "dean" },
            result.ArrivedAgentIds.OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }

    /// <summary>A pair who are already in the private place are not "arrived": nothing moved, so nothing is staged.</summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Selection_RelocationFromThePrivatePlace_RecordsNoArrival()
    {
        var result = Select(Relocating(), dramaFixturesAgentsIn(DramaFixtures.Garden));

        Assert.Equal(DramaFixtures.Garden, result.SceneLocationId);
        Assert.Empty(result.ArrivedAgentIds);
    }

    // ── S4b: a relocation only when the place is not good enough ──────────────────────────────────────────────────

    /// <summary>
    /// S4b (2026-11-20). <c>private-if-needed</c> is SUPPRESSED when the place the beat starts in is already private
    /// enough: the scene is the initiator's place, nobody is walked anywhere, and the other bound role is still brought
    /// to her through the suppressed policy's gather. This is the measured S4 defect's fix: a rung in the guest room
    /// (75) no longer walks the pair out to the garden, so a scene the watcher can plausibly witness stays in place.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Selection_PrivateIfNeeded_StaysInThePrivatePlaceAndGathersTheOther()
    {
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
            DramaFixtures.Agent("dean", "other", location: DramaFixtures.LivingRoom),
        };

        var result = Select(ConditionalRelocating(), agents);

        Assert.Equal(DramaFixtures.Garden, result.SceneLocationId);
        Assert.Equal(
            new[] { "dean" },
            result.ArrivedAgentIds.OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// ...and it still relocates when it must: a pair in the living room (privacy 40, below the engine's private band
    /// edge of 67) are taken to the scenario's most private declared place, both recorded as arrived.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Selection_PrivateIfNeeded_RelocatesFromAPublicPlace()
    {
        var result = Select(ConditionalRelocating(), dramaFixturesAgentsIn(DramaFixtures.LivingRoom));

        Assert.Equal(DramaFixtures.Garden, result.SceneLocationId);
        Assert.Equal(
            new[] { "becky", "dean" },
            result.ArrivedAgentIds.OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }

    /// <summary>
    /// The threshold is the engine's own three-band partition's private edge (>= 67), not a new number: 66 is not
    /// private enough, 67 is. An absent or undeclared place is never enough (the caller then relocates).
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void PrivateEnough_IsTheEnginePrivateBandEdge()
    {
        var map = LocationMap.From(
        [
            new LocationDefinition("low", "Low", null, 66m, [], "Just under the edge."),
            new LocationDefinition("edge", "Edge", null, 67m, [], "The edge."),
            new LocationDefinition("guest", "Guest", null, 75m, [], "A guest room."),
        ]);

        Assert.Equal(67m, LocationMap.PrivateEnoughPrivacy);
        Assert.False(map.IsPrivateEnough("low"));
        Assert.True(map.IsPrivateEnough("edge"));
        Assert.True(map.IsPrivateEnough("guest"));
        Assert.False(map.IsPrivateEnough(null));
        Assert.False(map.IsPrivateEnough("undeclared"));
    }

    /// <summary>
    /// The two policies differ on exactly the condition: `private` is unconditional and still walks a pair out of a
    /// place that is private enough, while `private-if-needed` stays. This is what keeps `private` available for
    /// content that really means "always" (the ladder no longer does).
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Private_IsUnconditional_WhenPrivateIfNeededWouldStay()
    {
        var map = LocationMap.From(
        [
            new LocationDefinition("den", "Den", null, 70m, ["garden"], "Already private."),
            new LocationDefinition("garden", "Garden", null, 80m, ["den"], "The most private."),
        ]);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };
        var agents = new[]
        {
            DramaFixtures.Agent("becky", "wife", location: "den"),
            DramaFixtures.Agent("dean", "other", location: "den"),
        };
        var unconditional = DramaFixtures.MakeStorylet(
            "test.unconditional",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other)",
            relocation: StoryletRelocations.Private);
        var conditional = DramaFixtures.MakeStorylet(
            "test.conditional",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other)",
            relocation: StoryletRelocations.PrivateIfNeeded);

        Assert.Equal(
            "garden",
            ScenePlacement.TryResolve(unconditional.Payload, bindings, agents, map, "test.unconditional"));
        Assert.Equal(
            "den",
            ScenePlacement.TryResolve(conditional.Payload, bindings, agents, map, "test.conditional"));

        // The suppressed policy still brings the other role to her; the unconditional one moves both to the new place.
        Assert.Contains(
            ScenePlacement.Movements(conditional.Payload, "den", relocationApplied: false),
            movement => movement.Role == "other" && movement.Kind == DeclaredMovementKind.ToRole);
        Assert.Equal(
            ["wife", "other"],
            ScenePlacement
                .Movements(unconditional.Payload, "garden", relocationApplied: true)
                .Where(movement => movement.Kind == DeclaredMovementKind.ToLocation)
                .Select(movement => movement.Role)
                .ToArray());
    }

    // ── commit: the movement is applied with the beat ──────────────────────────────────────────────────────────────

    /// <summary>
    /// The committer applies the plan's recorded arrivals with the beat, on the same journaled <c>moves</c> path as a
    /// <c>move(...)</c> effect. Without this the scene and the state's map would diverge - exactly the defect session
    /// <c>2922374f</c> established rule 1 against.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Commit_RelocationMovesBothAgentsToTheRecordedPlace()
    {
        var storylet = Relocating();
        var plan = DramaFixtures.Plan(
            storylet.Id,
            sceneLocationId: DramaFixtures.Garden,
            arrivedAgentIds: ["becky", "dean"]);

        var result = StateCommitter.Commit(new CommitInput(
            DramaFixtures.State(agents: dramaFixturesAgentsIn(DramaFixtures.LivingRoom)),
            plan,
            storylet,
            [],
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 40m,
                [DramaFixtures.Garden] = 80m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.Garden,
            DramaFixtures.FactIds()));

        Assert.Equal(DramaFixtures.Garden, result.State.Agents["becky"].LocationId);
        Assert.Equal(DramaFixtures.Garden, result.State.Agents["dean"].LocationId);
        Assert.Contains(result.Moves, move => move.AgentId == "becky" && move.LocationId == DramaFixtures.Garden);
        Assert.Contains(result.Moves, move => move.AgentId == "dean" && move.LocationId == DramaFixtures.Garden);
    }

    /// <summary>A beat that declares no relocation moves nobody: the mechanism is opt-in per storylet.</summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Commit_WithoutARelocation_MovesNobody()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "test.plain",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            preconditions: "true");
        var plan = DramaFixtures.Plan(
            storylet.Id,
            sceneLocationId: DramaFixtures.LivingRoom,
            arrivedAgentIds: ["becky", "dean"]);

        var result = StateCommitter.Commit(new CommitInput(
            DramaFixtures.State(agents: dramaFixturesAgentsIn(DramaFixtures.LivingRoom)),
            plan,
            storylet,
            [],
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = 40m },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents["becky"].LocationId);
        Assert.DoesNotContain(result.Moves, move => move.AgentId == "becky");
    }

    // ── the contract: the walk is staged, by name ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// A relocating beat asks the writer to stage the LEAVING and the walk to the place by name, for every position the
    /// beat moves. It replaces the generic "X comes into this scene" clause: a relocation is a decision and a walk, and a
    /// scene that opens with the pair already alone in another room has skipped the only visible part of it.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Contract_RelocationStagesTheWalkToThePlaceByName()
    {
        var storylet = Relocating();
        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            [],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Tempo(),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky", ["dean"] = "Dean" },
            null,
            ["becky", "dean"],
            "Secluded garden"));

        Assert.Equal(2, positions.Positions.Count);
        foreach (var position in positions.Positions)
        {
            var name = position.AgentId == "becky" ? "Becky" : "Dean";
            Assert.Contains(
                position.Contract.MustInclude,
                clause => clause.Contains(name, StringComparison.Ordinal)
                    && clause.Contains("goes to Secluded garden", StringComparison.Ordinal)
                    && clause.Contains("show the leaving", StringComparison.Ordinal));
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("comes into this scene", StringComparison.Ordinal));
        }
    }

    /// <summary>A beat that does NOT relocate keeps the tick's plain arrival clause (the gather case is unchanged).</summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Contract_NonRelocatingArrival_KeepsThePlainArrivalClause()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "test.gather",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            effects: ["move_to('other', 'wife')"],
            preconditions: "true");

        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            [],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Tempo(),
            "tempo.steady",
            2,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky", ["dean"] = "Dean" },
            null,
            ["dean"],
            "Living room"));

        var dean = positions.Positions.Single(position => position.AgentId == "dean");
        Assert.Contains(
            dean.Contract.MustInclude,
            clause => clause.Contains("Dean comes into this scene", StringComparison.Ordinal));
        var becky = positions.Positions.Single(position => position.AgentId == "becky");
        Assert.DoesNotContain(
            becky.Contract.MustInclude,
            clause => clause.Contains("comes into this scene", StringComparison.Ordinal));
    }

    /// <summary>
    /// S4b: a `private-if-needed` policy the place already satisfied is NOT a walk. The other role's arrival in the
    /// room they were already in gets the plain "he comes to her" clause, never the relocation clause that names the
    /// place and asks for the leaving and the walk (which would tell the writer they left a room they never left).
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Contract_SuppressedPrivateIfNeeded_KeepsThePlainArrivalClause()
    {
        var storylet = ConditionalRelocating();
        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            [],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Tempo(),
            "tempo.steady",
            3,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky", ["dean"] = "Dean" },
            null,
            ["dean"],
            "Guest room",
            RelocationApplied: false));

        var dean = positions.Positions.Single(position => position.AgentId == "dean");
        Assert.Contains(
            dean.Contract.MustInclude,
            clause => clause.Contains("Dean comes into this scene", StringComparison.Ordinal));
        Assert.DoesNotContain(
            dean.Contract.MustInclude,
            clause => clause.Contains("goes to Guest room", StringComparison.Ordinal));
    }

    // ── the schema ────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>An unknown relocation is rejected by name, never silently ignored (an ignored one would stage the beat
    /// at the initiator's place and the privacy fix would vanish without a warning).</summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Validator_RejectsAnUnknownRelocation()
    {
        var json = RelocationJson("\"somewhere\"");

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "test.relocation", json));

        Assert.Contains("relocation", error.Message, StringComparison.Ordinal);
        Assert.Contains("somewhere", error.Message, StringComparison.Ordinal);
    }

    /// <summary>One beat has one declared destination: a place id and a policy together are contradictory content.</summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Validator_RejectsALocationAndARelocationTogether()
    {
        var json = RelocationJson("\"private\"", location: "\"guest-room\"");

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "test.relocation", json));

        Assert.Contains("either 'location'", error.Message, StringComparison.Ordinal);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void Validator_AcceptsThePrivateRelocation()
    {
        var json = RelocationJson("\"private\"");

        var payload = Assert.IsType<Storylet>(
            PayloadSchemaValidator.Validate(CatalogKinds.Storylet, "test.relocation", json));

        Assert.Equal(StoryletRelocations.Private, payload.Relocation);
        Assert.Null(payload.Location);
    }

    // ── the real content, end to end ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The real pack's <c>ladder.1d</c> - the second relocating rung - selected and committed against the fixture
    /// scenario: the beat's recorded scene is the most private declared place (the garden, 80), both bound roles are
    /// recorded as arrived, and the commit moves them there. This is the exact content+engine path the live session
    /// exercises, without a model in the loop, so the mechanism is proven even when a night's draw never reaches 1d.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void RealLadderRung_SelectedAndCommitted_RelocatesThePairToThePrivatePlace()
    {
        var storylet = StoryletEntryOf("ladder.1d");
        var agents = new[]
        {
            withReceptivity(DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom)),
            withReceptivity(DramaFixtures.Agent("dean", "other", location: DramaFixtures.LivingRoom)),
        };
        var state = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:1c",
                    "intimacy-step",
                    clockMinute: 120,
                    args: [("a", (object)"becky"), ("b", (object)"dean"), ("code", (object)"1c")]),
            ],
            clockMinute: 300);

        var result = Select(storylet, [.. agents], state);

        Assert.Equal(DramaFixtures.Garden, result.SceneLocationId);
        Assert.Equal(2, result.ArrivedAgentIds.Count);

        var plan = DramaFixtures.Plan(
            storylet.Id,
            sceneLocationId: result.SceneLocationId,
            arrivedAgentIds: result.ArrivedAgentIds);

        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            [FactTypeEntryOf("intimacy-step")],
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 40m,
                [DramaFixtures.Kitchen] = 15m,
                [DramaFixtures.Garden] = 80m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.LivingRoom,
            DramaFixtures.FactIds()));

        Assert.Equal(DramaFixtures.Garden, commit.State.Agents["becky"].LocationId);
        Assert.Equal(DramaFixtures.Garden, commit.State.Agents["dean"].LocationId);
        Assert.Contains(commit.Moves, move => move.LocationId == DramaFixtures.Garden);
        Assert.Contains(commit.NewFacts, fact => fact.FactTypeId == "intimacy-step"
            && string.Equals(fact.Args["code"] as string, "1d", StringComparison.Ordinal));
    }

    /// <summary>
    /// The same real rung, but the pair START in the private place: S4b's conditional policy keeps the beat there. Only
    /// the other man is moved (gathered to her); the wife is not walked out of a room that already suffices, which is
    /// exactly the scene a concealed watcher in that room can witness.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void RealLadderRung_InAnAlreadyPrivatePlace_StaysAndGathersOnlyTheOther()
    {
        var storylet = StoryletEntryOf("ladder.1d");
        var agents = new[]
        {
            withReceptivity(DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden)),
            withReceptivity(DramaFixtures.Agent("dean", "other", location: DramaFixtures.LivingRoom)),
        };
        var state = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact(
                    "test:1c",
                    "intimacy-step",
                    clockMinute: 120,
                    args: [("a", (object)"becky"), ("b", (object)"dean"), ("code", (object)"1c")]),
            ],
            clockMinute: 300);

        var result = Select(storylet, [.. agents], state);

        Assert.Equal(DramaFixtures.Garden, result.SceneLocationId);
        Assert.Equal(new[] { "dean" }, result.ArrivedAgentIds);

        var plan = DramaFixtures.Plan(
            storylet.Id,
            sceneLocationId: result.SceneLocationId,
            arrivedAgentIds: result.ArrivedAgentIds);
        var commit = StateCommitter.Commit(new CommitInput(
            state,
            plan,
            storylet,
            [FactTypeEntryOf("intimacy-step")],
            Array.Empty<ArcRecognizerEntry>(),
            [storylet],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 40m,
                [DramaFixtures.Kitchen] = 15m,
                [DramaFixtures.Garden] = 80m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            DramaFixtures.Garden,
            DramaFixtures.FactIds()));

        Assert.Equal(DramaFixtures.Garden, commit.State.Agents["becky"].LocationId);
        Assert.Equal(DramaFixtures.Garden, commit.State.Agents["dean"].LocationId);
        Assert.DoesNotContain(commit.Moves, move => move.AgentId == "becky");
        Assert.Contains(commit.Moves, move => move.AgentId == "dean" && move.LocationId == DramaFixtures.Garden);
    }

    /// <summary>
    /// ITERATION 6 (conformance fix): the rung reads the privacy of the place the beat COMMITS in - the plan's recorded
    /// scene after any relocation - not the place the actors stood when the beat was selected (ARCHITECTURE-V2 section
    /// 16.1 rule 1). Measured defect: a ladder rung whose relocation brought the pair BACK to the garden (started in a
    /// public room, recorded garden) computed heat at the public room's privacy and rendered at rung 3 inside a
    /// privacy-90 scene. The fixture's kitchen (15) stands in for the hallway; the garden is 80 in the fixture and 90 in
    /// The Party.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void RelocationReturnBeat_ComputesHeatFromTheRecordedScene()
    {
        var storylet = Relocating();
        var state = DramaFixtures.State(agents: dramaFixturesAgentsIn(DramaFixtures.Kitchen));
        var view = DramaFixtures.View(state);

        // Where she is standing when the beat is selected: the kitchen (the fixture view's 60). The two contexts below
        // differ ONLY in the scene privacy the caller passes - the live values are the hallway's 10 and the garden's 90.
        Assert.Equal(60m, view.LocationPrivacy("becky"));

        var atTheHallway = IntensityExecutor.ReadContext(view, storylet.Payload, Bindings(), scenePrivacy: 10m);
        var atTheGarden = IntensityExecutor.ReadContext(view, storylet.Payload, Bindings(), scenePrivacy: 90m);

        Assert.Equal(10m, atTheHallway.Privacy);
        Assert.Equal(90m, atTheGarden.Privacy);
        Assert.Equal(atTheHallway.Arousal, atTheGarden.Arousal);
        Assert.Equal(atTheHallway.IntimacySteps, atTheGarden.IntimacySteps);

        // The same state, the same pair, the same history: the recorded scene is the only difference, and it is the
        // difference between a heat below the band's top and one above it.
        var hallwayHeat = IntensityExecutor.Heat(atTheHallway);
        var gardenHeat = IntensityExecutor.Heat(atTheGarden);
        Assert.True(hallwayHeat < gardenHeat, $"the recorded scene did not raise the heat: {hallwayHeat} vs {gardenHeat}");
        Assert.True(
            gardenHeat > hallwayHeat + 0.05m,
            $"the privacy difference is too small to matter: {hallwayHeat} vs {gardenHeat}");
    }

    private static IReadOnlyDictionary<string, string> Bindings()
        => new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

    // ── iteration 7: the register of the contract must match the rung ────────────────────────────────────────────

    /// <summary>
    /// ITERATION 7. A ladder rung's band spans two registers, and the instructions the writer follows are chosen FOR THE
    /// RUNG THE BEAT RENDERS AT: at rung 4 the contract must say what the act is in plain words, at rung 2 the tender
    /// hints. The measured failure this fixes: rung 4, zero explicit terms, because the tender clause won over the
    /// rung-4 directive ("the writer follows the specific instruction").
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void LadderRungContract_IsAuthoredPerRung_AndTheRung4SetIsExplicit()
    {
        var storylet = StoryletEntryOf("ladder.1c");
        var payload = storylet.Payload;

        // The band [2,4] declares the three rungs it can render at, and each register differs from the others.
        Assert.NotNull(payload.Contract.MustIncludeByRung);
        var byRung = payload.Contract.MustIncludeByRung!;
        Assert.Equal([2, 3, 4], byRung.Keys.OrderBy(key => key).ToArray());
        Assert.Equal(payload.Contract.MustInclude, byRung[2]);
        Assert.NotEqual(byRung[2], byRung[3]);
        Assert.NotEqual(byRung[3], byRung[4]);

        // The rung-4 set is explicit in plain terms, and the tender set is not (the two must not be interchangeable).
        var tender = string.Join(" ", byRung[2]);
        var explicitSet = string.Join(" ", byRung[4]);
        Assert.Contains("lips", tender, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("between her legs", explicitSet, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("between her legs", tender, StringComparison.OrdinalIgnoreCase);

        // The refused branch carries the REFUSAL, never the register phrases (the unsatisfiable-by-construction defect).
        // Iteration 9 strengthened it: the refusal now NAMES the act it forbids ("no lips meet"), so the test checks the
        // register HINTS are absent rather than the act's vocabulary - which a refusal is supposed to mention.
        var check = Assert.Single(payload.Checks);
        var refused = check.Outcomes.Single(outcome => outcome.Id == "resist");
        Assert.Empty(refused.Contract.MustNot);
        var refusal = Assert.Single(refused.Contract.MustInclude);
        Assert.Contains("does not land", refusal, StringComparison.OrdinalIgnoreCase);
        foreach (var hint in byRung.Values.SelectMany(hints => hints))
        {
            Assert.DoesNotContain(hint, refusal, StringComparison.OrdinalIgnoreCase);
        }
        var landed = check.Outcomes.Single(outcome => outcome.Id == "cross");
        // THE CHEATING GRADIENT (2026-11-23): the LANDED branch of a below-sex rung carries exactly her self-justification
        // clause (a refused rung must not be required to justify), so it is no longer empty - it is that one clause.
        Assert.Equal([BetrayalGravity.JustificationClause], landed.Contract.MustInclude);
        Assert.Empty(landed.Contract.MustNot);

        // And the storylet-level fallback is the tender set, so a rung with no declared set still says something.
        Assert.Equal(byRung[2], payload.Contract.MustInclude);
    }

    /// <summary>
    /// The contract the WRITER sees at rung 4 carries the explicit set and none of the tender clauses; at rung 2 it is the
    /// other way round. This is the behaviour the delivered prompt depends on.
    /// </summary>
    [Theory(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    [InlineData(2, "lips", "between her legs")]
    [InlineData(4, "between her legs", "hesitant")]
    public void LadderRungContract_AtRenderTime_CarriesTheSetForTheRung(int rung, string expected, string forbidden)
    {
        var storylet = StoryletEntryOf("ladder.1c");
        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            [],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Tempo(),
            "tempo.steady",
            rung,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky", ["dean"] = "Dean" },
            null,
            [],
            null));

        Assert.Equal(2, positions.Positions.Count);
        foreach (var position in positions.Positions)
        {
            var text = string.Join(" ", position.Contract.MustInclude);
            Assert.Contains(expected, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(forbidden, text, StringComparison.OrdinalIgnoreCase);

            // The exclusive-pair declaration is split across two channels (2026-11-19): the positive, satisfiable
            // half names the pair in must-include; the absence half (nobody else takes a part) is in must-not, because
            // a must-include is verified as an event and an absence can never be one.
            Assert.Contains("the intimacy is between", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Becky", text, StringComparison.Ordinal);
            Assert.Contains("Dean", text, StringComparison.Ordinal);
            Assert.DoesNotContain(
                position.Contract.MustInclude,
                clause => clause.Contains("no other character", StringComparison.OrdinalIgnoreCase));            Assert.Contains(
                position.Contract.MustNot,
                clause => clause.Contains("No other character touches either of them", StringComparison.Ordinal));
            Assert.Contains(
                position.Contract.MustNot,
                clause => clause.Contains("others may be present and may watch", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// A REFUSED crossing never receives the register set (iteration 7). It carries the refusal clause instead: the old
    /// shape - the same phrases as must-include on the beat and must-not on the refusal - told the writer to write the
    /// kiss and not to write it, which is what killed a refused ladder rung after its two repairs.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    public void RefusedCrossingRung_CarriesTheRefusalAndNoRegisterHints()
    {
        var storylet = StoryletEntryOf("ladder.1c");
        var refused = new ResolvedCheck(
            "crossing",
            OutcomeClass.Crossing,
            "becky",
            new PropensityTerms(0.5m, 1m, 0.5m),
            0.99m,
            "resist");

        var positions = ContractBuilder.Build(new ContractRequest(
            storylet,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            [refused],
            Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Tempo(),
            "tempo.steady",
            4,
            [],
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                ["becky"] = AgentControl.Engine,
                ["dean"] = AgentControl.Engine,
            },
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky", ["dean"] = "Dean" },
            null,
            [],
            null));

        var becky = positions.Positions.Single(position => position.AgentId == "becky");
        var text = string.Join(" || ", becky.Contract.MustInclude);

        // The refusal is the beat's content.
        Assert.Contains("does not land", text, StringComparison.OrdinalIgnoreCase);

        // No register clause is issued as a standalone claim: the rung-4 set appears NOWHERE as its own entry. It may
        // appear only inside a QUALIFIED attempt ("tries to ... and it does not land"), which is what the pack's other
        // crossing beats do and what makes the refusal coherent.
        var rung4 = storylet.Payload.Contract.MustIncludeByRung![4];
        foreach (var clause in rung4)
        {
            Assert.DoesNotContain(
                becky.Contract.MustInclude,
                entry => string.Equals(entry, clause, StringComparison.Ordinal));
        }

        Assert.DoesNotContain(
            becky.Contract.MustInclude,
            entry => entry.StartsWith("Hands on bare skin", StringComparison.Ordinal));
    }

    /// <summary>
    /// ITERATION 9. The refused branch NAMES what must not happen, in the rung's own register, and carries no must-not list
    /// at all - so its must-include and must-not cannot contradict, because only one of them is ever written. Measured
    /// defect: the vague refusal of iteration 7 ("the attempt IS made and it does not land ... the moment passes") let a
    /// refused <c>1c</c> be written as the kiss in three repair passes (session iter8-nymph-7 beat 12).
    /// </summary>
    [Theory(Skip = "D-132: retired-ladder fixture - relocation thresholds were rung data; the acts relocate from touch.clothed upward by the operator's warm-up decision")]
    [InlineData("ladder.1c", "lips")]
    [InlineData("ladder.2b", "button")]
    [InlineData("ladder.3a", "between her legs")]
    [InlineData("ladder.5a", "body takes")]
    public void RefusedCrossingRung_NamesTheForbiddenActInItsOwnRegister(string storyletId, string forbidden)
    {
        var payload = StoryletEntryOf(storyletId).Payload;
        var check = Assert.Single(payload.Checks);
        var refused = check.Outcomes.Single(outcome => outcome.Id == "resist");

        Assert.Empty(refused.Contract.MustNot);
        var clause = Assert.Single(refused.Contract.MustInclude);
        Assert.Contains("does not land", clause, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(forbidden, clause, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Do not write", clause, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(refused.Contract.MustNot.Intersect(refused.Contract.MustInclude, StringComparer.Ordinal));

        // The register sets belong to the LANDED path only, so none of them can appear on the refusal.
        foreach (var hints in payload.Contract.MustIncludeByRung!.Values)
        {
            Assert.DoesNotContain(hints, hint => string.Equals(hint, clause, StringComparison.Ordinal));
        }
    }

    // ── iteration 7 end ──────────────────────────────────────────────────────────────────────────────────────────

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────

    private static StoryletEntry StoryletEntryOf(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static AgentRuntime withReceptivity(AgentRuntime agent)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.receptivity"] = 50m,
        };
        return agent with { Dims = dims };
    }

    private static FactTypeEntry FactTypeEntryOf(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "FactType", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new FactTypeEntry(id, (FactType)payload);
    }

    private static StoryletEntry Relocating()
        => DramaFixtures.MakeStorylet(
            "test.relocate",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other)",
            band: new IntensityBand(2, 4),
            relocation: StoryletRelocations.Private);

    private static StoryletEntry ConditionalRelocating()
        => DramaFixtures.MakeStorylet(
            "test.relocate-if-needed",
            roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
            preconditions: "present(wife) and present(other)",
            band: new IntensityBand(2, 4),
            relocation: StoryletRelocations.PrivateIfNeeded);

    private static IReadOnlyList<AgentRuntime> dramaFixturesAgentsIn(string location)
        =>
        [
            DramaFixtures.Agent("becky", "wife", location: location),
            DramaFixtures.Agent("dean", "other", location: location),
        ];

    private static SelectionResult Select(
        StoryletEntry storylet,
        IReadOnlyList<AgentRuntime> agents,
        DramaState? state = null)
    {
        state ??= DramaFixtures.State(agents: agents);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, [storylet], view);

        var outcome = StoryletSelector.TrySelect(new SelectionRequest(
            [storylet],
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations()));

        return Assert.IsType<SelectionResult>(outcome.Result);
    }

    private static Storylet Payload(string id) => StoryletEntryOf(id).Payload;

    /// <summary>The one-line payload shape of a relocating storylet, with the relocation value under test spliced in.</summary>
    private static string RelocationJson(string relocation, string? location = null)
    {
        var locationField = location is null ? string.Empty : $", \"location\": {location}";
        return $$"""
        {
          "initiator": { "role": "wife", "world": null },
          "intention": { "predicate": "agent(wife).need.intimacy > 0", "strength": "agent(wife).need.intimacy" },
          "roles": [
            { "name": "wife", "eligibility": "true", "renders": true, "order": 0 },
            { "name": "other", "eligibility": "true", "renders": true, "order": 1 }
          ],
          "preconditions": "present(wife) and present(other)",
          "interest": "10",
          "tags": ["ladder"],
          "exposureTier": "none",
          "publicContact": "open",
          "checks": [],
          "effects": [],
          "contract": { "mustInclude": [], "mustNot": [], "stopCondition": "stop", "covertActions": [] },
          "tempo": "tempo.steady",
          "duration": { "min": 15, "max": 40 },
          "gap": { "min": 0, "max": 0 },
          "intensityBand": { "min": 2, "max": 4 },
          "cooldown": { "minutes": null, "steps": 1, "scope": "Storylet" },
          "milestones": [],
          "closesBasins": null,
          "relocation": {{relocation}}{{locationField}}
        }
        """;
    }
}
