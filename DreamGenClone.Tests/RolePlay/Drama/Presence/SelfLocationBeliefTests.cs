using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Awareness;

/// <summary>
/// STEP 2 (2026-11-23) — a character always knows where they are. The measured defect, session <c>5e590e3d</c> step 17
/// (run <c>artifacts/validation/arena-A33</c>): the beat's own declared movement brought Ken into the hallway, the prose
/// put him there, and the verifier refused it with
/// <c>knowledgeOutsideView: … believes 'game-room' (last-known, 7 beat(s) since the sighting)</c> — because the
/// believed-presence table was derived from the PRE-commit locations and never saw the movement the beat was making. The
/// failure was a mixed set (Perception + Commitment), and a mixed set is non-survivable by design, so the night died at 17.
/// <para>
/// The fix is not a second belief channel: it is the rule the present list already followed. The beat's OWN effective
/// presence — its rendering positions and the agents its declared movement (arena arrival, <c>move_to</c>, relocation)
/// brings there — is the set the belief table's <c>sight</c> branch reads. An agent the beat has moved is at the new
/// place; an agent in another room still gets <c>last-known</c> and its decay.
/// </para>
/// </summary>
public sealed class SelfLocationBeliefTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";
    private const string LivingRoom = "living-room";
    private const string Kitchen = "kitchen";
    private const string GameRoom = "game-room";

    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public SelfLocationBeliefTests(Xunit.Abstractions.ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// The three movement paths, each as the plan records it. All three commit their movement with the beat, so all three
    /// reach the view as <see cref="ViewRequest.ArrivedAgentIds"/> plus the resolved scene — that is why one rule covers
    /// them and why one test can name each path and assert it.
    /// </summary>
    [Theory]
    [InlineData("arena-arrival", GameRoom, "living-room")]     // world.join-the-party: the arena's place + all three arrived
    [InlineData("move-to", GameRoom, "kitchen")]               // world.movement.other-follows: moved to the wife's room
    [InlineData("relocation", Kitchen, "den")]                 // world.commit.a-private-room: private-room relocation
    public void AnAgentTheBeatMoves_IsSightedAtTheNewPlace_NotLastKnown(string path, string stalePlace, string scene)
    {
        // Ken was last seen in `stalePlace` seven beats ago (a sighting, so a last-known belief exists), and the beat is
        // moving him into `scene` now. Dean is already in the scene and can see him arrive.
        var state = State(
            kenLocation: stalePlace,
            deanLocation: scene,
            beckyLocation: GameRoom,
            facts: [Seen("f-seen", Dean, Ken, stalePlace, stepIndex: 1, clockMinute: 60)],
            stepIndex: 8);

        var views = ViewBuilder.Build(ViewFor(state, [Dean, Becky], scene, arrived: [Ken], beatIndex: 9));
        var kens = views.Single(view => view.AgentId == Ken);
        var deans = views.Single(view => view.AgentId == Dean);

        // 1. The mover's OWN view says he is in the new place — no sighting, no last-known, no decay.
        Assert.Equal(scene, kens.LocationId);

        // 2. The agent standing in the room sees him there, live, at full confidence — not seven beats stale.
        var belief = deans.BelievedPresence.Single(entry => entry.TargetAgentId == Ken);
        Assert.Equal(PresenceSources.Sight, belief.Source);
        Assert.Equal(scene, belief.LocationId);
        Assert.Equal(BelievedPresenceBuilder.SightConfidence, belief.Confidence);
        Assert.Null(belief.BeatsSinceSighting);
        _output.WriteLine($"{path}: Dean sees Ken at {belief.LocationId} ({belief.Source}, {belief.Confidence}%)");
    }

    [Fact]
    public void AnAgentInAnotherRoom_KeepsTheLastKnownBeliefAboutTheMover_WithItsDecay()
    {
        // The regression that the fix must not leak truth: Becky is two rooms away and never saw Ken leave the kitchen.
        // Her belief stays the stale sighting, with the decayed confidence and the citing fact — the property the
        // legacy "assumed" branch destroyed. (She is not a rendering position in this beat, so the table is read the way
        // the orchestrator reads it for any observer: the same builder, with the beat's effective presence.)
        var state = State(
            kenLocation: Kitchen,
            deanLocation: LivingRoom,
            beckyLocation: GameRoom,
            facts: [Seen("f-seen", Becky, Ken, Kitchen, stepIndex: 1, clockMinute: 60)],
            stepIndex: 8);

        var belief = BelievedPresenceBuilder.For(state, LivingRoom, Becky, 9, null, [Dean, Ken])
            .Single(entry => entry.TargetAgentId == Ken);

        Assert.Equal(PresenceSources.LastKnown, belief.Source);
        Assert.Equal(Kitchen, belief.LocationId);
        Assert.Equal(8, belief.BeatsSinceSighting);
        Assert.Equal(BelievedPresenceBuilder.ConfidenceAfter(8), belief.Confidence);
        Assert.Equal("f-seen", belief.SightingFactId);
        _output.WriteLine(
            $"away observer: Becky believes Ken at {belief.LocationId} ({belief.Source}, {belief.Confidence}%, "
            + $"{belief.BeatsSinceSighting} beats)");
    }

    [Fact]
    public void TheVerifier_AcceptsTheMovedAgentsPlace_AndStillRefusesItForAnObserverWhoCannotSeeHim()
    {
        // The measured step-17 shape exactly: Ken is already in the room (the beat's scene), Dean is an ARRIVING
        // rendering position the plan brings in, and Becky is two rooms away with a seven-beat-old sighting of Ken. The
        // prose (Dean's render) names Ken and the room. Dean may say it — the beat puts him in the room and Ken is
        // standing there; Becky may not.
        var state = State(
            kenLocation: LivingRoom,
            deanLocation: Kitchen,
            beckyLocation: GameRoom,
            facts: [Seen("f-seen", Becky, Ken, GameRoom, stepIndex: 1, clockMinute: 60)],
            stepIndex: 8);

        var presence = AgentPresence.ForState(state, LivingRoom, [Dean], null);
        // The failing text in the measured step was the POSITION's render (Dean's), which named Ken and the place.
        const string prose =
            "<public>Ken came through from the hall and stood at the end of the living-room with his glass in his hand.</public>";

        var fromDean = Verify(
            Dean,
            new PositionBeliefs(Dean, BelievedPresenceBuilder.For(state, LivingRoom, Dean, 9, null, [Dean, Ken])),
            presence,
            prose);
        Assert.DoesNotContain(
            fromDean,
            violation => violation.Evidence.Contains("knowledgeOutsideView", StringComparison.Ordinal));

        var fromBecky = Verify(
            Becky,
            new PositionBeliefs(Becky, BelievedPresenceBuilder.For(state, LivingRoom, Becky, 9, null, [Dean, Ken])),
            presence,
            prose);
        _output.WriteLine("away observer violations: " + string.Join(" | ", fromBecky.Select(v => v.Evidence)));
        var refused = Assert.Single(
            fromBecky, violation => violation.Evidence.Contains("knowledgeOutsideView", StringComparison.Ordinal));
        Assert.Contains("believes 'game-room'", refused.Evidence, StringComparison.Ordinal);
        _output.WriteLine("verifier: in-room observer passes, away observer still refused: " + refused.Evidence);
    }

    // ── helpers ───────────────────────────────────────────────────────────────────────────────────────────────────

    private static IReadOnlyList<VerificationViolation> Verify(
        string agentId,
        PositionBeliefs beliefs,
        IReadOnlyList<AgentPresence> presence,
        string prose)
        => DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(agentId, DramaVerifyFixtures.Contract(agentId))],
            [new PositionRender(agentId, prose)],
            presence,
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            BoundAgentIds: [Dean, Ken],
            SceneLocationId: LivingRoom,
            Beliefs: [beliefs]));

    private static DramaState State(
        string kenLocation,
        string deanLocation,
        string beckyLocation,
        IReadOnlyList<Fact> facts,
        int stepIndex)
        => DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent(Becky, "wife", location: beckyLocation),
                DramaFixtures.Agent(Dean, "other", location: deanLocation),
                DramaFixtures.Agent(Ken, "husband", location: kenLocation),
            ],
            facts: facts,
            stepIndex: stepIndex,
            clockMinute: 300);

    private static ViewRequest ViewFor(
        DramaState state,
        IReadOnlyList<string> renderingAgents,
        string sceneLocationId,
        IReadOnlyList<string> arrived,
        int beatIndex)
        => new(
            state,
            renderingAgents
                .Concat(arrived)
                .Distinct(StringComparer.Ordinal)
                .Select(agent => new PositionPlan(agent, AgentControl.Engine, DramaVerifyFixtures.Contract(agent)))
                .ToList(),
            [],
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            new IntentionsSnapshot([]),
            sceneLocationId,
            new HistoryWindow(10, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            DramaFixtures.Setup(),
            arrived,
            beatIndex);

    private static Fact Seen(string factId, string observer, string target, string location, int stepIndex, int clockMinute)
        => new(
            factId,
            DreamGenClone.Domain.RolePlay.Drama.Journal.SightingWriter.SeenFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                [DreamGenClone.Domain.RolePlay.Drama.Journal.SightingWriter.ObserverArg] = observer,
                [DreamGenClone.Domain.RolePlay.Drama.Journal.SightingWriter.TargetArg] = target,
                [DreamGenClone.Domain.RolePlay.Drama.Journal.SightingWriter.LocationArg] = location,
            },
            "Engine",
            FactChannels.Private,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);
}
