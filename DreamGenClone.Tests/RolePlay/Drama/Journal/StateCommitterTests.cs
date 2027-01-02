using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

public sealed class StateCommitterTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Commit_LiteraryReplayWithholdsOldCheckEffects_WhileFreshEvidenceStillApplies(bool literary)
    {
        const string passage = "She brings her hand to his knee.";
        var plan = DramaVerifyFixtures.Plan(checks: [DramaVerifyFixtures.Check()]) with { StoryletId = "ladder.2b" };
        var discards = new List<ExtractionDiscard>();
        var facts = LiteraryEvidence.KeepNewFacts(
            [DramaVerifyFixtures.Fact("becky", "intimacy-step", plannedCheckId: "kiss", evidence: passage)],
            literary ? [passage] : [],
            discards,
            literary ? LiteraryEvidence.WithoutPassages(passage, [passage]) : passage);
        var reconciliation = FactReconciler.Reconcile(new ReconciliationRequest(
            plan, facts, [DramaVerifyFixtures.FactType("intimacy-step", OutcomeClass.Crossing)],
            DramaVerifyFixtures.Verified(), DramaVerifyFixtures.Policy()));
        var storylet = Storylet(checks:
        [
            DramaFixtures.Check("kiss", outcomes:
            [
                DramaFixtures.Outcome("cross", effects:
                [
                    "add(agent(wife).affect.arousal, 10)",
                    "fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Public')",
                ]),
            ]),
        ]);
        var oldFact = DramaFixtures.MakeFact("old", "intimacy-step", 100,
            ("a", "becky"), ("b", "dean"), ("code", "2b"));
        var state = DramaFixtures.State(facts: [oldFact]);

        var committed = Commit(
            storylet: storylet, plan: plan, state: state,
            withheldOutcomeCheckIds: reconciliation.UnconfirmedCheckIds);

        Assert.Empty(reconciliation.Violations);
        Assert.Equal(literary ? 0 : 1, committed.NewFacts.Count(fact => fact.FactTypeId == "intimacy-step"));
        Assert.Equal(state.Agents["becky"].Dims["affect.arousal"] + (literary ? 0m : 10m),
            committed.State.Agents["becky"].Dims["affect.arousal"]);
        Assert.Equal(literary ? 1 : 0, discards.Count);
    }
    private const string StepPattern = "exists(fact('intimacy-step', {a: wife, b: other, code: '2b'}))";

    [Fact]
    public void Commit_AppliesTheStoryletAndOutcomeEffects()
    {
        var result = Commit();

        var attention = result.DimensionUpdates.Single(update => update.Path == "agent.becky.need.attention");
        Assert.Equal(50m, attention.Before);
        Assert.Equal(55m, attention.After);

        var arousal = result.DimensionUpdates.Single(update => update.Path == "agent.becky.affect.arousal");
        Assert.Equal(30m, arousal.After);

        Assert.Equal(55m, result.State.Agents["becky"].Dims["need.attention"]);
    }

    [Fact]
    public void Commit_RunsTheStagesInTheFixedArchOrder()
    {
        // D-589: the ROUTE beat opens the encounter, so this commit carries the route fact beside the crossing's act.
        var result = Commit(
            extraEffects: ["fact('slipped-away', {a: wife, b: other}, channel: 'Public')"],
            factTypes: [IntimacyStepFactType(), DramaFixtures.MakeFactType("slipped-away")]);

        var stages = result.Steps.Select(step => step.Stage).Distinct().ToList();

        // ARCH-7's order, plus the S1b scene boundary (FINISH-SYSTEM-DESIGN A.1, decision 10): one idempotent writer at
        // the END of the commit, after the effects, the perception/milestone/cooldown stages and before the facts are
        // journaled. It stamps the scene-scoped facts of this step and writes any scene-open/scene-close/climax-event.
        Assert.Equal(
            new[] { "effects", "perception", "influence", "milestone", "cooldown", "scene", "scene-stamp" },
            stages);
    }

    [Fact]
    public void Commit_CapturesAnActIntoThePlantedCamera()
    {
        var camera = DramaFixtures.MakeFact(
            "camera-1",
            "camera-planted",
            1200,
            ("holder", "ken"),
            ("loc", DramaFixtures.LivingRoom)) with { Channel = "Backstory" };

        var result = Commit(state: DramaFixtures.State(facts: [camera]));

        var footage = Assert.Single(result.NewFacts, fact => fact.FactTypeId == "recorded");
        Assert.Equal("becky", footage.Args["a"]);
        Assert.Equal("dean", footage.Args["b"]);
        Assert.Equal("camera", footage.Args["how"]);
        Assert.Equal("ken", footage.Args["holder"]);
        Assert.Equal(DramaFixtures.LivingRoom, footage.Args["loc"]);
        Assert.Equal("camera-1", footage.Args["source"]);
        Assert.Equal("Backstory", footage.Channel);
        Assert.Contains(
            result.Steps,
            step => step.Stage == "camera" && step.Detail.StartsWith(footage.FactId + ":camera-1:", StringComparison.Ordinal));
    }

    [Fact]
    public void Commit_UpdatesPerceiverBeliefsBeforeInfluence()
    {
        var result = Commit();

        var factId = result.NewFacts[0].FactId;
        var detail = $"{factId}:becky";
        var perception = result.Steps.Select((step, index) => (step, index))
            .First(pair => pair.step.Stage == "perception" && pair.step.Detail == detail).index;
        var influence = result.Steps.Select((step, index) => (step, index))
            .First(pair => pair.step.Stage == "influence" && pair.step.Detail == detail).index;

        Assert.True(perception < influence, "the belief update must be applied before the influence effects");

        var belief = result.BeliefUpdates.Single(update => update.HolderId == "becky");
        Assert.Equal("intimacy-step(a=becky,b=dean,code=2b)", belief.PropositionKey);
        Assert.True(belief.BelievedValue);
        // The belief is scored from its evidence: the fact type is Observable, and the engine stamps the fact it came
        // from and the person it is about (AWARENESS-PROFILES-FIT section 1). The fixture's own declared 1.0 is the
        // content's prior for a DIRECT effect; a perception belief takes the evidence strength.
        Assert.Equal(0.9m, belief.Confidence);
        Assert.Equal(2, belief.Level);
        Assert.Equal("dean", belief.AboutAgentId);
        Assert.False(string.IsNullOrEmpty(belief.SourceFactId));

        var guilt = result.DimensionUpdates.Single(update => update.Path == "agent.becky.affect.guilt");
        Assert.Equal(4m, guilt.After);
        Assert.Equal(4m, result.State.Agents["becky"].Dims["affect.guilt"]);
    }

    [Fact]
    public void Commit_PrivateFactCreatesABeliefOnlyForTheHolderItsArgsName()
    {
        var storylet = Storylet(
            effects: ["fact('told', {a: wife, b: other}, channel: 'Private')"],
            checks: []);

        var result = Commit(
            storylet,
            factTypes: [ToldFactType()],
            plan: DramaFixtures.Plan("ladder.2b", checks: []));

        // The fact names both becky (a) and dean (b); told's influence names b, so only dean's belief changes. The other
        // named party is not silently given a belief too.
        var belief = Assert.Single(result.BeliefUpdates);
        Assert.Equal("dean", belief.HolderId);
        Assert.Equal("told(a=becky,b=dean)", belief.PropositionKey);
        Assert.True(belief.BelievedValue);
        // Scored from the evidence: `told` is Observable, so the engine stamps 0.9 / level 2, the fact it came from and
        // the person it is about (AWARENESS-PROFILES-FIT section 1). The converter's 0.7 literal is no longer what lands.
        Assert.Equal(0.9m, belief.Confidence);
        Assert.Equal(2, belief.Level);
        Assert.Equal(string.Empty, belief.Pretence);
        Assert.Equal("becky", belief.AboutAgentId);

        Assert.Single(result.State.Beliefs);
        Assert.True(result.State.Beliefs.ContainsKey("dean|told(a=becky,b=dean)"));

        var factId = Assert.Single(result.NewFacts).FactId;
        Assert.Contains(result.Steps, step => step.Stage == "perception" && step.Detail == $"{factId}:dean");
        Assert.DoesNotContain(result.Steps, step => step.Stage == "perception" && step.Detail == $"{factId}:becky");
    }

    /// <summary>
    /// D-619: a lie does not inform its target. <c>lied</c> is recorded for the liar/reader/arc (the fact commits), but
    /// its fact type carries NO influence, so the target husband gets no belief. His suspicion stays a separate fact:
    /// <c>noticed</c> (perceiver a) still writes HIS belief.
    /// </summary>
    [Fact]
    public void Commit_LiedDoesNotInformItsTarget_WhileNoticedStillInformsTheHusband()
    {
        var liedStorylet = DramaFixtures.MakeStorylet(
            "wife.conceal",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1)],
            effects: ["fact('lied', {a: wife, b: husband}, channel: 'Private')"],
            checks: []);
        var lied = Commit(
            liedStorylet,
            factTypes: [LiedFactType()],
            plan: DramaFixtures.Plan("wife.conceal", checks: []));

        Assert.Contains(lied.NewFacts, fact => fact.FactTypeId == "lied");
        Assert.DoesNotContain(lied.BeliefUpdates, update =>
            string.Equals(update.HolderId, "ken", StringComparison.Ordinal)
            && update.PropositionKey.StartsWith("lied(", StringComparison.Ordinal));

        var noticedStorylet = DramaFixtures.MakeStorylet(
            "husband.observe",
            roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", order: 1)],
            effects: ["fact('noticed', {a: husband, b: wife}, channel: 'Private')"],
            checks: []);
        var noticed = Commit(
            noticedStorylet,
            factTypes: [NoticedFactType()],
            plan: DramaFixtures.Plan("husband.observe", checks: []));

        var suspicion = Assert.Single(noticed.BeliefUpdates, update =>
            string.Equals(update.HolderId, "ken", StringComparison.Ordinal)
            && update.PropositionKey.StartsWith("noticed(", StringComparison.Ordinal));
        Assert.True(suspicion.BelievedValue);
        Assert.Equal("noticed(a=ken,b=becky)", suspicion.PropositionKey);
    }

    [Fact]
    public void Commit_PrivateFactThatNamesNoAgentCreatesNoBelief()
    {
        var storylet = Storylet(
            effects: ["fact('rumor', {subject: 'weather'}, channel: 'Private')"],
            checks: []);

        var result = Commit(
            storylet,
            factTypes: [AnyPerceiverFactType("rumor")],
            plan: DramaFixtures.Plan("ladder.2b", checks: []));

        // "AnyPerceiver" is not permission to fall back to the scene: a private fact whose args name no agent has no
        // holder, so the belief channel stays silent instead of inventing a global belief.
        Assert.Empty(result.BeliefUpdates);
        Assert.Empty(result.State.Beliefs);
        Assert.DoesNotContain(result.Steps, step => step.Stage == "perception");
    }

    [Fact]
    public void Commit_CovertFactKeepsInfluencingOnlyItsActorAndNoticers()
    {
        var storylet = Storylet(
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Covert')"],
            checks: [],
            contract: new StoryletContract(
                [],
                [],
                "stop",
                [DramaFixtures.Covert("knee", "other", noticing: [new Noticing("husband", "0.5")])]));

        var result = Commit(
            storylet,
            factTypes: [IntimacyStepFactType()],
            plan: DramaFixtures.Plan("ladder.2b", checks: []),
            noticing: [new ResolvedNoticing("knee", "ken", 0.5m, 0.1m, true)]);

        // The actor (other = dean) and the observer who noticed (husband = ken) perceive the covert fact. becky is in the
        // same room but is neither, so the location rule must not leak it to her.
        Assert.Equal(
            new[] { "dean", "ken" },
            result.BeliefUpdates.Select(update => update.HolderId).OrderBy(id => id, StringComparer.Ordinal));
        Assert.DoesNotContain(result.BeliefUpdates, update => update.HolderId == "becky");
    }

    [Fact]
    public void Commit_PublicFactKeepsInfluencingOnlyAgentsAtTheSceneLocation()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife"),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Kitchen),
                DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
            ]);

        var storylet = Storylet(
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Public')"],
            checks: []);

        var result = Commit(
            storylet,
            factTypes: [IntimacyStepFactType()],
            state: state,
            plan: DramaFixtures.Plan("ladder.2b", checks: []));

        // The fact's args name dean, but dean is in the kitchen: a public fact is perceived by the scene's location, not
        // by the agents its args happen to name.
        Assert.Equal(
            new[] { "becky", "ken" },
            result.BeliefUpdates.Select(update => update.HolderId).OrderBy(id => id, StringComparer.Ordinal));
        Assert.DoesNotContain(result.BeliefUpdates, update => update.HolderId == "dean");
    }

    [Fact]
    public void Commit_RecordsTheDeclaredMilestoneFact()
    {
        var result = Commit();

        var milestone = result.Milestones.Single(update => update.MilestoneId == "crossing");
        Assert.Equal("arc.affair", milestone.RecognizerId);

        var fact = result.NewFacts.Single(candidate => candidate.FactId == milestone.FactId);
        Assert.True(fact.IsMilestone);
        Assert.Equal(StateCommitter.MilestoneFactType, fact.FactTypeId);
    }

    [Fact]
    public void Commit_SkipsAMilestoneBoundToAnOutcomeThatWasNotTaken()
    {
        var storylet = Storylet(milestones: [new StoryletMilestone("arc.affair", "resisted", "resist")]);

        var result = Commit(storylet);

        Assert.DoesNotContain(result.Milestones, update => update.MilestoneId == "resisted");
    }

    [Fact]
    public void Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing()
    {
        var recognizer = DramaFixtures.MakeRecognizer(
            "arc.affair",
            milestones: [new Milestone("crossing", "crossing", false, StepPattern)],
            basins: [new Basin("crossed", "crossed", "ending.crossed", StepPattern, ["closing:crossed"])]);
        var closing = DramaFixtures.Closing("closing.arc.affair.crossed", "arc.affair:crossed");

        var result = Commit(recognizers: [recognizer], storylets: [Storylet(), closing]);

        var instance = Assert.Single(result.Arcs);
        Assert.Equal("crossed", instance.Basin);
        Assert.NotNull(result.State.Arcs);
        Assert.Equal("crossed", Assert.Single(result.State.Arcs!).Basin);
        // The arc closed; the story did not. Session completion is the timeline's job, not a basin's.
        Assert.Null(result.Completion);
        Assert.DoesNotContain(result.Steps, step => step.Stage == "completion");
    }

    [Fact]
    public void Commit_WritesTheDeclaredCooldownKeys()
    {
        var result = Commit();

        var cooldown = Assert.Single(result.Cooldowns);
        Assert.Equal("storylet:ladder.2b", cooldown.Key);
        Assert.Equal(360, cooldown.UntilMinute);
        Assert.Null(cooldown.UntilStep);
        Assert.Equal(360, result.State.Cooldowns["storylet:ladder.2b"].UntilMinute);
    }

    [Fact]
    public void Commit_BindingScopedCooldownUsesTheInitiator()
    {
        var storylet = Storylet(cooldown: new StoryletCooldown(null, 2, new BindingScope()));

        var result = Commit(storylet);

        var cooldown = Assert.Single(result.Cooldowns);
        Assert.Equal("binding:ladder.2b:becky", cooldown.Key);
        // UntilStep is the first ALLOWED step: commit at step 1 with steps: 2 blocks steps 2 and 3, so it writes 4.
        // (It used to write 3, which let step 2 through — the one-step off-by-one.)
        Assert.Equal(4, cooldown.UntilStep);
    }

    [Fact]
    public void Commit_AppliesMoveEffectsToPresence()
    {
        var storylet = Storylet(effects: ["move(other, 'garden')"]);

        var result = Commit(storylet);

        Assert.Equal(DramaFixtures.Garden, result.State.Agents["dean"].LocationId);
        Assert.Equal(DramaFixtures.LivingRoom, result.State.Agents["becky"].LocationId);
    }

    /// <summary>
    /// Session 6064da8e steps 7/9: a watcher storylet's own move_to put the husband in the pair's room, but the placement
    /// snapshot was taken from a working map that still held his previous room. Prose `moved` then walked him to the
    /// hallway/garden, leaving the pair alone and making the follow eligible again on the next beat. The authored effect
    /// is the beat's authority: the working map must include it before prose integrity runs.
    /// </summary>
    [Fact]
    public void Commit_AnAuthoredMoveToIsInTheWorkingMap_BeforeProsePlacementIntegrity() 
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
                DramaFixtures.Agent("ken", "husband", location: "den"),
            ]);
        var follow = DramaFixtures.MakeStorylet(
            "conceal.watcher.follow",
            roles:
            [
                DramaFixtures.Role("husband"),
                DramaFixtures.Role("wife", order: 1),
                DramaFixtures.Role("other", order: 2),
            ],
            effects: ["move_to('husband', 'wife')"],
            checks: []);
        var movedAway = DramaFixtures.MakeFact(
            "moved-prose", "moved", 240, ("a", "ken"), ("loc", DramaFixtures.LivingRoom));
        var movedType = new FactTypeEntry(
            "moved",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("loc", FactArgType.Location, false)],
                [],
                [],
                false,
                "A character moves to the named place.",
                PresenceEffect: PresenceEffect.Move));

        var result = Commit(
            storylet: follow,
            state: state,
            factTypes: [movedType],
            plan: DramaFixtures.Plan(
                "conceal.watcher.follow",
                checks: [],
                sceneLocationId: DramaFixtures.Garden,
                arrivedAgentIds: ["ken"]),
            sceneLocationId: DramaFixtures.Garden,
            proseFacts: [movedAway]);

        Assert.Equal(DramaFixtures.Garden, result.State.Agents["ken"].LocationId);
        Assert.Contains(result.Steps, step =>
            step.Stage == "presence-rejected" && step.Detail.EndsWith(":ken", StringComparison.Ordinal));
    }

    /// <summary>
    /// D-621 R2-06: the husband is in the garden (the beat's own room) while the pair is in the living room. The
    /// authored withdraw moves him to the kitchen; a prose `moved` back to the pair's living room must be rejected even
    /// though the staged place (his own room) is the garden, not the pair's room.
    /// </summary>
    [Fact]
    public void Commit_ProseReturnToThePairRoom_IsRejectedAfterWithdraw()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Garden),
            ]);
        var withdraw = DramaFixtures.MakeStorylet(
            "facilitate.give-the-room.test",
            roles:
            [
                DramaFixtures.Role("husband"),
                DramaFixtures.Role("wife", order: 1),
                DramaFixtures.Role("other", order: 2),
            ],
            effects: ["withdraw('husband')"],
            checks: []);
        var movedBack = DramaFixtures.MakeFact(
            "moved-prose", "moved", 240, ("a", "ken"), ("loc", DramaFixtures.LivingRoom));
        var movedType = new FactTypeEntry(
            "moved",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Presence,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("loc", FactArgType.Location, false)],
                [],
                [],
                false,
                "A character moves to the named place.",
                PresenceEffect: PresenceEffect.Move));

        var result = Commit(
            storylet: withdraw,
            state: state,
            factTypes: [movedType],
            plan: DramaFixtures.Plan(
                "facilitate.give-the-room.test",
                checks: [],
                sceneLocationId: DramaFixtures.Garden),
            sceneLocationId: DramaFixtures.Garden,
            proseFacts: [movedBack]);

        Assert.Equal(DramaFixtures.Kitchen, result.State.Agents["ken"].LocationId);
        Assert.Contains(result.Steps, step =>
            step.Stage == "presence-rejected"
            && string.Equals(step.Detail, $"{PairPlacementIntegrity.Code}:ken", StringComparison.Ordinal));
    }

    [Fact]
    public void Commit_LeavesTheInputStateUntouched()
    {
        var state = DramaFixtures.State();
        var factsBefore = state.Facts.Count;

        Commit(state: state);

        Assert.Equal(50m, state.Agents["becky"].Dims["need.attention"]);
        Assert.Equal(factsBefore, state.Facts.Count);
        Assert.Empty(state.Cooldowns);
    }

    [Fact]
    public void Commit_AdvancesTheRngIndexesFromThePlanDraws()
    {
        var plan = DramaFixtures.Plan("ladder.2b", draws: [new RngDraw("director.select", 4, 0.5m, "select")]);

        var result = Commit(plan: plan);

        Assert.Equal(5L, result.State.Rng["director.select"]);
    }

    [Fact]
    public void Commit_ThrowsWhenACommittedFactTypeIsNotInTheCatalog()
    {
        var storylet = Storylet(
            effects: ["fact('unknown-type', {a: wife}, channel: 'Public')"],
            checks: []);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Commit(storylet, plan: DramaFixtures.Plan("ladder.2b")));

        Assert.Equal("DRAMA-CFG-001", ex.Code);
    }

    [Fact]
    public void Commit_ThrowsWhenAnEffectWritesLocationPrivacy()
    {
        var storylet = Storylet(effects: ["set(location(wife).privacy, 10)"], checks: []);

        var ex = Assert.Throws<DramaConfigurationException>(
            () => Commit(storylet, plan: DramaFixtures.Plan("ladder.2b")));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void Commit_ThrowsWhenTheStoryletDeclaresNoCooldownEnd()
    {
        var storylet = Storylet(cooldown: new StoryletCooldown(null, null, new StoryletScope()));

        var ex = Assert.Throws<DramaConfigurationException>(() => Commit(storylet));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    /// <summary>
    /// Session c645aadc step 9 (2026-12-07): the prose extraction minted `intimacy-step 6a` (the pair reversed) on the
    /// finish beat - a titfuck read as mutual oral. The finish's `act` is the rung truth; a finish step may not put a prose
    /// rung into the ladder.
    /// </summary>
    [Fact]
    public void AFinishBeat_DropsAProseIntimacyStep()
    {
        var finish = DramaFixtures.MakeStorylet(
            "finish.him",
            tags: ["finish"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["add(agent(other).affect.arousal, 4)"]);
        var rung = DramaFixtures.MakeFact(
            "f9", "intimacy-step", clockMinute: 119,
            ("a", "dean"), ("b", "becky"), ("code", "6a"), ("scene", 1m));

        var result = Commit(storylet: finish, proseFacts: [rung], plan: DramaFixtures.Plan("finish.him", checks: []));

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "intimacy-step");
    }

    /// <summary>
    /// Session c645aadc steps 6/10 (2026-12-07): a deferral read as a refusal. Step 6 ("Don't ask me why I'm here") wrote
    /// `boundary-asserted` and `backed-off`; step 10 ("Not yet") wrote `backed-off` alone. A boundary needs a staged
    /// act/advance to be a NO to; a backing-off needs a refusal fact to answer.
    /// </summary>
    [Fact]
    public void ADeferralBeat_DropsTheBoundaryAndTheBackedOff()
    {
        var slip = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            tags: ["agenda:conceal"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('slipped-away', {a: wife, b: other, how: 'unnoticed'}, channel: 'Public')"]);
        var boundary = DramaFixtures.MakeFact(
            "f6", "boundary-asserted", clockMinute: 89, ("a", "becky"), ("b", "dean"), ("scene", 0m));
        var backed = DramaFixtures.MakeFact("f7", "backed-off", clockMinute: 89, ("a", "dean"), ("b", "becky"));

        var result = Commit(
            storylet: slip,
            factTypes:
            [
                IntimacyStepFactType(),
                DramaFixtures.MakeFactType("slipped-away"),
                DramaFixtures.MakeFactType("boundary-asserted"),
                DramaFixtures.MakeFactType("backed-off"),
            ],
            proseFacts: [boundary, backed],
            plan: DramaFixtures.Plan("brief.slip-away", checks: []));

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId is "boundary-asserted" or "backed-off");
    }

    [Fact]
    public void ARefusalOnARefusedAdvance_KeepsTheBoundaryAndTheBackedOff()
    {
        // A genuine refusal: the beat stages an ADVANCE and it is refused (the advance-refused fact). The boundary is a
        // NO to that advance, and the backing-off answers it. (A LANDED act still drops the refusal - D-197 - so the
        // positive case is the refused advance, not a landed act.)
        var beat = DramaFixtures.MakeStorylet(
            "cover.pair.take",
            tags: ["content:concealment"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: []);
        var refused = DramaFixtures.MakeFact(
            "f7", "advance-refused", clockMinute: 100, ("a", "becky"), ("b", "dean"), ("scene", 1m));
        var boundary = DramaFixtures.MakeFact(
            "f8", "boundary-asserted", clockMinute: 100, ("a", "becky"), ("b", "dean"), ("scene", 1m));
        var backed = DramaFixtures.MakeFact("f9", "backed-off", clockMinute: 100, ("a", "dean"), ("b", "becky"));

        var result = Commit(
            storylet: beat,
            factTypes:
            [
                IntimacyStepFactType(),
                DramaFixtures.MakeFactType("advance-refused"),
                DramaFixtures.MakeFactType("boundary-asserted"),
                DramaFixtures.MakeFactType("backed-off"),
            ],
            proseFacts: [refused, boundary, backed],
            plan: DramaFixtures.Plan("cover.pair.take", checks: []));

        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "boundary-asserted");
        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "backed-off");
    }

    [Fact]
    public void Commit_RunsPostCrossingAndBetrayalBeforeSightings_PreservingFactIdSequence()
    {
        var baseStorylet = DramaFixtures.MakeStorylet(
            "ladder.3a",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '3a'}, channel: 'Private')"],
            checks: []);
        var storylet = baseStorylet with
        {
            Payload = baseStorylet.Payload with
            {
                BetrayalGravity = 50,
                BetrayalWhat = "a handjob",
            },
        };
        var position = new PositionPlan(
            "becky",
            AgentControl.Engine,
            new BeatContract("becky", [], [], "stop", "tempo.steady", 4, new WordRange(40, 80), [], [], []));
        var plan = DramaFixtures.Plan("ladder.3a", checks: []) with { Positions = [position] };

        var result = Commit(storylet: storylet, plan: plan);

        var crossingStepIndex = result.Steps.Select((step, idx) => (step, idx)).First(pair => pair.step.Stage == "crossing").idx;
        var betrayalStepIndex = result.Steps.Select((step, idx) => (step, idx)).First(pair => pair.step.Stage == "betrayal").idx;
        var sightingStepIndex = result.Steps.Select((step, idx) => (step, idx)).First(pair => pair.step.Stage == "sighting").idx;

        Assert.True(crossingStepIndex < betrayalStepIndex);
        Assert.True(betrayalStepIndex < sightingStepIndex);

        var crossedFactIndex = result.NewFacts.Select((fact, idx) => (fact, idx)).First(pair => pair.fact.FactTypeId == PostCrossing.CrossedFactType).idx;
        var betrayalFactIndex = result.NewFacts.Select((fact, idx) => (fact, idx)).First(pair => pair.fact.FactTypeId == BetrayalGravity.ActFactType).idx;
        var sightingFactIndex = result.NewFacts.Select((fact, idx) => (fact, idx)).First(pair => pair.fact.FactTypeId == SightingWriter.SeenFactType).idx;

        Assert.True(crossedFactIndex < betrayalFactIndex);
        Assert.True(betrayalFactIndex < sightingFactIndex);
    }

    [Fact]
    public void Commit_RunsBeatBookkeepingBeforeArcRecognizerAndSceneBoundary()
    {
        var resisted = new ResolvedCheck("crossing", OutcomeClass.Crossing, "becky", new PropensityTerms(1m, 1m, 1m), 0.9m, "resist");
        var storylet = Storylet(milestones: [new StoryletMilestone("arc.wear", "worn", "resist")]);
        var recognizer = DramaFixtures.MakeRecognizer(
            "arc.wear",
            milestones: [new Milestone("worn", "worn", false, "exists(fact('scene-open', {a: wife, b: other})) && dyad(wife, other).refusalWear > 0")],
            basins:
            [
                new Basin("worn-down", "worn-down", "ending.worn", "dyad(wife, other).refusalWear > 0", ["closing:worn"]),
                new Basin("unworn", "unworn", "ending.unworn", "dyad(wife, other).refusalWear < 0", ["closing:unworn"]),
            ]);
        var openSceneFact = DramaFixtures.MakeFact("open-1", SceneBoundary.OpenFactType, 200, ("a", "becky"), ("b", "dean"), ("scene", 1m));
        var state = DramaFixtures.State(facts: [openSceneFact]);

        var result = Commit(
            storylet: storylet,
            recognizers: [recognizer],
            state: state,
            plan: DramaFixtures.Plan("ladder.2b", checks: [resisted]),
            sceneSatiety: "dyad(wife, other).refusalWear > 0");

        var bookkeepingIndex = result.Steps.Select((step, idx) => (step, idx)).First(pair => pair.step.Stage == "bookkeeping").idx;
        var arcIndex = result.Steps.Select((step, idx) => (step, idx)).First(pair => pair.step.Stage == "arc").idx;
        var sceneIndex = result.Steps.Select((step, idx) => (step, idx)).First(pair => pair.step.Stage == "scene").idx;

        Assert.True(bookkeepingIndex < arcIndex);
        Assert.True(arcIndex < sceneIndex);
        Assert.Equal("worn-down", Assert.Single(result.Arcs).Basin);
        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
    }

    [Theory]
    [InlineData("husband.watchful", false, null)]
    [InlineData("husband.check-in", true, null)]
    [InlineData("facilitate.ask-for-it", true, "content:facilitate")]
    [InlineData("husband.interrupt", true, "content:interrupt")]
    [InlineData("husband.confront", true, "agenda:confront")]
    [InlineData("facilitate.arrange-to-watch.covert", false, "content:facilitate")]
    public void OnlyAnOpenHusbandAction_ReleasesConcealment_NotPassiveWatching(
        string id, bool releases, string? actionTag)
    {
        var state = DramaFixtures.State(facts:
        [
            DramaFixtures.MakeFact("hidden", "concealed", args:
                [("agent", (object)"ken"), ("cover", (object)"dark")]),
        ]);
        var storylet = DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "husband",
            intentionPredicate: "agent(husband).need.attention >= 0",
            intentionStrength: "agent(husband).need.attention",
            tags: actionTag is not null
                ? ["agenda:watchful", actionTag]
                : id == "husband.watchful" ? ["agenda:watchful"] : [],
            roles: [DramaFixtures.Role("husband")],
            preconditions: "true",
            interest: "10");
        var plan = DramaFixtures.Plan(id);

        var result = Commit(storylet: storylet, plan: plan, state: state);

        Assert.Equal(releases, result.NewFacts.Any(fact =>
            fact.FactTypeId == "concealed"
            && fact.Args.TryGetValue("agent", out var agent)
            && agent is string agentId
            && agentId == "ken"
            && fact.Args.TryGetValue("cover", out var cover)
            && cover is string coverText
            && coverText == "none"));
    }

    private static CommitResult Commit(
        StoryletEntry? storylet = null,
        IReadOnlyList<ArcRecognizerEntry>? recognizers = null,
        IReadOnlyList<StoryletEntry>? storylets = null,
        IReadOnlyList<FactTypeEntry>? factTypes = null,
        DramaState? state = null,
        StepPlan? plan = null,
        IReadOnlyList<ResolvedNoticing>? noticing = null,
        string sceneLocationId = DramaFixtures.LivingRoom,
        IReadOnlyList<Fact>? proseFacts = null,
        bool verified = true,
        IReadOnlyList<string>? extraEffects = null,
        IReadOnlyList<string>? withheldOutcomeCheckIds = null,
        string? sceneSatiety = null)
    {
        var resolved = storylet ?? Storylet();
        var resolvedPlan = plan ?? DramaFixtures.Plan("ladder.2b", checks: [Crossed()]);

        return StateCommitter.Commit(new CommitInput(
            state ?? DramaFixtures.State(),
            resolvedPlan,
            resolved,
            factTypes ?? [IntimacyStepFactType()],
            recognizers ?? Array.Empty<ArcRecognizerEntry>(),
            storylets ?? [resolved],
            noticing ?? Array.Empty<ResolvedNoticing>(),
            DramaFixtures.Timeframe(),
            DramaFixtures.Settings(),
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 30m,
                [DramaFixtures.Garden] = 80m,
            },
            DramaFixtures.LocationMap(),
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            sceneLocationId,
            DramaFixtures.FactIds(),
            Verified: verified,
            ExtraEffects: extraEffects,
            WithheldOutcomeCheckIds: withheldOutcomeCheckIds,
            SceneSatiety: sceneSatiety),
            proseFacts ?? []);
    }

    private static ResolvedCheck Crossed()
        => new("crossing", OutcomeClass.Crossing, "becky", new PropensityTerms(1m, 1m, 1m), 0.1m, "cross");

    private static StoryletEntry Storylet(
        IReadOnlyList<string>? effects = null,
        IReadOnlyList<StoryletMilestone>? milestones = null,
        StoryletCooldown? cooldown = null,
        IReadOnlyList<StoryletCheck>? checks = null,
        StoryletContract? contract = null)
        => DramaFixtures.MakeStorylet(
            "ladder.2b",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: effects ?? ["add(agent(wife).need.attention, 5)"],
            checks: checks ?? [CrossingCheck()],
            milestones: milestones ?? [new StoryletMilestone("arc.affair", "crossing", "cross")],
            cooldown: cooldown ?? new StoryletCooldown(60, null, new StoryletScope()),
            contract: contract);

    private static StoryletCheck CrossingCheck()
        => DramaFixtures.Check(
            "crossing",
            outcomes:
            [
                DramaFixtures.Outcome(
                    "cross",
                    effects:
                    [
                        "add(agent(wife).affect.arousal, 10)",
                        "fact('intimacy-step', {a: wife, b: other, code: '2b'}, channel: 'Public')",
                    ]),
                DramaFixtures.Outcome("resist"),
            ]);

    /// <summary>
    /// D-124 / D-090 (C3, 2026-12-01): the extraction is a MODEL, so a prose claim may not write a stance the night has
    /// already moved past. The measured b8141d12 flip (refuses → unaware with no beat in between) is refused by name, the
    /// prior stance stands, and the step commits — the same per-fact-claim shape as the unknown-agent rejection.
    /// </summary>
    [Fact]
    public void Commit_RefusesAProseStanceThatMovesTheNightBackwards()
    {
        var prior = DramaFixtures.MakeFact(
            "stance-1", "husband-stance", 1200, ("a", "ken"), ("b", "becky"), ("stance", "suspects"));
        var regression = DramaFixtures.MakeFact(
            "stance-2", "husband-stance", 1200, ("a", "ken"), ("b", "becky"), ("stance", "unaware"));

        var result = Commit(
            state: DramaFixtures.State(facts: [prior]),
            factTypes: [HusbandStanceFactType(), IntimacyStepFactType()],
            proseFacts: [regression]);

        var rejection = Assert.Single(result.FactRejections);
        Assert.Equal(HusbandStance.Code, rejection.Code);
        Assert.Equal("unaware", rejection.Value);
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactId == "stance-2");
        Assert.Contains(result.Steps, step => step.Stage == "extract-rejected" && step.Detail == HusbandStance.Code);
        Assert.Equal("suspects", HusbandStance.Current(result.State.Facts));
    }

    /// <summary>A prose stance that moves the night FORWARD is a legitimate change and commits like any other fact.</summary>
    [Fact]
    public void Commit_KeepsAProseStanceThatMovesForward()
    {
        var prior = DramaFixtures.MakeFact(
            "stance-1", "husband-stance", 1200, ("a", "ken"), ("b", "becky"), ("stance", "unaware"));
        var advance = DramaFixtures.MakeFact(
            "stance-2", "husband-stance", 1200, ("a", "ken"), ("b", "becky"), ("stance", "suspects"));

        var result = Commit(
            state: DramaFixtures.State(facts: [prior]),
            factTypes: [HusbandStanceFactType(), IntimacyStepFactType()],
            proseFacts: [advance]);

        Assert.Empty(result.FactRejections);
        Assert.Contains(result.NewFacts, fact => fact.FactId == "stance-2");
        Assert.Equal("suspects", HusbandStance.Current(result.State.Facts));
    }

    private static FactTypeEntry HusbandStanceFactType()
        => DramaFixtures.MakeFactType("husband-stance");

    private static FactTypeEntry IntimacyStepFactType()
        => DramaFixtures.MakeFactType(
            "intimacy-step",
            influence:
            [
                new FactInfluence(
                    "AnyPerceiver",
                    [
                        "believe(perceiver, fact('intimacy-step', {a: a, b: b, code: code}), value: true, confidence: 1, level: 2, pretence: 'None')",
                        "add(agent(perceiver).affect.guilt, 4)",
                    ]),
            ]);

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
                        ["believe(perceiver, fact('told', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
                ],
                true,
                "test fact"));

    private static FactTypeEntry LiedFactType()
        => new(
            "lied",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Disclosure,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                [],
                [],
                true,
                "test fact"));

    private static FactTypeEntry NoticedFactType()
        => new(
            "noticed",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Perception,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                [],
                [
                    new FactInfluence(
                        "a",
                        ["believe(perceiver, fact('noticed', {a: a, b: b}), value: true, confidence: 0.7, level: 2, pretence: '')"]),
                ],
                true,
                "test fact"));

    private static FactTypeEntry AnyPerceiverFactType(string id)
        => new(
            id,
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Perception,
                [],
                [],
                [
                    new FactInfluence(
                        "AnyPerceiver",
                        ["believe(perceiver, fact('" + id + "', {}), value: true, confidence: 1, level: 2, pretence: 'None')"]),
                ],
                false,
                "test fact"));

    /// <summary>
    /// D-122 change 4 (2026-11-28): THE RUNG IS EARNED, NOT ASSUMED. A beat whose last attempt did not verify writes no
    /// intimacy-step - the page happened, the rung did not - and every other effect of the beat still applies. A verified beat
    /// writes its own code. Without this the failed beat anchors the chain at the act's low code, which is why the sequence
    /// repeated instead of climbing (session 65f7ef4d).
    /// </summary>
    [Fact]
    public void Commit_DoesNotWriteTheRung_WhenTheLastAttemptDidNotVerify()
    {
        var failed = Commit(verified: false);

        Assert.DoesNotContain(failed.NewFacts, fact => fact.FactTypeId == "intimacy-step");
        // The page still happened: the beat's other effects apply (the storylet-level attention delta commits as usual).
        Assert.Equal(55m, failed.State.Agents["becky"].Dims["need.attention"]);
        Assert.Contains(failed.Steps, step => step.Stage == "effects" && step.Detail.StartsWith("rung-not-verified", StringComparison.Ordinal));
    }

    [Fact]
    public void Commit_WritesItsOwnCode_WhenTheLastAttemptVerified()
    {
        var passed = Commit(verified: true);

        var rung = Assert.Single(passed.NewFacts.Where(fact => fact.FactTypeId == "intimacy-step"));
        Assert.Equal("2b", rung.Args["code"]);
    }

    /// <summary>
    /// D-122 change 4 (2026-11-28, operator): FINISH-IN-ACT IS THE EARNED EVENT. An unverified beat writes no rung, but a beat that
    /// lands the FINISH must still record it - the finish is the event, and skipping it would strand the closure. This is the
    /// finish-in-act shape: the rung is skipped, the finish applies.
    /// </summary>
    [Fact]
    public void AnUnverifiedLadderBeat_DoesNotAdmitAnExtractedRivalRung()
    {
        var candidate = DramaFixtures.MakeStorylet(
            "act.test",
            tags: ["ladder"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '3b'}, channel: 'Private')"],
            checks: []);
        var extracted = DramaFixtures.MakeFact(
            "prose-rung", "intimacy-step", 1200,
            ("a", "becky"), ("b", "dean"), ("code", "5a"), ("scene", 1m));

        var result = Commit(
            storylet: candidate,
            factTypes: [IntimacyStepFactType()],
            plan: DramaFixtures.Plan("act.test", checks: []),
            proseFacts: [extracted],
            verified: false);

        // The authored 3b is withheld because the prose failed verification; the extraction's 5a may not stand in.
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "intimacy-step");
    }

    [Fact]
    public void Commit_ProspectiveOpeningWithUnverifiedRung_DoesNotThrowMissingLifecycleFact()
    {
        var candidate = DramaFixtures.MakeStorylet(
            "act.kiss.test",
            tags: ["ladder"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c'}, channel: 'Private')"],
            checks: []);
        var prospectivePlan = DramaFixtures.Plan("act.kiss.test", stepIndex: 4, checks: []) with
        {
            EncounterId = EncounterId.ForOpening(4, 1),
            MaxOtherMen = 2,
        };

        var result = Commit(
            storylet: candidate,
            factTypes: [IntimacyStepFactType()],
            plan: prospectivePlan,
            verified: false);

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "intimacy-step");
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.OpenFactType);
    }

    [Fact]
    public void Commit_SkipsTheRungButKeepsTheFinish_OnAnUnverifiedFinishInActBeat()
    {
        var storylet = Storylet(
            effects:
            [
                "fact('intimacy-step', {a: wife, b: other, code: '8g'}, channel: 'Private')",
                "fact('finish', {a: other, b: wife, act: 'intercourse', position: 'Pounding'}, channel: 'Public')",
            ],
            checks: []);

        var result = Commit(
            storylet: storylet,
            plan: DramaFixtures.Plan("ladder.2b", checks: []),
            factTypes: [IntimacyStepFactType(), FinishFactType()],
            verified: false);

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "intimacy-step");
        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "finish");
    }

    /// <summary>
    /// D-513 (session 4f9d522b step 12): the plan's act-response refusal must not close a scene that its own landed
    /// act opens. The act's committed rung remains the state truth; the contradictory engine refusal is suppressed.
    /// </summary>
    [Fact]
    public void Commit_ALandedAct_SuppressesTheSamePlansEngineRefusal()
    {
        var act = DramaFixtures.MakeStorylet(
            "act.penetrative.standing",
            tags: ["ladder"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '7b'}, channel: 'Private')"],
            checks: []);

        var result = Commit(
            storylet: act,
            plan: DramaFixtures.Plan("act.penetrative.standing", checks: []),
            factTypes:
            [
                IntimacyStepFactType(),
                DramaFixtures.MakeFactType("advance-answered"),
                DramaFixtures.MakeFactType("advance-refused"),
            ],
            verified: true,
            extraEffects:
            [
                "fact('advance-answered', {a: 'dean', b: 'becky', kind: 'act', beat: 'act.penetrative.standing', verdict: 'refuse', score: 0.96}, channel: 'Private')",
                "fact('advance-refused', {a: 'dean', b: 'becky', beat: 'agenda:pursue:approach'}, channel: 'Private')",
            ]);

        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "intimacy-step");
        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "advance-answered");
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "advance-refused");
    }

    /// <summary>
    /// D-513: a verified step whose only rung is in a WITHHELD outcome did not land that act. Its engine refusal is
    /// real, must survive, and reaches the boundary; suppression is not "a ladder storylet existed" — it is the rung.
    /// </summary>
    [Fact]
    public void Commit_AWithheldOutcome_DoesNotSuppressTheEngineRefusal()
    {
        var result = Commit(
            storylet: Storylet(),
            plan: DramaFixtures.Plan("ladder.2b", checks: [Crossed()]),
            factTypes:
            [
                IntimacyStepFactType(),
                DramaFixtures.MakeFactType("advance-answered"),
                DramaFixtures.MakeFactType("advance-refused"),
            ],
            verified: true,
            extraEffects:
            [
                "fact('advance-answered', {a: 'becky', b: 'dean', kind: 'act', beat: 'ladder.2b', verdict: 'refuse', score: 0.4}, channel: 'Private')",
                "fact('advance-refused', {a: 'becky', b: 'dean', beat: 'agenda:pursue:approach'}, channel: 'Private')",
            ],
            withheldOutcomeCheckIds: ["crossing"]);

        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "intimacy-step");
        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "advance-refused");
    }

    [Fact]
    public void TheFinishStep_WritesTheClose_ButKeepsTheWatcherConcealedForTheResolve()
    {
        // D-376 (session 930219cc step 14): the terminal finish writes scene-close, but the watcher has the finish itself to
        // watch. The release is the resolve's job; moving him here is what put him in the living room for the cleanup.
        var state = WatcherState(seen: true);
        var finish = FinishStorylet();

        var result = Commit(
            storylet: finish,
            state: state,
            plan: DramaFixtures.Plan("finish.test", checks: []),
            factTypes: LifecycleFactTypes());

        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "scene-close");
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "concealed");
        Assert.DoesNotContain(result.Moves, move => move.AgentId == "ken");
        Assert.Equal(DramaFixtures.Garden, result.State.Agents["ken"].LocationId);
    }

    [Fact]
        public void TheResolveStep_WaitsForTheRenderedWatcherReturn()
    {
        var state = WatcherState(seen: true);
        var finish = FinishStorylet();
        var finished = Commit(
            storylet: finish,
            state: state,
            plan: DramaFixtures.Plan("finish.test", checks: []),
            factTypes: LifecycleFactTypes());

        var resolve = DramaFixtures.MakeStorylet(
            "finishresolve.facial.feed",
            tags: ["finish-resolve", "content:finish-resolve"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('finish-resolved', {a: wife, b: other, how: 'feed'}, channel: 'Private')"],
            checks: [],
            contract: new StoryletContract([], [], "finish", []));

            var resolved = Commit(
            storylet: resolve,
            state: finished.State,
            plan: DramaFixtures.Plan("finishresolve.facial.feed", checks: []),
            factTypes: LifecycleFactTypes());

            Assert.Contains(resolved.NewFacts, fact => fact.FactTypeId == "finish-resolved");
            Assert.DoesNotContain(resolved.NewFacts, fact => fact.FactTypeId == "concealed");
            Assert.DoesNotContain(resolved.Moves, move => move.AgentId == "ken");
            Assert.Equal(DramaFixtures.Garden, resolved.State.Agents["ken"].LocationId);
            Assert.True(WatcherReturn.AwaitingReturn(resolved.State.Facts, "ken", "becky", 1));

            var watcherReturn = DramaFixtures.MakeStorylet(
                "conceal.watcher.return",
                tags: ["content:concealment", WatcherReturnFacts.WatcherReturnTag],
                roles: [DramaFixtures.Role("husband"), DramaFixtures.Role("wife", renders: false, order: 1), DramaFixtures.Role("other", renders: false, order: 2)],
                effects: [$"fact('{WatcherReturn.WatcherReturnedFactType}', {{a: husband}}, channel: 'Private')"],
                checks: [],
                contract: new StoryletContract([], [], "returned", []));

            var returned = Commit(
                storylet: watcherReturn,
                state: resolved.State,
                plan: DramaFixtures.Plan("conceal.watcher.return", checks: []),
                factTypes: [.. LifecycleFactTypes(), DramaFixtures.MakeFactType(WatcherReturn.WatcherReturnedFactType)]);

            var release = Assert.Single(returned.NewFacts, fact =>
            fact.FactTypeId == "concealed" && string.Equals(fact.Args["agent"] as string, "ken", StringComparison.Ordinal));
        Assert.Equal("none", release.Args["cover"]);
            Assert.Contains(returned.Moves, move =>
            move.AgentId == "ken" && string.Equals(move.LocationId, DramaFixtures.LivingRoom, StringComparison.Ordinal));
            Assert.Equal(DramaFixtures.LivingRoom, returned.State.Agents["ken"].LocationId);
            Assert.False(WatcherReturn.AwaitingReturn(returned.State.Facts, "ken", "becky", 1));
    }

    [Fact]
    public void AClosedEncounter_WithoutASurvivingWifeSighting_DoesNotInventAWatcherReturn()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Garden),
            ],
            facts:
            [
                DramaFixtures.MakeFact("open-1", "scene-open", 100, ("a", "becky"), ("b", "dean"), ("scene", 1m)),
                DramaFixtures.MakeFact("concealed-1", "concealed", 110, ("agent", "ken"), ("cover", "dark")),
                DramaFixtures.MakeFact("finish-1", "finish", 120, ("a", "dean"), ("b", "becky")),
                DramaFixtures.MakeFact("close-1", "scene-close", 120, ("a", "becky"), ("b", "dean")),
            ]);

        var resolve = DramaFixtures.MakeStorylet(
            "finishresolve.facial.feed",
            tags: ["finish-resolve", "content:finish-resolve"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('finish-resolved', {a: wife, b: other, how: 'feed'}, channel: 'Private')"],
            checks: [],
            contract: new StoryletContract([], [], "finish", []));

        var result = Commit(
            storylet: resolve,
            state: state,
            plan: DramaFixtures.Plan("finishresolve.facial.feed", checks: []),
            factTypes: LifecycleFactTypes());

                Assert.Contains(result.NewFacts, fact => fact.FactTypeId == "finish-resolved");
        Assert.DoesNotContain(result.Moves, move => move.AgentId == "ken");
        Assert.DoesNotContain(result.NewFacts, fact =>
            fact.FactTypeId == "concealed" && string.Equals(fact.Args["agent"] as string, "ken", StringComparison.Ordinal));
                // D-378: waiting is a state, but with no sighting there is no rendered return beat to select and no marker is
                // written. Nothing is released or moved, and no destination is invented.
                Assert.True(WatcherReturn.AwaitingReturn(result.State.Facts, "ken", "becky", 1));
                Assert.Null(WatcherReturn.BelievedPlace(result.State.Facts, "becky", "ken"));
                Assert.DoesNotContain(result.State.Facts, fact =>
                    fact.FactTypeId == WatcherReturn.WatcherReturnedFactType);
    }

    private static DramaState WatcherState(bool seen)
    {
        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open-1", "scene-open", 100, ("a", "becky"), ("b", "dean"), ("scene", 1m)),
            DramaFixtures.MakeFact("concealed-1", "concealed", 110, ("agent", "ken"), ("cover", "dark")),
        };
        if (seen)
        {
            facts.Add(DramaFixtures.MakeFact("seen-1", "seen", 120,
                ("observer", "becky"), ("target", "ken"), ("loc", DramaFixtures.LivingRoom)));
        }

        return DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", "wife", location: DramaFixtures.Garden),
                DramaFixtures.Agent("dean", "other", location: DramaFixtures.Garden),
                DramaFixtures.Agent("ken", "husband", location: DramaFixtures.Garden),
            ],
            facts: facts);
    }

    private static StoryletEntry FinishStorylet()
        => DramaFixtures.MakeStorylet(
            "finish.test",
            tags: ["finish", "finish-renderer"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('finish', {a: other, b: wife, act: 'grinding', position: 'Facial Eyes Closed'}, channel: 'Public')"],
            checks: [],
            contract: new StoryletContract([], [], "finish", []));

    private static IReadOnlyList<FactTypeEntry> LifecycleFactTypes()
        =>
        [
            FinishFactType(),
            IntimacyStepFactType(),
            DramaFixtures.MakeFactType("finish-resolved"),
            DramaFixtures.MakeFactType("concealed"),
            DramaFixtures.MakeFactType("seen"),
            DramaFixtures.MakeFactType("scene-open"),
            DramaFixtures.MakeFactType("scene-close"),
            DramaFixtures.MakeFactType("act-in-progress"),
            DramaFixtures.MakeFactType("act-closed"),
                        DramaFixtures.MakeFactType(WatcherReturn.WatcherReturnedFactType),
        ];

    private static FactTypeEntry FinishFactType()
        => new("finish", new FactType(
            Category: FactCategory.Texture,
            Observability: FactObservability.Observable,
            OutcomeClass: OutcomeClass.Crossing,
            Args:
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("act", FactArgType.Tag, false),
                new FactArg("position", FactArgType.Tag, false),
            ],
            Effects: [],
            Influence: [],
            MilestoneCandidate: false,
            ExtractionHint: string.Empty));
}
