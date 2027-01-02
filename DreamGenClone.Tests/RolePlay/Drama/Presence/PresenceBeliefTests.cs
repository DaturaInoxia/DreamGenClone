using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Awareness;

/// <summary>
/// AWARENESS-PROFILES-FIT / the believed-vs-actual presence contract, all of it deterministic: the engine writes
/// <c>seen</c> facts at commit, content writes <c>concealed</c> (a lone watcher) and <c>cover</c> (a dyad under one
/// cover), believed presence is DERIVED at read time from those facts, the prompt renders the belief, and the verifier
/// refuses prose that acts on a location the character does not believe.
/// <para>
/// The three properties this file pins hardest:
/// (1) a concealed target is never sighted; (2) a belief never falls back to the truth - the unknown branch has no
/// location at all; (3) a concealed watcher is invisible to the pair's prompt but visible in the Director panel's truth.
/// </para>
/// </summary>
public sealed class PresenceBeliefTests
{
    private const string Becky = "becky";
    private const string Dean = "dean";
    private const string Ken = "ken";
    private const string LivingRoom = DramaFixtures.LivingRoom;
    private const string Kitchen = DramaFixtures.Kitchen;

    // ---------------------------------------------------------------------------------------------------------------
    // 1. SIGHTINGS at commit
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Commit_WritesASightingForEveryVisiblePair_AtTheRecordedScene()
    {
        var result = Commit();

        var sightings = result.NewFacts.Where(fact => fact.FactTypeId == SightingWriter.SeenFactType).ToList();

        // Every ordered pair of the three co-located agents: becky, dean and ken are all in the living room.
        Assert.Equal(6, sightings.Count);
        Assert.All(sightings, fact => Assert.Equal(FactChannels.Private, fact.Channel));
        Assert.All(sightings, fact => Assert.Equal("Engine", fact.Provenance));
        Assert.Contains(sightings, fact => Pair(fact) == (Becky, Dean) && fact.Args["loc"] as string == LivingRoom);
        Assert.Contains(sightings, fact => Pair(fact) == (Ken, Dean));
        Assert.DoesNotContain(sightings, fact => Pair(fact) == (Becky, Becky));
        Assert.All(sightings, fact => Assert.Equal(1, fact.StepIndex));
        Assert.Contains(result.Steps, step => step.Stage == "sighting");
    }

    [Fact]
    public void Commit_WritesNoSightingForAConcealedTarget()
    {
        // The beat hides Ken alone behind a curtain (content-writable: a storylet effect writes the fact, channel Private).
        var result = Commit(effects:
        [
            "fact('concealed', {agent: husband, cover: 'curtain'}, channel: 'Private')",
        ]);

        var sightings = result.NewFacts.Where(fact => fact.FactTypeId == SightingWriter.SeenFactType).ToList();
        Assert.DoesNotContain(sightings, fact => Pair(fact).Target == Ken);
        Assert.Contains(sightings, fact => Pair(fact) == (Becky, Dean));

        // The concealment itself is a Private fact naming only Ken, so only Ken perceives it.
        var concealed = Assert.Single(result.NewFacts, fact => fact.FactTypeId == "concealed");
        Assert.Equal(FactChannels.Private, concealed.Channel);
        Assert.Equal("curtain", concealed.Args["cover"]);
    }

    [Fact]
    public void Commit_CoveredPair_IsNotSighted_AndIsUnobservableToTheRoom()
    {
        var result = Commit(effects:
        [
            "fact('cover', {a: wife, b: other, kind: 'table'}, channel: 'Private')",
        ]);

        var sightings = result.NewFacts.Where(fact => fact.FactTypeId == SightingWriter.SeenFactType).ToList();
        Assert.DoesNotContain(sightings, fact => Pair(fact).Target == Becky);
        Assert.DoesNotContain(sightings, fact => Pair(fact).Target == Dean);

        // The covered pair still sees the room: a concealment hides them from it, it does not blind them. What is left is
        // the pair seeing ken, and nobody seeing the pair.
        Assert.All(sightings, fact => Assert.Equal(Ken, Pair(fact).Target));
        Assert.All(sightings, fact => Assert.NotEqual(Ken, Pair(fact).Observer));
    }

    [Fact]
    public void SightingWriter_DedupesIdenticalSightingsWithinTheStep_ButNotAcrossSteps()
    {
        var state = State();
        var concealment = ConcealmentState.None();
        var locations = new SortedDictionary<string, string?>(StringComparer.Ordinal)
        {
            [Becky] = LivingRoom,
            [Dean] = LivingRoom,
            [Ken] = LivingRoom,
        };

        var first = SightingWriter.Write(
            state.Facts, [], locations, concealment, LivingRoom, 1, 300, DramaFixtures.FactIds());
        Assert.Equal(6, first.Facts.Count);

        // The same step, re-committed: the facts it already wrote are the dedupe set, so nothing is written twice.
        var second = SightingWriter.Write(
            state.Facts, first.Facts, locations, concealment, LivingRoom, 1, 300, DramaFixtures.FactIds());
        Assert.Empty(second.Facts);

        // The NEXT beat's identical sighting is NOT a duplicate: it is what refreshes the decay clock.
        var nextBeat = SightingWriter.Write(
            state.Facts, [], locations, concealment, LivingRoom, 2, 360, DramaFixtures.FactIds());
        Assert.Equal(6, nextBeat.Facts.Count);
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 2. BELIEF derivation at READ time
    // ---------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 85)]
    [InlineData(2, 70)]
    [InlineData(3, 55)]
    [InlineData(4, 40)]
    [InlineData(5, 25)]
    [InlineData(6, 10)]
    [InlineData(7, 0)]
    [InlineData(9, 0)]
    public void Belief_DecaysByCommittedBeats_AndClampsAtZero(int beatsSince, decimal expected)
    {
        // The decay is `clamp(100 - 15 * beatsSince, 0, 100)`: 15 points per COMMITTED BEAT, floor 0 from the seventh
        // beat. Never the clock: a long night's minutes must not fade a sighting the story has not moved past.
        Assert.Equal(expected, BelievedPresenceBuilder.ConfidenceAfter(beatsSince));
    }

    [Fact]
    public void Belief_DecaysByBeats_NotByTheClock()
    {
        var sighting = Seen("f-seen", Becky, Ken, Kitchen, stepIndex: 3, clockMinute: 120);
        var earlyClock = DramaFixtures.State(
            facts: [sighting], clockMinute: 200, stepIndex: 5, agents: Watchers(kenLocation: Kitchen));
        var lateClock = DramaFixtures.State(
            facts: [sighting], clockMinute: 4000, stepIndex: 5, agents: Watchers(kenLocation: Kitchen));

        var early = Believed(Ken, earlyClock, beatIndex: 5);
        var late = Believed(Ken, lateClock, beatIndex: 5);

        Assert.Equal(PresenceSources.LastKnown, early.Source);
        Assert.Equal(70m, early.Confidence);
        Assert.Equal(2, early.BeatsSinceSighting);
        // Eight hours later in story time, the same number of committed beats: the belief is exactly as fresh.
        Assert.Equal(early.Confidence, late.Confidence);

        var atSevenBeats = Believed(Ken, earlyClock, beatIndex: 10);
        Assert.Equal(0m, atSevenBeats.Confidence);
        Assert.Equal(Kitchen, atSevenBeats.LocationId);
    }

    [Fact]
    public void Belief_WithoutAnySighting_IsUnknown_AndNeverTheTruth()
    {
        // Ken is actually in the kitchen. Becky has never seen him, so she does not get to know that.
        var state = State(kenLocation: Kitchen);

        var belief = Believed(Ken, state, beatIndex: 5);

        Assert.Equal(PresenceSources.Unknown, belief.Source);
        Assert.Null(belief.LocationId);
        Assert.Equal(0m, belief.Confidence);
        Assert.Null(belief.BeatsSinceSighting);
        Assert.Null(belief.SightingFactId);
        Assert.NotEqual(Kitchen, belief.LocationId);
    }

    [Fact]
    public void Belief_LastKnown_IsTheSightingPlace_EvenWhenTheTargetHasMoved()
    {
        // Becky saw Ken in the living room at beat 3; Ken is now actually in the kitchen.
        var state = State(
            kenLocation: Kitchen,
            facts: [Seen("f-seen", Becky, Ken, LivingRoom, stepIndex: 3, clockMinute: 120)]);

        var belief = Believed(Ken, state, beatIndex: 5);

        Assert.Equal(PresenceSources.LastKnown, belief.Source);
        Assert.Equal(LivingRoom, belief.LocationId);
        Assert.NotEqual(Kitchen, belief.LocationId);
        Assert.Equal(70m, belief.Confidence);
        Assert.Equal(2, belief.BeatsSinceSighting);
        Assert.Equal("f-seen", belief.SightingFactId);
    }

    [Fact]
    public void Belief_IsSight_AtTheActualLocation_WhenCoLocatedAndNotConcealed()
    {
        var state = State();

        var belief = Believed(Dean, state, beatIndex: 2);

        Assert.Equal(PresenceSources.Sight, belief.Source);
        Assert.Equal(LivingRoom, belief.LocationId);
        Assert.Equal(100m, belief.Confidence);
        Assert.Null(belief.BeatsSinceSighting);
    }

    [Fact]
    public void Belief_IsNeverSight_ForAConcealedTarget_EvenWhenCoLocated()
    {
        // Ken hides alone behind the curtain in the same room.
        var state = State(facts: [Concealed("f-hide", Ken, "curtain", stepIndex: 1)]);

        var belief = Believed(Ken, state, beatIndex: 2);

        Assert.NotEqual(PresenceSources.Sight, belief.Source);
        Assert.Equal(PresenceSources.Unknown, belief.Source);
        Assert.Null(belief.LocationId);

        // A covered pair still sees each other: they share one cover.
        var covered = State(facts: [Cover("f-cover", Becky, Dean, "table", stepIndex: 1)]);
        Assert.Equal(PresenceSources.Sight, Believed(Dean, covered, beatIndex: 2).Source);
        Assert.Equal(100m, Believed(Dean, covered, beatIndex: 2).Confidence);
    }

    [Fact]
    public void Belief_SourceNoneOfTheBranchesEverCopiesTheTruth()
    {
        // A matrix over "is the target visible": only the sight branch may equal the actual location, and the target's
        // actual location is deliberately different in every other row.
        foreach (var kenLocation in new[] { Kitchen, LivingRoom })
        {
            foreach (var concealment in new[] { null, Concealed("f-hide", Ken, "dark", stepIndex: 1) })
            {
                var facts = concealment is null ? Array.Empty<Fact>() : new[] { concealment };
                var state = State(kenLocation: kenLocation, facts: facts);
                var belief = Believed(Ken, state, beatIndex: 2);

                switch (belief.Source)
                {
                    case PresenceSources.Sight:
                        Assert.Equal(kenLocation, belief.LocationId);
                        break;
                    case PresenceSources.LastKnown:
                        Assert.NotNull(belief.SightingFactId);
                        Assert.NotEqual(kenLocation, belief.LocationId);
                        break;
                    case PresenceSources.Unknown:
                        Assert.Null(belief.LocationId);
                        break;
                    default:
                        Assert.Fail("unknown presence source " + belief.Source);
                        break;
                }
            }
        }
    }

    [Fact]
    public void Beliefs_AreReplayIdentical_AndTheJournalCarriesTheirEvidence()
    {
        var state = State();
        var commit = Commit(state: state, effects: ["fact('told', {a: wife, b: other}, channel: 'Private')"]);

        var delta = DramaJournalDelta.Create(
            commit.DimensionUpdates,
            commit.BeliefUpdates,
            commit.Cooldowns,
            commit.Moves,
            commit.Completion);
        var journaled = DramaJournalDelta.Parse(DramaJournalDelta.Serialize(delta), 1);

        var replayed = StateCommitter.ApplyDelta(
            state,
            journaled.ToStateDelta(),
            1,
            commit.State.Clock.Minute,
            commit.Completion,
            []);
        replayed = replayed with { Facts = state.Facts.Concat(commit.NewFacts).ToList() };

        var fromCommit = BelievedPresenceBuilder.For(commit.State, LivingRoom, Becky, 1);
        var fromReplay = BelievedPresenceBuilder.For(replayed, LivingRoom, Becky, 1);

        Assert.Equal(fromCommit, fromReplay);

        // The told belief is held by Dean (told's influence names b) and is ABOUT the other agent in the fact (Becky).
        var told = Assert.Single(journaled.Beliefs, update => update.PropositionKey.StartsWith("told(", StringComparison.Ordinal));
        Assert.Equal(Dean, told.HolderId);
        Assert.Equal(Becky, told.AboutAgentId);
        Assert.False(string.IsNullOrEmpty(told.SourceFactId));
        Assert.Contains(replayed.Facts, fact => fact.FactId == told.SourceFactId);
        Assert.Equal(
            commit.State.Beliefs[$"{told.HolderId}|{told.PropositionKey}"].AboutAgentId,
            replayed.Beliefs[$"{told.HolderId}|{told.PropositionKey}"].AboutAgentId);
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 3. The VIEW and the PROMPT use the believed view
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void View_ExcludesTheConcealedWatcher_AndCarriesTheBeliefInstead()
    {
        var state = State(facts: [Concealed("f-hide", Ken, "curtain", stepIndex: 1)]);
        var views = ViewBuilder.Build(ViewFor(state, [Becky, Dean, Ken]));
        var beckys = views.Single(view => view.AgentId == Becky);

        Assert.DoesNotContain(beckys.Present, person => person.AgentId == Ken);
        Assert.Contains(beckys.Present, person => person.AgentId == Dean);

        var believed = beckys.BelievedPresence.Single(entry => entry.TargetAgentId == Ken);
        Assert.Equal(PresenceSources.Unknown, believed.Source);
        Assert.Null(believed.LocationId);

        // The watcher's own view still carries the pair: he can see the room he is watching.
        var kens = views.Single(view => view.AgentId == Ken);
        Assert.Contains(kens.Present, person => person.AgentId == Becky);
        Assert.Contains(kens.Present, person => person.AgentId == Dean);
    }

    [Fact]
    public void Prompt_StatesTheBelief_AndNeverNamesTheConcealedWatcherAsPresent()
    {        // Becky saw Ken in the kitchen four beats ago; Ken is actually in the living room, hidden behind the curtain.
        var state = State(
            kenLocation: LivingRoom,
            facts:
            [
                Seen("f-seen", Becky, Ken, Kitchen, stepIndex: 1, clockMinute: 60),
                Concealed("f-hide", Ken, "curtain", stepIndex: 4),
            ],
            stepIndex: 4);
        var views = ViewBuilder.Build(ViewFor(state, [Becky, Dean, Ken]));
        var beckys = views.Single(view => view.AgentId == Becky);

        var prompt = DramaPromptBuilder.Build(PromptRequest(beckys));

        Assert.Contains("Location: living-room", prompt.Text, StringComparison.Ordinal);
        Assert.Contains("Present: dean (other)", prompt.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("Present: dean (other), ken", prompt.Text, StringComparison.Ordinal);

        // The belief, with the beats since the sighting and the decayed confidence. The view is built for the NEXT beat
        // (state step 4 -> beat 5), the sighting committed at beat 1, so four committed beats have passed: 100 - 15*4 = 40.
        // It says "your belief, not the truth" and never states the actual room.
        Assert.Contains("Where you believe everyone else is (your belief, not the truth):", prompt.Text, StringComparison.Ordinal);
        Assert.Contains(
            "You believe ken is at Kitchen; you have not seen them for 4 beats.",
            prompt.Text,
            StringComparison.Ordinal);

        // The watcher's own prompt, on the other hand, has the pair present.
        var kens = views.Single(view => view.AgentId == Ken);
        var watcherPrompt = DramaPromptBuilder.Build(PromptRequest(kens));
        Assert.Contains("Present: becky (wife), dean (other)", watcherPrompt.Text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The PINNED rendered proof, over a committed step rather than a hand-built state: the beat hides the husband behind a
    /// curtain as a content effect, commits, and the views are then built from the COMMITTED state. The pair's prompt has
    /// no watcher; the watcher's prompt has the pair. The scene's own prose naming the watcher is refused by the verifier.
    /// Nothing in the shipped pack writes a concealment fact yet (no storylet has such an effect), which is why this test
    /// pins it.
    /// </summary>
    [Fact]
    public void CommittedConcealment_HidesTheWatcherFromThePair_ButNotThePairFromTheWatcher()
    {
        var commit = Commit(effects:
        [
            "fact('concealed', {agent: husband, cover: 'curtain'}, channel: 'Private')",
        ]);

        // The committed state carries the concealment, and no sighting names the concealed watcher as its target.
        Assert.Contains(commit.NewFacts, fact => fact.FactTypeId == "concealed");
        var sightings = commit.NewFacts.Where(fact => fact.FactTypeId == SightingWriter.SeenFactType).ToList();
        Assert.DoesNotContain(sightings, fact => Pair(fact).Target == Ken);

        var beatIndex = commit.State.StepIndex + 1;
        var views = ViewBuilder.Build(ViewFor(commit.State, [Becky, Dean, Ken], beatIndex));
        var beckyView = views.Single(view => view.AgentId == Becky);
        var kenView = views.Single(view => view.AgentId == Ken);

        // The pair see each other and know nothing about where the watcher is.
        Assert.Contains(beckyView.Present, person => person.AgentId == Dean);
        Assert.DoesNotContain(beckyView.Present, person => person.AgentId == Ken);
        var believedKen = beckyView.BelievedPresence.Single(entry => entry.TargetAgentId == Ken);
        Assert.Equal(PresenceSources.Unknown, believedKen.Source);
        Assert.Null(believedKen.LocationId);

        // The watcher sees the pair: his own concealment does not blind him.
        Assert.Contains(kenView.Present, person => person.AgentId == Becky);
        Assert.Contains(kenView.Present, person => person.AgentId == Dean);

        var pairPrompt = DramaPromptBuilder.Build(PromptRequest(beckyView)).Text;
        Assert.Contains("Present: dean (other)", pairPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain("Present: dean (other), ken", pairPrompt, StringComparison.Ordinal);
        Assert.Contains("You do not know where ken is.", pairPrompt, StringComparison.Ordinal);

        var watcherPrompt = DramaPromptBuilder.Build(PromptRequest(kenView)).Text;
        Assert.Contains("Present: becky (wife), dean (other)", watcherPrompt, StringComparison.Ordinal);

        // And the pair's scene prose may not put him in the room: the verifier refuses the concealed name.
        var presence = AgentPresence.ForState(commit.State, LivingRoom, [], ConcealmentState.InForce(commit.State));
        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [new PositionPlan(Becky, AgentControl.Engine, DramaVerifyFixtures.Contract(Becky))],
            [new PositionRender(Becky, DramaVerifyFixtures.ValidRender)],
            presence,
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(
                DeterministicVerifier.SceneAgentId,
                "<public>Under the table, Becky and Dean press together while Ken stands at the window.</public>"),
            BoundAgentIds: [Becky, Dean],
            SceneLocationId: LivingRoom));

        Assert.Contains(
            violations,
            violation => violation.Class == VerificationClass.Perception
                && violation.Evidence.Contains("CONCEALED", StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 4. The VERIFIER
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Verifier_RefusesTheConcealedWatcherNamedInThePairsSceneProse()
    {
        // The watcher is IN the room and concealed: the room's public prose must not present him.
        var presence = new List<AgentPresence>
        {
            new(Becky, "Becky", true, LocationId: LivingRoom),
            new(Dean, "Dean", true, LocationId: LivingRoom),
            new(Ken, "Ken", true, Concealed: true, ConcealmentGroup: "f-hide", LocationId: LivingRoom),
        };

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(Becky, DramaVerifyFixtures.Contract(Becky))],
            [new PositionRender(Becky, DramaVerifyFixtures.ValidRender)],
            presence,
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(
                DeterministicVerifier.SceneAgentId,
                "<public>Becky and Dean sit close at the table, and Ken watches them from the doorway.</public>"),
            BoundAgentIds: [Becky, Dean],
            SceneLocationId: LivingRoom));

        var violation = Assert.Single(violations, candidate => candidate.Evidence.Contains("CONCEALED", StringComparison.Ordinal));
        Assert.Equal(DeterministicVerifier.SceneAgentId, violation.AgentId);
        Assert.Equal(VerificationClass.Perception, violation.Class);
        Assert.StartsWith(VerificationKinds.AbsentAgentNamed, violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void Verifier_LeavesAnUnknownTargetInTheSameRoomAlone()
    {
        // COHESION STAGE 1 (2026-11-22): Dean has never had any belief about Ken (unknown, LocationId null) and has just
        // walked into the kitchen where Ken is standing. The prose naming them both in the kitchen is the ARRIVAL's own
        // sighting; refusing it made a normal approach beat die at verification (the default-set run, beat 3). The
        // last-known leak the guard exists for is the previous test and still fails.
        var belief = new BelievedPresence(Dean, "Dean", null, 0m, PresenceSources.Unknown, null, null);
        var beliefs = new List<PositionBeliefs> { new(Ken, [belief]) };
        var presence = new List<AgentPresence>
        {
            new(Ken, "Ken", true, LocationId: Kitchen),
            new(Dean, "Dean", true, LocationId: Kitchen),
        };

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(Ken, DramaVerifyFixtures.Contract(Ken))],
            [new PositionRender(Ken, "<public>x</public>\n<private>He comes into the kitchen and Dean is already at the counter.</private>")],
            presence,
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            BoundAgentIds: [Ken],
            SceneLocationId: Kitchen,
            LocationLabels: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [LivingRoom] = "Living room",
                [Kitchen] = "Kitchen",
            },
            Beliefs: beliefs));

        Assert.DoesNotContain(violations, candidate => candidate.Evidence.StartsWith(
            VerificationKinds.KnowledgeOutsideView,
            StringComparison.Ordinal));
    }

    [Fact]
    public void Verifier_RefusesALocationTheCharacterDoesNotBelieve()
    {
        // Becky believes Ken is in the kitchen (last-known); he is actually in the living room. Her own prose may not
        // place him in the living room: that is the legacy "assumed" leak, refused as knowledgeOutsideView.
        var belief = new BelievedPresence(Ken, "Ken", Kitchen, 85m, PresenceSources.LastKnown, 1, "f-seen");
        var beliefs = new List<PositionBeliefs> { new(Becky, [belief]) };
        var presence = new List<AgentPresence>
        {
            new(Becky, "Becky", true, LocationId: LivingRoom),
            new(Dean, "Dean", true, LocationId: LivingRoom),
            new(Ken, "Ken", true, LocationId: LivingRoom),
        };

        var render = "<public>x</public>\n<private>She knows Ken is in the living room; she heard him there.</private>";
        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(Becky, DramaVerifyFixtures.Contract(Becky))],
            [new PositionRender(Becky, render)],
            presence,
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            BoundAgentIds: [Becky],
            SceneLocationId: LivingRoom,
            LocationLabels: new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                [LivingRoom] = "Living room",
                [Kitchen] = "Kitchen",
            },
            Beliefs: beliefs));

        var violation = Assert.Single(violations, candidate => candidate.Evidence.StartsWith(
            VerificationKinds.KnowledgeOutsideView,
            StringComparison.Ordinal));
        Assert.Equal(Becky, violation.AgentId);
        Assert.Equal(VerificationClass.Perception, violation.Class);
        Assert.Contains("last-known", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void Verifier_LeavesASightedTargetAlone()
    {
        // The same prose, but this time she SAW him there: knowing where he is is not a breach.
        var belief = new BelievedPresence(Ken, "Ken", LivingRoom, 100m, PresenceSources.Sight, null, null);
        var presence = new List<AgentPresence> { new(Ken, "Ken", true, LocationId: LivingRoom) };

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(Becky, DramaVerifyFixtures.Contract(Becky))],
            [new PositionRender(Becky, "<public>x</public>\n<private>Ken is in the living room.</private>")],
            presence,
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            BoundAgentIds: [Becky],
            SceneLocationId: LivingRoom,
            LocationLabels: new SortedDictionary<string, string>(StringComparer.Ordinal) { [LivingRoom] = "Living room" },
            Beliefs: [new PositionBeliefs(Becky, [belief])]));

        Assert.DoesNotContain(violations, candidate => candidate.Evidence.StartsWith(
            VerificationKinds.KnowledgeOutsideView,
            StringComparison.Ordinal));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 5. `unobservable` - the CEL predicate the escalation family reads
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Unobservable_IsTheCoverAwarePredicate_NotThePhysicalAlone()
    {
        // A covered pair in a crowd: not "alone" (four people are present), but entirely unobservable.
        var crowd = CelState();
        crowd.SetPresence(Becky, LivingRoom);
        crowd.SetPresence(Dean, LivingRoom);
        crowd.SetPresence(Ken, LivingRoom);
        crowd.SetPresence("anna", LivingRoom);
        crowd.AddFact("cover", Args(("a", Becky), ("b", Dean), ("kind", "table")), 120);

        Assert.False(CelFunctions.Alone(crowd, Becky, Dean));
        Assert.True(CelFunctions.Unobservable(crowd, Becky, Dean));

        // A pair alone in a room, with a concealed watcher: the PHYSICAL predicate counts the hidden body too, so it is
        // not "alone" either - which is exactly why the escalation family must read `unobservable`, not `alone`.
        var watched = CelState();
        watched.SetPresence(Becky, LivingRoom);
        watched.SetPresence(Dean, LivingRoom);
        watched.SetPresence(Ken, LivingRoom);
        watched.AddFact("concealed", Args(("agent", Ken), ("cover", "curtain")), 120);

        Assert.False(CelFunctions.Alone(watched, Becky, Dean));
        // The watcher can see them, so the pair is observable even though he is hidden from the room's view.
        Assert.False(CelFunctions.Unobservable(watched, Becky, Dean));

        // Both hidden under the same cover: unobservable again, and each other's cover does not count as an observer.
        var both = CelState();
        both.SetPresence(Becky, LivingRoom);
        both.SetPresence(Dean, LivingRoom);
        both.SetPresence(Ken, LivingRoom);
        both.AddFact("concealed", Args(("agent", Ken), ("cover", "curtain")), 120);
        both.AddFact("cover", Args(("a", Becky), ("b", Dean), ("kind", "blanket")), 130);

        Assert.True(CelFunctions.Unobservable(both, Becky, Dean));

        // The released cover (kind 'none') puts them back in the room's view.
        var released = CelState();
        released.SetPresence(Becky, LivingRoom);
        released.SetPresence(Dean, LivingRoom);
        released.SetPresence(Ken, LivingRoom);
        released.AddFact("cover", Args(("a", Becky), ("b", Dean), ("kind", "blanket")), 120);
        released.AddFact("cover", Args(("a", Becky), ("b", Dean), ("kind", "none")), 130);

        Assert.False(CelFunctions.Unobservable(released, Becky, Dean));

        // The predicate is parsed and typed by the pack's own checker, not only callable from C#.
        CelTypeChecker.Check(
            CelParser.Parse("unobservable(wife, other)"),
            new CelContext(CelContextKind.Storylet, new HashSet<string>(StringComparer.Ordinal) { "wife", "other" }));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 6. The DIRECTOR panel keeps the truth
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void DirectorPanel_ShowsTheConcealedWatcherAsTruth()
    {
        var factIds = 0;
        string NextId() => "fact-" + (++factIds);
        var plan = Plan([Becky, Dean]);
        var facts = new List<Fact>
        {
            new(NextId(), SightingWriter.SeenFactType, Args(("observer", Becky), ("target", Dean), ("loc", LivingRoom)),
                "Engine", FactChannels.Private, true, 300, 1, false, null, null),
            new(NextId(), "concealed", Args(("agent", Ken), ("cover", "curtain")),
                "Engine", FactChannels.Private, true, 300, 1, false, null, null),
        };

        var step = new DramaStepRecord(
            "step-1",
            "session-1",
            1,
            1,
            DramaStepStatus.Committed,
            DramaStepKind.Moment,
            null,
            "{}",
            JsonSerializer.Serialize(plan, DramaJson.Options),
            null,
            null,
            "[]",
            null,
            null,
            JsonSerializer.Serialize(facts, DramaJson.Options),
            null,
            300,
            300,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);

        var view = DirectorPanelViewBuilder.Build(step);

        var ken = Assert.Single(view.TruthPresence, agent => agent.AgentId == Ken);
        Assert.True(ken.Concealed);
        Assert.Equal("curtain", ken.Cover);
        Assert.Equal(LivingRoom, ken.LocationId);
        Assert.Contains(view.TruthPresence, agent => agent.AgentId == Becky && !agent.Concealed);
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 7. The belief PROJECTION on the commit path
    // ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Commit_PersistsBeliefRows_WithThePersonAndTheFact()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var rows = await harness.Db.Journal.LoadBeliefsAsync(DramaStepHarness.SessionId);

        // The table is no longer empty: the sighting beliefs the commit formed are persisted rows, one per visible
        // ordered pair, each naming the person it is about and the sighting fact it came from.
        Assert.NotEmpty(rows);
        var sighting = Assert.Single(rows, row => row.HolderId == Becky
            && row.PropositionKey.StartsWith("seen(", StringComparison.Ordinal)
            && row.AboutAgentId == Dean);
        Assert.Equal(1.0m, sighting.Confidence);
        Assert.Equal(2, sighting.Level);
        Assert.False(string.IsNullOrEmpty(sighting.SourceFactId));
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------------------------------------------------

    private static DramaState State(
        string? kenLocation = null,
        IReadOnlyList<Fact>? facts = null,
        int stepIndex = 1,
        int clockMinute = 300)
        => DramaFixtures.State(
            agents: Watchers(kenLocation),
            facts: facts,
            stepIndex: stepIndex,
            clockMinute: clockMinute);

    private static IReadOnlyList<AgentRuntime> Watchers(string? kenLocation)
        =>
        [
            DramaFixtures.Agent(Becky, "wife"),
            DramaFixtures.Agent(Dean, "other"),
            DramaFixtures.Agent(Ken, "husband", location: kenLocation ?? LivingRoom),
        ];

    private static Fact Seen(string factId, string observer, string target, string location, int stepIndex, int clockMinute)
        => new(
            factId,
            SightingWriter.SeenFactType,
            Args((SightingWriter.ObserverArg, observer), (SightingWriter.TargetArg, target), (SightingWriter.LocationArg, location)),
            "Engine",
            FactChannels.Private,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);

    private static Fact Concealed(string factId, string agent, string cover, int stepIndex)
        => new(factId, "concealed", Args(("agent", agent), ("cover", cover)), "Engine", FactChannels.Private, true, 120,
            stepIndex, false, null, null);

    private static Fact Cover(string factId, string a, string b, string kind, int stepIndex)
        => new(factId, "cover", Args(("a", a), ("b", b), ("kind", kind)), "Engine", FactChannels.Private, true, 120,
            stepIndex, false, null, null);

    private static BelievedPresence Believed(string target, DramaState state, int beatIndex)
        => BelievedPresenceBuilder.For(state, LivingRoom, Becky, beatIndex)
            .Single(entry => entry.TargetAgentId == target);

    private static (string Observer, string Target) Pair(Fact fact)
        => (fact.Args[SightingWriter.ObserverArg] as string ?? string.Empty,
            fact.Args[SightingWriter.TargetArg] as string ?? string.Empty);

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] args)
    {
        var map = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            map[pair.Key] = pair.Value;
        }

        return map;
    }

    private static FakeCelState CelState()
    {
        var state = new FakeCelState();
        state.AddAgent(Becky);
        state.AddAgent(Dean);
        state.AddAgent(Ken);
        state.AddAgent("anna");
        state.SetAgentDimension(Becky, "affect.arousal", 50m);
        return state;
    }

    private static StepPlan Plan(IReadOnlyList<string> agents, int stepIndex = 1, string sceneLocationId = LivingRoom)
        => new(
            "step-1",
            stepIndex,
            240,
            300,
            "party.smalltalk",
            1,
            sceneLocationId,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = Becky,
                ["other"] = Dean,
                ["husband"] = Ken,
            },
            [],
            agents.Select(agent => new PositionPlan(
                agent,
                AgentControl.Engine,
                DramaVerifyFixtures.Contract(agent))).ToList(),
            2,
            "tempo.steady",
            []);

    private static CommitResult Commit(
        IReadOnlyList<string>? effects = null,
        IReadOnlyList<FactTypeEntry>? factTypes = null,
        DramaState? state = null,
        IReadOnlyList<Fact>? proseFacts = null,
        int stepIndex = 1)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1), DramaFixtures.Role("husband", order: 2)],
            tags: ["agenda:socialize"],
            interest: "10",
            effects: effects ?? [],
            checks: []);

        var plan = Plan([Becky, Dean, Ken], stepIndex);

        return StateCommitter.Commit(new CommitInput(
            state ?? State(stepIndex: stepIndex),
            plan,
            storylet,
            factTypes ?? [ToldFactType(), PresenceFactType("concealed"), PresenceFactType("cover"), PresenceFactType("seen")],
            [],
            [storylet],
            [],
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [LivingRoom] = 30m,
                [Kitchen] = 60m,
                [DramaFixtures.Garden] = 80m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            LivingRoom,
            DramaFixtures.FactIds()),
            proseFacts ?? []);
    }

    private static FactTypeEntry ToldFactType()
        => new(
            "told",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Disclosure,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                [],
                [
                    new FactInfluence(
                        "b",
                        ["believe(perceiver, fact('told', {a: a, b: b}), value: true, confidence: 0.9, level: 2, pretence: '')"]),
                ],
                true,
                "test fact"));

    private static FactTypeEntry PresenceFactType(string id)
        => new(
            id,
            new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [],
                [],
                [],
                false,
                "test presence fact"));

    private static ViewRequest ViewFor(DramaState state, IReadOnlyList<string> agents, int? beatIndex = null)
        => new(
            state,
            agents.Select(agent => new PositionPlan(agent, AgentControl.Engine, DramaVerifyFixtures.Contract(agent))).ToList(),
            [],
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            new IntentionsSnapshot([]),
            LivingRoom,
            new HistoryWindow(10, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            [],
            DramaFixtures.Setup(),
            [],
            beatIndex);

    private static RenderPromptRequest PromptRequest(ActorView view)
        => new(
            view,
            DramaVerifyFixtures.Contract(view.AgentId),
            new EngineSettings(
                1,
                10,
                3,
                0.5m,
                0.1m,
                2,
                new SectionBudgets(8000, 8000, 8000, 12000, 8000, 8000, 8000, 8000, 8000, 8000, 4000),
                new ChannelFormat("public", "covert", "private"),
                [new ModelSeed("DramaRender", 0.7m, 0.9m, 2048, "none")],
                new AutoPlay(10),
                new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review),
                ExposureRisk: DramaFixtures.ExposureRisk(),
                AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
                Finish: DramaFixtures.FinishPolicy(),
                Encounter: DramaFixtures.EncounterConfiguration(),
                Director: DramaFixtures.DirectorPolicy(),
                ClaimModes: DramaFixtures.ClaimModePolicy(),
                DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
                Placement: DramaFixtures.PlacementPolicy(),
                PostEncounter: DramaFixtures.PostEncounterPolicy(),
                PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
                Awareness: DramaFixtures.AwarenessPolicy(),
                HusbandWitness: DramaFixtures.HusbandWitnessPolicy(),
                HusbandResponse: DramaFixtures.HusbandResponsePolicy(),
                HusbandInterrupt: DramaFixtures.HusbandInterruptPolicy(),
                Routes: DramaFixtures.RoutePolicy()),
            new WritingStyle(["plain"], "third limited", "past", ["purple"]),
            new IntensityRung(
                3,
                "heated",
                new IntensityDirectives("the room narrows", "short sentences", "breathy", "urgent", "hands", "high"),
                ["stay in the moment"],
                ["melodrama"],
                "Climax"),
            "her voice",
            false,
            DramaFixtures.Timeframe(),
            300,
            ActorMemory.Empty(view.AgentId),
            DimensionBands: DramaFixtures.DimensionBands());
}
