using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using ArcRecognizerPass = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// The inputs of one commit (ARCHITECTURE-V2 section 7 stage 10). <paramref name="WithheldOutcomeCheckIds"/> is the
/// step's withheld set in the vocabulary of <see cref="WithheldOutcomeKeys"/>: a planned check id whose branch the
/// extraction did not confirm, or a fact-type key whose prose-originated claim is <c>Interpretive</c> and plan-less
/// (ARCHITECTURE-V2 section 14, amended 2026-11-10). Either way the named effects are not applied.
/// </summary>
public sealed record CommitInput(
    DramaState State,
    StepPlan Plan,
    StoryletEntry Storylet,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<ResolvedNoticing> Noticing,
    TimeframeProfile Timeframe,
    SessionSettings Settings,
    IReadOnlyDictionary<string, decimal> LocationPrivacy,
    LocationMap Locations,
    RecentBeatWindow Recent,
    string SceneLocationId,
    Func<string> NextFactId,
    IReadOnlyList<string>? WithheldOutcomeCheckIds = null,

    string? SceneSatiety = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): engine effects the director adds to the beat (the <c>theme-ignited</c> fact). They are
    /// evaluated with the storylet's own effects, so they receive ids, channels, the scene stamp and the journal entry by
    /// the same path, and replay reproduces them without a second writer.
    /// </summary>
    IReadOnlyList<string>? ExtraEffects = null,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the scenario's activity arenas LIVE at the beat's clock, read by the
    /// caller through <see cref="ArenaSchedule.LiveAt"/>. The commit's <see cref="ArenaPass"/> writes
    /// <c>both-absent(wife, husband)</c> from them; null/empty means the scenario declares no schedule (the campground,
    /// a fixture), which writes nothing and leaves the rest of the commit untouched.
    /// </summary>
    IReadOnlyList<ActivityArena>? LiveArenas = null,
    /// <summary>
    /// STEP 10 (TIME-AND-OCCASIONS Ã‚Â§3.1): the night's sleep this beat's world advance applied because the previous
    /// committed beat ended the day with a <c>dayEnd</c> world beat. It is the same number the caller passed to
    /// <see cref="WorldAdvancer.Advance"/> (the plan's ClockStart..ClockEnd already contains it), carried here only so the
    /// day boundary's journal line can say WHY the day ended (<c>night</c> versus the clock's own end).
    /// </summary>
    int NightSkipMinutes = 0,
    /// <summary>
    /// D-122 change 4 (2026-11-28): THE LAST ATTEMPT VERIFIED. Threaded from the repair loop's final verification record rather
    /// than inferred, because the rung is written by the generic effect executor from the storylet's own effects and the committer
    /// never mentions <c>intimacy-step</c> itself. When false the executor skips <c>fact('intimacy-step', ...)</c> - the page
    /// happened, the rung was not earned - and every other effect still applies. Default true keeps every older caller identical.
    /// </summary>
    bool Verified = true,
    EncounterPolicyContext? EncounterPolicyContext = null);

/// <summary>One entry of the ordered commit log, so the fixed ARCH-7 order is observable and testable.</summary>
public sealed record CommitStep(string Stage, string Detail);

/// <summary>
/// A committed extraction fact the commit boundary refused, by name. It is a rejection of a CLAIM, never of the step:
/// the prose stands, the fact does not enter state, and every other fact of the step still commits (ARCHITECTURE-V2
/// section 14's per-fact-claim rule). <see cref="Code"/> is <see cref="StateCommitter.UnknownAgentArgumentCode"/> today.
/// </summary>
public sealed record FactRejection(
    string Code,
    string FactId,
    string FactTypeId,
    string Argument,
    string Value,
    string Reason);

/// <summary>The committed state plus every delta the journal records.</summary>
public sealed record CommitResult(
    DramaState State,
    IReadOnlyList<CommitStep> Steps,
    IReadOnlyList<Fact> NewFacts,
    IReadOnlyList<DimensionUpdate> DimensionUpdates,
    IReadOnlyList<BeliefUpdate> BeliefUpdates,
    IReadOnlyList<MilestoneUpdate> Milestones,
    IReadOnlyList<CooldownUpdate> Cooldowns,
    IReadOnlyList<MoveUpdate> Moves,
    IReadOnlyList<ArcInstance> Arcs,
    Completion? Completion,
    IReadOnlyList<PresenceRejection> PresenceRejections,
    IReadOnlyList<FactRejection> FactRejections);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 7 stage 10: the state committer. It applies a step in the fixed order ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â
/// <b>effects</b> (storylet effects then the committed outcome branches), <b>perception</b> (a perceiver's belief updates
/// before any influence on that perceiver), <b>milestones</b> (the storylet's declared milestone facts), <b>arc
/// recognition</b>, and <b>cooldowns</b> ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â and returns a new <see cref="DramaState"/> plus every delta. A reached basin
/// closes that arc; the session's closing is scheduled only at the timeline's end. Pure: it reads the pre-step state for
/// every effect (the deltas compose), never mutates the input state, never reads a wall clock, and never generates an id
/// (the caller supplies the id sequence).
/// </summary>
public static class StateCommitter
{
    /// <summary>The provenance recorded on every fact and dimension this committer commits.</summary>
    public const string Provenance = "Engine";

    /// <summary>The fact type a <c>milestone()</c> effect records (DATA-MODEL 5.5).</summary>
    public const string MilestoneFactType = "milestone";

    /// <summary>
    /// The code a fact is refused with when one of its Agent-typed arguments names nobody in the session. The fact is
    /// dropped by name; the step commits (see <see cref="FactRejection"/>).
    /// </summary>
    public const string UnknownAgentArgumentCode = "DRAMA-EXT-002";

    /// <summary>The perceiver binding a fact type's <c>influence</c> effects read (DATA-MODEL 3.2 <c>influence.perceiver</c>).</summary>
    public const string PerceiverBinding = "perceiver";

    /// <summary>The observer value that means every perceiver (DATA-MODEL 3.2).</summary>
    public const string AnyPerceiver = "AnyPerceiver";

    public static CommitResult Commit(CommitInput input) => Commit(input, []);

    /// <summary>
    /// T-S2-39 / ARCHITECTURE-V2 section 14: commits the extracted load-bearing facts the reconciliation accepted in the
    /// same fixed order as the engine's own effects. They join the fact list before the fact-type effect and perception
    /// passes, so their declared effects and their perceiver-scoped influence apply exactly like an engine fact's.
    /// </summary>
    public static CommitResult Commit(CommitInput input, IReadOnlyList<Fact> committedFacts)
    {
        ArgumentNullException.ThrowIfNull(committedFacts);
        return CommitCore(input, committedFacts);
    }

    private static CommitResult CommitCore(CommitInput input, IReadOnlyList<Fact> committedFacts)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.State);
        ArgumentNullException.ThrowIfNull(input.Plan);
        ArgumentNullException.ThrowIfNull(input.Storylet);
        ArgumentNullException.ThrowIfNull(input.FactTypes);
        ArgumentNullException.ThrowIfNull(input.Recognizers);
        ArgumentNullException.ThrowIfNull(input.Storylets);
        ArgumentNullException.ThrowIfNull(input.Noticing);
        ArgumentNullException.ThrowIfNull(input.Timeframe);
        ArgumentNullException.ThrowIfNull(input.Settings);
        ArgumentNullException.ThrowIfNull(input.LocationPrivacy);
        ArgumentNullException.ThrowIfNull(input.Locations);
        ArgumentNullException.ThrowIfNull(input.Recent);
        ArgumentNullException.ThrowIfNull(input.NextFactId);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.SceneLocationId);

        // A LANDED ACT CONTRADICTS A REFUSAL (2026-12-07, harness iteration 4): the prose extraction wrote
        // `boundary-asserted` in the same step whose act effects write `intimacy-step` (act.hand-brush, step 8: the act
        // landed on the page, and the page also had her plan for midnight). The boundary closed the scene
        // (SceneBoundary: "she refused") and the act chain stopped. The landed act is the state's truth; a
        // boundary/refusal in a landed-act step is a prose contradiction and is dropped by name. A genuine refusal is a
        // step without the act's step.
        //
        // D-513: this must include ENGINE-GENERATED extra effects too, not only the extraction list. Session
        // 4f9d522b step 12 committed its own `intimacy-step 7b` while plan.AdvanceResponse also wrote
        // `advance-refused`; the old extraction-only filter missed it and the boundary closed the scene the act opened.
        // The authored act is the extraction guard even when the rung was not earned (a failed step still may not
        // admit a prose-minted rung). Suppressing the plan's ENGINE refusal is stricter: it needs the verified rung
        // this same step actually commits, so a genuine non-act or failed-act refusal is never suppressed. A rung
        // whose outcome is withheld is not committed either, so it does not count as landed.
        var authoredAct = input.Storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal)
            && (input.Storylet.Payload.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal))
                || input.Plan.Checks.Any(check =>
                {
                    var outcome = FindOutcome(input.Storylet, check);
                    return outcome is not null && outcome.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
                }));
        var rungCommittedByOutcome = input.Plan.Checks.Any(check =>
        {
            if (input.WithheldOutcomeCheckIds is { Count: > 0 }
                && input.WithheldOutcomeCheckIds.Contains(check.CheckId))
            {
                return false;
            }

            var outcome = FindOutcome(input.Storylet, check);
            return outcome is not null && outcome.Effects.Any(effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
        });
        var rungEffectWillCommit = input.Storylet.Payload.Effects.Any(
            effect => effect.Contains("intimacy-step", StringComparison.Ordinal))
            || rungCommittedByOutcome;
        var landedAct = input.Verified && rungEffectWillCommit;
        if (authoredAct)
        {
            // THE ACT'S RUNG IS THE STORYLET'S, NOT AN EXTRACTED RIVAL. A ladder act already authors its own rung plus the
            // state changes that make the next rung possible. Prose extraction on the same beat may add texture, but it may
            // not mint another (or a different) rung: the extraction does not share the verifier's authority to decide that
            // an unearned act happened. D-122/stateCommitter already withhold the authored rung when verification failed;
            // leaving an extracted rung behind made failed steps advance the ladder and spent two budget units for one
            // planned act (session 52e13422 steps 12-15).
            committedFacts = committedFacts
                .Where(fact => !string.Equals(fact.FactTypeId, SceneBoundary.BoundaryAssertedFactType, StringComparison.Ordinal)
                            && !string.Equals(fact.FactTypeId, SceneBoundary.AdvanceRefusedFactType, StringComparison.Ordinal)
                            && !string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal))
                .ToList();
        }

        // THE FINISH MINTS NO RUNG (2026-12-07, session c645aadc step 9): the prose extraction wrote
        // `intimacy-step {a: other, b: wife, code: '6a'}` on the finish beat from "set the head of his cock against her
        // sternum" - the pair reversed, the finish's act family (grinding) not 6a - and the false rung polluted the
        // ladder (on D-213's rule it also raised the deepest band). The finish's `act` is the rung truth, and the open
        // act already wrote its own `intimacy-step` with the engine's `a: wife, b: other` order; a finish step may not
        // mint one from prose. Dropped by name, like the landed-act refusal above.
        if (input.Storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal))
        {
            committedFacts = committedFacts
                .Where(fact => !string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal))
                .ToList();
        }

        // THE REFUSAL FLOOR (2026-12-07, session c645aadc steps 6 and 10): the prose extraction read a DEFERRAL as a
        // refusal. Step 6 ("Don't ask me why I'm here", "he did not move toward her") wrote `boundary-asserted` AND
        // `backed-off`; step 10 ("Not yet", he lowers the shirt) wrote `backed-off` alone. The fact definitions exclude
        // both (a boundary is a NO to an act in this scene; a deferral is not; backing off takes a refusal seriously).
        // A boundary needs a staged act/advance to be a NO to; a backing-off needs a refusal fact to answer.
        var stagesActOrAdvance = input.Storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal)
            || input.Storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal)
            || committedFacts.Any(fact => string.Equals(fact.FactTypeId, SceneBoundary.AdvanceRefusedFactType, StringComparison.Ordinal)
                                       || string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                                       || string.Equals(fact.FactTypeId, "intimacy-attempt", StringComparison.Ordinal));
        if (!stagesActOrAdvance)
        {
            committedFacts = committedFacts
                .Where(fact => !string.Equals(fact.FactTypeId, SceneBoundary.BoundaryAssertedFactType, StringComparison.Ordinal))
                .ToList();
        }

        var hasRefusal = committedFacts.Any(fact =>
            string.Equals(fact.FactTypeId, SceneBoundary.BoundaryAssertedFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, SceneBoundary.AdvanceRefusedFactType, StringComparison.Ordinal));
        if (!hasRefusal)
        {
            committedFacts = committedFacts
                .Where(fact => !string.Equals(fact.FactTypeId, "backed-off", StringComparison.Ordinal))
                .ToList();
        }

        var steps = new List<CommitStep>();
        var dimensionUpdates = new List<DimensionUpdate>();
        var newFacts = new List<Fact>();
        var beliefUpdates = new List<BeliefUpdate>();
        var milestoneUpdates = new List<MilestoneUpdate>();
        var cooldownUpdates = new List<CooldownUpdate>();
        var moves = new List<MoveUpdate>();
        var presenceRejections = new List<PresenceRejection>();

        // The map as this commit changes it. Presence facts move agents before perception runs, so a character who walks
        // out mid-beat is no longer a perceiver of what happens after they left (ARCHITECTURE-V2 section 16.1 rule 4);
        // the moves themselves still reach the state through the journaled delta like every effect move.
        var workingLocations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var pair in input.State.Agents)
        {
            workingLocations[pair.Key] = pair.Value.LocationId;
        }

        var context = new EffectContext(input.Plan.StepIndex, input.Plan.ClockEnd, Provenance, input.NextFactId);
        var view = new StateCelView(input.State, input.Settings, input.LocationPrivacy, input.Recent);

        // --- Stage 0: the beat's declared relocation (added 2026-11-19; ARCHITECTURE-V2 section 16.1 rules 2-3). ---
        // A storylet that declares 'relocation: private' happens in the scenario's most private place and the beat
        // ITSELF takes its bound roles there: selection recorded them in the plan's ArrivedAgentIds, and the committer
        // applies that movement with the beat on the same path a move(...) effect takes, so the journaled moves delta is
        // the one record of who went where. It is applied before the beat's effects and before presence/perception, so
        // every later stage sees the pair where the scene says they are. The destination is the PLAN's recorded place
        // (rule 1: everything downstream reads the plan's value, never a re-derived one).
        var relocatedTo = input.Plan.SceneLocationId;
        // THE PARTY AS CONCURRENT ARENAS (2026-11-23): an ARENA beat is the same kind of declaration as a relocation Ã¢â‚¬â€
        // the beat takes its bound roles to the place the timetable named Ã¢â‚¬â€ so its plan's ArrivedAgentIds are applied on
        // this same path. Without it an arena beat would resolve its scene to the arena and leave the cast where they
        // were, which is exactly the "scene location the state never moved anyone to" defect this stage exists to stop.
        if ((input.Storylet.Payload.Relocation is not null || input.Storylet.Payload.Arena is not null)
            && !string.IsNullOrWhiteSpace(relocatedTo))
        {
            foreach (var agentId in input.Plan.ArrivedAgentIds)
            {
                if (workingLocations.TryGetValue(agentId, out var current)
                    && string.Equals(current, relocatedTo, StringComparison.Ordinal))
                {
                    continue;
                }

                workingLocations[agentId] = relocatedTo;
                moves.Add(new MoveUpdate(agentId, relocatedTo));
                steps.Add(new CommitStep("relocation", $"{agentId}:{relocatedTo}"));
            }
        }

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in input.Plan.RoleBindings)
        {
            bindings[pair.Key] = pair.Value;
        }

        // A8-01: a check the extraction did not confirm has no prose behind it, so its branch's effects and its
        // outcome-gated milestones are not applied. The step's own effects, its confirmed branches and its accepted
        // prose facts still commit. The orchestrator journals the withheld decision as a deviation.
        HashSet<string>? withheld = null;
        if (input.WithheldOutcomeCheckIds is { Count: > 0 })
        {
            withheld = new HashSet<string>(input.WithheldOutcomeCheckIds, StringComparer.Ordinal);
        }

        // A fact read back through the journal carries its args as JsonElement nodes; the rest of the engine treats an
        // argument as a string or a decimal (DATA-MODEL 6.3). That mismatch silently broke fact matching: a replayed
        // fact's arg is a JSON node, a pattern variable is a string, so exists(fact('desire-spoken', {a: wife})) compared
        // two different types and answered false. Normalising keeps one shape for the whole state. The serialised form is
        // unchanged, so the canonical hash is unaffected. FactArgs rejects anything the data model cannot carry (a
        // boolean or null) instead of letting an untyped node reach the next prompt.
        static Fact NormaliseFact(Fact fact)
            => fact with { Args = FactArgs.RequireAll(fact.Args, fact.FactTypeId, "an engine effect") };

    void Absorb(StateDelta delta)
        {
            dimensionUpdates.AddRange(delta.DimensionUpdates);
            newFacts.AddRange(delta.NewFacts.Select(NormaliseFact));
            beliefUpdates.AddRange(delta.BeliefUpdates);
            milestoneUpdates.AddRange(delta.MilestoneUpdates);
            cooldownUpdates.AddRange(delta.CooldownUpdates);
            moves.AddRange(delta.Moves);

            // A declared effect's movement is AUTHORITY for this beat. CelEffects is pure and returns MoveUpdates without
            // touching the working map; applying them in effect order here keeps that map current for every later stage.
            // Without this, the placement snapshot below was taken after the authored move was journaled but while the
            // map still held the agent's old room, so a prose movement could overwrite the very move the beat declared.
            // Session 6064da8e steps 7/9: move_to('husband','wife') put him in the den, then prose moved him to the
            // hallway/garden; the integrity guards saw the old room and did not protect the arrival.
            foreach (var move in delta.Moves)
            {
                workingLocations[move.AgentId] = move.LocationId;
            }
        }

        // --- Stage 1: effects (the storylet's effects, then each committed outcome branch's effects). ---
        var effects = new List<CelExpression>();
        foreach (var source in input.Storylet.Payload.Effects)
        {
            // D-122 change 4 (2026-11-28): THE RUNG IS EARNED, NOT ASSUMED. A beat whose last attempt did not verify must not
            // write an intimacy-step: the page happened (every other effect still applies), the rung did not. Without this the
            // failed beat anchors the chain at the act's low code, which is exactly why the sequence repeated instead of climbing.
            if (!input.Verified && source.Contains("intimacy-step", StringComparison.Ordinal))
            {
                steps.Add(new CommitStep("effects", "rung-not-verified"));
                continue;
            }

            effects.Add(CelParser.Parse(source));
        }

        foreach (var check in input.Plan.Checks)
        {
            if (withheld is not null && withheld.Contains(check.CheckId))
            {
                steps.Add(new CommitStep("effects", $"outcome-withheld:{check.CheckId}"));
                continue;
            }

            var outcome = FindOutcome(input.Storylet, check);
            foreach (var source in outcome.Effects)
            {
                // D-122 change 4: the same gate on the OUTCOME branch - an act may write its rung from the committed outcome rather
                // than the storylet-level effects, and the rung is not earned either way when the last attempt did not verify.
                if (!input.Verified && source.Contains("intimacy-step", StringComparison.Ordinal))
                {
                    steps.Add(new CommitStep("effects", $"rung-not-verified:{check.CheckId}"));
                    continue;
                }

                effects.Add(CelParser.Parse(source));
            }

            steps.Add(new CommitStep("effects", $"outcome:{check.CheckId}={check.OutcomeId}"));
        }

        if (input.ExtraEffects is { Count: > 0 } extraEffects)
        {
            foreach (var source in extraEffects)
            {
                // D-513: a landed act's plan must not also commit a refusal. The refusal is the contradictory record;
                // the advance-answered verdict remains visible for audit, but the refusal cannot end the scene.
                if (landedAct
                    && (source.Contains("fact('advance-refused'", StringComparison.Ordinal)
                        || source.Contains("fact('boundary-asserted'", StringComparison.Ordinal)))
                {
                    steps.Add(new CommitStep("effects", "engine:contradictory-refusal-suppressed"));
                    continue;
                }

                effects.Add(CelParser.Parse(source));
                steps.Add(new CommitStep("effects", "engine:" + source));
            }
        }

        Absorb(CelEffects.Apply(effects, view, bindings, context, DimensionRegistry.ResolveNumericSpec));

        // --- Stage 1b: the reconciled extraction facts accepted for this step (prose- or operator-originated). ---
        var rejectedFacts = new List<FactRejection>();
        foreach (var fact in committedFacts)
        {
            // ARCHITECTURE-V2 section 14 (amended 2026-11-10): a prose-originated claim of an Interpretive type that the
            // plan did not decide is withheld - the same withheld set an unconfirmed outcome uses, keyed by fact type.
            // The claim itself does not enter state, so none of its declared effects, its perceiver influence, or its
            // milestone/arc eligibility can move the state: the prose stands and the state does not move. The
            // orchestrator journals the key and the deviation.
            if (withheld is not null && withheld.Contains(WithheldOutcomeKeys.Fact(fact.FactTypeId)))
            {
                steps.Add(new CommitStep("extract", $"fact-withheld:{fact.FactTypeId}"));
                continue;
            }

            // An agent argument that names nobody in the session would reach this fact type's own effects, where
            // agent(a) throws DRAMA-CEL-003 and the STEP dies. Session 840bd051 step 17 did exactly that: a ladder beat
            // staged for Becky and Dean, the prose named Ken watching it, and extraction wrote forbidden-touch(a="Ken").
            // A claim about an agent who does not exist is a bad FACT, not a failed beat: it is refused by name here,
            // journaled, and the rest of the step commits (ARCHITECTURE-V2 section 14's "never a step failure" rule for a
            // malformed per-fact claim).
            var unknown = UnknownAgentArgument(fact, input);
            if (unknown is not null)
            {
                rejectedFacts.Add(unknown);
                steps.Add(new CommitStep("extract-rejected", unknown.Code));
                continue;
            }

            // The orchestrator has already discarded malformed extraction facts; this is the commit-boundary assertion
            // that keeps one from ever entering state as an untyped JsonElement (DATA-MODEL 6.3), with a message that
            // still names the fact type and argument if an implementation slips one through.
            var typed = fact with
            {
                Args = FactArgs.RequireAll(fact.Args, fact.FactTypeId, "extraction"),
            };

            // D-124 / D-090 (C3, 2026-12-01): a PROSE-EXTRACTED stance may not move the night backwards. The extraction is
            // a model and can write a stance the night has already passed (the measured b8141d12 flip: refuses -> unaware
            // with no beat in between). The beat's OWN authored stance effect was absorbed above and is never filtered -
            // a beat that changes the stance is exactly what D-124 asks for. Same shape as the unknown-agent rejection:
            // the CLAIM is refused by name, the prose stands, and the step continues.
            var stanceRejection = StanceRegression(typed, input.State, newFacts);
            if (stanceRejection is not null)
            {
                rejectedFacts.Add(stanceRejection);
                steps.Add(new CommitStep("extract-rejected", stanceRejection.Code));
                continue;
            }

            newFacts.Add(typed);
            steps.Add(new CommitStep("extract", typed.FactId));
        }

        // --- Stage 1c: presence (ARCHITECTURE-V2 section 16.1 rule 4, amended 2026-11-10; third amendment
        // 2026-11-10; fourth amendment 2026-11-17). Every committed presence fact - engine-authored or
        // prose-originated - is applied to the working agent locations on the same path a MoveUpdate effect takes, so
        // the journaled moves delta is the one record of who went where. A destination the scenario does not declare, a
        // place the adjacency graph does not reach, a departure with no destination, or a PROSE-originated off-stage
        // destination for a PRINCIPAL refuses THAT movement with a named code: the prose stands, nobody moves, and the
        // step continues. A character goes off stage only through the explicit off-stage destination; nothing sets
        // LocationId null by omission, and prose may not take a principal out of the story even explicitly. This is the
        // defect cause (a) of session 2922374f, where moved/arrived/left carried no effects and the committer only moved
        // agents for MoveUpdate, so the prose relocated everyone and the state never did. ---
        // THE PLACEMENT THE BEAT ITSELF MADE (2026-11-30, session 2ba96e0f beat 15) is snapshotted before the presence
        // stage, because a prose presence move may not undo a gather the same beat declared; see the filter below.
        var placedLocations = new SortedDictionary<string, string?>(workingLocations, StringComparer.Ordinal);
        var presence = PresenceResolver.Apply(
            newFacts,
            workingLocations,
            input.SceneLocationId,
            input.Locations,
            (factTypeId, _) => FindFactTypeOrNull(input.FactTypes, factTypeId),
            // The runtime agent carries the setup's cast[].principal flag (GenesisStateBuilder copies it), so the
            // commit boundary can answer "is this principal?" without reaching back into the scenario setup.
            agentId => input.State.Agents.TryGetValue(agentId, out var agent) && agent.Principal);

        // --- Stage 1d: a prose movement may not undo the gather the beat declared (2026-11-30, session 2ba96e0f). ---
        // The measured beat wrote `gathered(wife, other, husband)` and its own placement put all three in the living room;
        // the prose's presence facts then moved the wife and the husband to the game room and left the other man behind.
        // The journal asserted a gather the location map denied, `together(wife, other)` is location equality, and all 30
        // act storylets were refused `preconditions` for the next 13 beats. The rule is the file's established shape
        // (MovementIntegrity, the principal-off-stage guard): the CONTRADICTING PROSE MOVEMENT is discarded, not the
        // authored placement. Only a step that gathered the agents first can trigger it, and a beat whose own effects
        // already split them cannot: the reference they are held to is the map as the beat left it.
        var gathered = GatheredIntegrity.Filter(
            newFacts,
            placedLocations,
            presence.Moves,
            // D-331: the agents the beat's own plan placed at the scene are held to it too (the trail's arrival, walked
            // out by the prose). See the gathered-integrity call for the measured night.
            input.Plan.ArrivedAgentIds,
            input.SceneLocationId);
        // D-338 (2026-12-13, session 45e7a979 steps 12-18): a prose movement may not walk a PRINCIPAL out of the place the
        // beat staged. "She left" on a display beat walked her den -> hallway, a discovery beat walked her on to the
        // kitchen, and the act opened there. The plan is the authority for where they are; the D-331 shape, for the pair.
        var pairPlaced = PairPlacementIntegrity.Filter(
            gathered.Kept,
            placedLocations,
            input.SceneLocationId,
            PlannedMoverIds(input.Plan, moves),
            PrincipalIds(input.State),
            PairPlacementIntegrity.MoversOf(input.Storylet),
            PairPlacementIntegrity.IsWorldMovement(input.Storylet));
        var keptPresence = pairPlaced.Kept;

        if (gathered.Dropped.Count > 0 || pairPlaced.Dropped.Count > 0)
        {
            workingLocations.Clear();
            foreach (var pair in placedLocations)
            {
                workingLocations[pair.Key] = pair.Value;
            }

            foreach (var move in keptPresence)
            {
                workingLocations[move.AgentId] = move.LocationId;
            }
        }

        if (keptPresence.Count > 0)
        {
            moves.AddRange(keptPresence);
            foreach (var move in keptPresence)
            {
                steps.Add(new CommitStep("presence", move.LocationId is null ? $"{move.AgentId}:off-stage" : $"{move.AgentId}:{move.LocationId}"));
            }
        }

        foreach (var move in gathered.Dropped)
        {
            steps.Add(new CommitStep("presence-rejected", $"{GatheredIntegrity.Code}:{move.AgentId}"));
        }

        foreach (var move in pairPlaced.Dropped)
        {
            steps.Add(new CommitStep("presence-rejected", $"{PairPlacementIntegrity.Code}:{move.AgentId}"));
        }

        if (presence.Rejections.Count > 0)
        {
            presenceRejections.AddRange(presence.Rejections);
            foreach (var rejection in presence.Rejections)
            {
                steps.Add(new CommitStep("presence-rejected", rejection.Code));
            }
        }

            // --- Stage 2a: the fact types' own effects, read with the fact's args bound. ---
        var primaryFacts = new List<Fact>(newFacts);
        foreach (var fact in primaryFacts)
        {
            if (string.Equals(fact.FactTypeId, MilestoneFactType, StringComparison.Ordinal)
                || SceneThread.IsThreadFactType(fact.FactTypeId)
                || DayCycle.IsDayFactType(fact.FactTypeId))
            {
                // The engine's own milestone fact, the thread facts and the day facts are not catalog fact types; their
                // effects (there are none) would be a category error, so the fact-type effect pass skips them.
                continue;
            }

            var factType = FindFactType(input.FactTypes, fact.FactTypeId);
            if (factType.Effects.Count == 0)
            {
                continue;
            }

            var factEffects = new List<CelExpression>(factType.Effects.Count);
            foreach (var source in factType.Effects)
            {
                factEffects.Add(CelParser.Parse(source));
            }

            Absorb(CelEffects.Apply(factEffects, view, FactBindings(fact), context, DimensionRegistry.ResolveNumericSpec));
            steps.Add(new CommitStep("effects", $"fact-type:{fact.FactTypeId}"));
        }

        // --- Stage 2b: perception. For each perceiver, belief updates run before that perceiver's influence effects. A
        // Private fact's perceivers are the agents its args name (the same resolution the view builder uses for a private
        // fact), so its holder can form a belief from it and nobody else perceives it. A Covert fact keeps its actor and
        // noticers; a Public fact keeps the scene-location rule; a Backstory fact stays unperceived. ---
        var perceivable = new List<Fact>(newFacts);
        foreach (var fact in perceivable)
        {
            if (string.Equals(fact.FactTypeId, MilestoneFactType, StringComparison.Ordinal)
                || SceneThread.IsThreadFactType(fact.FactTypeId)
                || DayCycle.IsDayFactType(fact.FactTypeId))
            {
                continue;
            }

            var factType = FindFactType(input.FactTypes, fact.FactTypeId);
            if (factType.Influence.Count == 0 || fact.Channel == FactChannels.Backstory)
            {
                continue;
            }

            var perceivers = Perceivers(input, fact, workingLocations);
            foreach (var perceiver in perceivers)
            {
                foreach (var influence in factType.Influence)
                {
                    if (!Influences(influence, fact, perceiver, input.Storylet.Id))
                    {
                        continue;
                    }

                    var influenceBindings = FactBindings(fact);
                    influenceBindings[PerceiverBinding] = perceiver;

                    var beliefs = new List<CelExpression>();
                    var others = new List<CelExpression>();
                    foreach (var source in influence.Effects)
                    {
                        var effect = CelParser.Parse(source);
                        if (IsBelieve(effect))
                        {
                            beliefs.Add(effect);
                        }
                        else
                        {
                            others.Add(effect);
                        }
                    }

                    if (beliefs.Count > 0)
                    {
                        // The engine stamps the EVIDENCE onto every belief formed from a fact: the fact it came from
                        // and the person it is about. Without this the belief table held one constant proposition per
                        // holder (confidence 0.7, level 2, no about, no source) and could not be read back as knowledge
                        // about anyone (AWARENESS-PROFILES-FIT section 1).
                        var delta = CelEffects.Apply(beliefs, view, influenceBindings, context, DimensionRegistry.ResolveNumericSpec);
                        Absorb(WithEvidence(delta, fact, perceiver, input));
                        steps.Add(new CommitStep("perception", $"{fact.FactId}:{perceiver}"));
                    }

                    if (others.Count > 0)
                    {
                        Absorb(CelEffects.Apply(others, view, influenceBindings, context, DimensionRegistry.ResolveNumericSpec));
                        steps.Add(new CommitStep("influence", $"{fact.FactId}:{perceiver}"));
                    }
                }
            }
        }

        // --- Stage 2b-ter: THE CROSSING (POST-CROSSING, 2026-12-09). ---
        // The pair's first genital contact writes two engine facts at once: the granular `sexual-contact {what}` and the
        // model shift `crossed`. It runs after the effects and the perception pass, so a rung that did not verify (which
        // writes no `intimacy-step`) crosses nobody, and it is per pair, so a second man in the same session stays
        // uncrossed until his own first contact. It runs whether or not the encounter goes on to a finish Ã¢â‚¬â€ that is the
        // interrupted case, and the reason the fact is written at the contact and not at the release. It gates nothing.
        foreach (var crossing in PostCrossing.Apply(
                     input.State,
                     newFacts,
                     input.Plan.StepIndex,
                     input.Plan.ClockEnd,
                     input.NextFactId))
        {
            newFacts.Add(crossing.ContactFact);
            newFacts.Add(crossing.CrossedFact);
            steps.Add(new CommitStep("crossing", crossing.Detail));
        }

        // --- Stage 2b-bis: the cheating gradient (THE CHEATING GRADIENT, 2026-11-23). ---
        // The ONE writer of the per-act betrayal record (`betrayal-act`), her self-justification (`self-justified`) and
        // the guilt/conscience the act lands, plus the gravity stamp on the disclosure facts this step committed.
        // <para>
        // It runs AFTER the beat's effects, the fact-type effects and perception, because it reads the facts the step
        // ACTUALLY committed: a ladder crossing that was REFUSED wrote `intimacy-attempt`, so nothing is recorded as an
        // act. It runs BEFORE the sightings (they ignore these facts) and the scene boundary, so its facts take the
        // normal scene stamp and the journaled delta. Its own two fact types have no effects and no influence, which is
        // why it is placed after the passes that would look them up: a caller with a minimal fact-type list (a fixture)
        // still commits the record, and a replay reads exactly what the step wrote.
        // </para>
        var betrayal = BetrayalPass.Apply(
            input.State,
            input.Storylet.Payload,
            input.Plan,
            newFacts,
            input.NextFactId,
            input.Storylets);
        if (betrayal is not null)
        {
            newFacts.Clear();
            newFacts.AddRange(betrayal.StepFacts);
            newFacts.AddRange(betrayal.Facts);
            dimensionUpdates.AddRange(betrayal.Updates);
            steps.Add(new CommitStep("betrayal", betrayal.Detail));
        }

        // --- Stage 2c: sightings (deterministic, engine-written, at commit). ---
        // The engine's only record of "I know where he is because I saw him": for every ordered pair of agents the step
        // leaves in the same recorded scene location, where the target is NOT concealed, one Private `seen` fact. It runs
        // after the effects and the perception pass, against the POST-MOVE working locations, so a character who walked
        // out mid-beat is not seen in the room they left, and a concealment the step itself committed already applies.
        // The facts join the committed fact list, so replay reproduces them and the believed-presence derivation (which
        // reads only committed facts) is replay-identical.
        // A sighting is something the SCENE showed, so a beat that staged nothing (a time skip with no rendering
        // position) records no sighting: nobody saw anybody in a moment that was never played. Beliefs from earlier
        // sightings simply decay across it.
        if (input.Plan.Positions.Count > 0)
        {
            var concealmentFacts = new List<Fact>(input.State.Facts.Count + newFacts.Count);
            concealmentFacts.AddRange(input.State.Facts);
            concealmentFacts.AddRange(newFacts);
            var concealment = ConcealmentState.InForce(concealmentFacts, input.Plan.StepIndex);
            var sightings = SightingWriter.Write(
                input.State.Facts,
                newFacts,
                workingLocations,
                concealment,
                input.SceneLocationId,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId,
                BeliefMap(input.State.Beliefs, beliefUpdates));
            foreach (var sighting in sightings.Facts)
            {
                newFacts.Add(sighting);
                steps.Add(new CommitStep("sighting", SightingDetail(sighting)));
            }

            beliefUpdates.AddRange(sightings.Beliefs);
        }

        // --- Stage 2d: the watcher's own arc (S4, SCENE-FRAMING DESIGN D.5/F.4). ---
        // A concealed observer who witnessed an intimacy event this step gets a RESPONSE chosen from his own dimensions
        // (WatcherPass), recorded as a `watch-response` fact, and his own affect moves while he watches Ã¢â‚¬â€ the "watch
        // effect" that did not exist before S4 (the only state a watched encounter moved was the extracted
        // `secret-voyeur-watch` fact's libido + 4, which is why his later choice had nothing to read). The response fact
        // is Backstory on purpose: it is the engine's bookkeeping about a choice, not something any character perceives,
        // and the pack's whole covert-presence rule depends on the pair never seeing a line about the man watching them.
        // The choice is deterministic and journalled, so replay reproduces it; the prose consequence is a `watch.*`
        // storylet gated on the recorded response.
        if (input.Plan.Positions.Count > 0)
        {
            var watchFacts = new List<Fact>(input.State.Facts.Count + newFacts.Count);
            watchFacts.AddRange(input.State.Facts);
            watchFacts.AddRange(newFacts);
            var watchConcealment = ConcealmentState.InForce(watchFacts, input.Plan.StepIndex);
            foreach (var witness in WatcherPass.Witnesses(newFacts, workingLocations, watchConcealment))
            {
                if (!input.State.Agents.TryGetValue(witness.WatcherId, out var watcher))
                {
                    continue;
                }

                var verdict = WatcherPass.Decide(
                    witness,
                    WatcherPass.WatcherReadings.Of(watcher),
                    WatcherPass.WillingnessPermits(watchFacts, witness));

                var responseFactId = input.NextFactId();
                newFacts.Add(new Fact(
                    responseFactId,
                    WatcherPass.ResponseFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = witness.WatcherId,
                        ["b"] = witness.WatchedAgentId,
                        ["response"] = verdict.Response,
                        ["drive"] = verdict.Drive,
                        ["reading"] = verdict.Reading,
                    },
                    Provenance,
                    FactChannels.Backstory,
                    true,
                    input.Plan.ClockEnd,
                    input.Plan.StepIndex,
                    false,
                    null,
                    null));

                if (verdict.Effects.Count > 0)
                {
                    var watchBindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["watcher"] = witness.WatcherId,
                    };
                    var watchEffects = new List<CelExpression>(verdict.Effects.Count);
                    foreach (var source in verdict.Effects)
                    {
                        watchEffects.Add(CelParser.Parse(source));
                    }

                    Absorb(CelEffects.Apply(watchEffects, view, watchBindings, context, DimensionRegistry.ResolveNumericSpec));
                }

                steps.Add(new CommitStep(
                    "watch",
                    $"{witness.WatcherId}:{verdict.Response}:{verdict.Drive}=" + verdict.Reading.ToString(
                        System.Globalization.CultureInfo.InvariantCulture)));

                // D-316 W12.1 (operator 2026-12-11: "no fluff Ã¢â‚¬â€ his view is in the act, his reaction is in his private"):
                // a watcher who keeps watching or pretends KNOWS and conceals it. That is a state fact, not a beat: it
                // used to be written only by `watch.pretend`, so dropping that beat would leave the engine believing he
                // never learned anything (his later scenes, stances and the D-163 knowledge coupling read this fact).
                // `oblivious` registers nothing (he was present and saw nothing); `confront`/`join` reveal it in their
                // own beats, so neither hides it.
                if (string.Equals(verdict.Response, "watch", StringComparison.Ordinal)
                    || string.Equals(verdict.Response, "pretend", StringComparison.Ordinal))
                {
                    var alreadyHidesIt = false;
                    foreach (var fact in newFacts)
                    {
                        if (string.Equals(fact.FactTypeId, SituationKnowledge.HidesKnows, StringComparison.Ordinal)
                            && fact.Args.TryGetValue("a", out var first) && first is string holder
                            && string.Equals(holder, witness.WatcherId, StringComparison.Ordinal)
                            && fact.Args.TryGetValue("b", out var second) && second is string learned
                            && string.Equals(learned, witness.WatchedAgentId, StringComparison.Ordinal))
                        {
                            alreadyHidesIt = true;
                            break;
                        }
                    }

                    if (!alreadyHidesIt)
                    {
                        newFacts.Add(new Fact(
                            input.NextFactId(),
                            SituationKnowledge.HidesKnows,
                            new SortedDictionary<string, object>(StringComparer.Ordinal)
                            {
                                ["a"] = witness.WatcherId,
                                ["b"] = witness.WatchedAgentId,
                            },
                            Provenance,
                            FactChannels.Private,
                            true,
                            input.Plan.ClockEnd,
                            input.Plan.StepIndex,
                            false,
                            null,
                            null));
                        steps.Add(new CommitStep("watch-knows", $"{witness.WatcherId}:hides-what-he-knows"));
                    }
                }

                if (verdict.Pretence is not null)
                {
                    // "Notices and pretends": he knows, and the belief says how he holds it. The proposition is the
                    // knowledge he now has (he saw them), the pretence is what he shows the world (nothing).
                    var proposition = $"discovered(a={witness.WatcherId},b={witness.WatchedAgentId})";
                    beliefUpdates.Add(new BeliefUpdate(
                        witness.WatcherId,
                        proposition,
                        true,
                        EvidenceScale.Observed,
                        2,
                        verdict.Pretence,
                        witness.WatchedAgentId,
                        responseFactId));
                    steps.Add(new CommitStep("watch-belief", $"{witness.WatcherId}:{verdict.Pretence}"));
                }
            }
        }

        // --- Stage 2e-bis: the alibi and the suspicion loop (THE AFFAIR, 2026-11-23; THEME-MODEL Ã‚Â§2 #3). ---
        // It runs BEFORE the acceptance ladder so a contradiction of the cover story moves him on the beat it lands: the
        // suspicion this pass writes is exactly the near-miss evidence the ladder consumes. Without it, evidence that
        // contradicts the alibi would have to wait a beat to mean anything. It writes only when an alibi is in force, so
        // it is inert on every other night.
        if (AffairSuspicion.Apply(
                input.State,
                newFacts,
                input.Plan,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId) is { } affair)
        {
            newFacts.AddRange(affair.Facts);
            steps.Add(new CommitStep("affair", affair.Detail));
        }

        // --- Stage 2e: the husband's acceptance ladder (HUSBAND-KNOWLEDGE, 2026-11-23). ---
        // THEME-MODEL Ã‚Â§2b: his knowledge is a state that MOVES along evidence, capped by his disposition. The pass reads
        // the facts this beat committed (a near miss, a discovery, a `watched`) and the evidence already standing, moves
        // `disposition.acceptance`, and writes `accepted` / `hides-knows` / `knows-she-does-not` when a crossing happens.
        // It runs after the beat's effects and the watcher pass (so a display variant's `watched` is evidence on the same
        // beat) and before arc recognition (so an arc can read what he now knows).
        if (HusbandAcceptancePass.Apply(
                input.State,
                newFacts,
                input.Plan,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId) is { } ladder)
        {
            dimensionUpdates.AddRange(ladder.Updates);
            newFacts.AddRange(ladder.Facts);
            // A beat the ladder did not move and that wrote no knowledge fact is not an acceptance stage: the journal
            // records crossings, not every beat of the night (and the fixed-stage-order test would otherwise see a stage
            // on a beat where nothing happened).
            if (ladder.Updates.Count > 0 || ladder.Facts.Count > 0)
            {
                steps.Add(new CommitStep(
                    "acceptance",
                    $"{ladder.Reading.BeforeBand}->{ladder.Reading.AfterBand}:"
                    + $"{ladder.Reading.After.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
                    + $" cap={ladder.Reading.Cap.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
                    + (ladder.Reading.FactsWritten.Count == 0
                        ? string.Empty
                        : " wrote=" + string.Join(",", ladder.Reading.FactsWritten))));
            }
        }

        // --- Stage 2f: the room the beat left everyone in (THE PARTY AS CONCURRENT ARENAS, 2026-11-23). ---
        // Two facts are about the ROOM rather than the beat's own action and are derived from where everyone ended up: the
        // trio gathered in one room, and the couple both away from the party's live social arenas. It runs after every
        // move (presence facts included) so the reading is the post-beat map, and before arc recognition so a discovery
        // beat on the same step can see the absence. A scenario with no arenas writes nothing here.
        if (ArenaPass.Apply(
                input.State,
                newFacts,
                input.Plan,
                input.LiveArenas,
                moves,
                input.NextFactId) is { } arena)
        {
            newFacts.AddRange(arena.Facts);
            steps.Add(new CommitStep("arena", arena.Detail));
        }

        // --- Stage 2g: who was in the room (GROUP SCENES, 2026-11-23). A three-principal beat declares its participants
        // and this pass writes the ONE engine fact that says which of them are actually in the beat's room. The scene
        // boundary reads it as the group's encounter open, so one group scene is one scene number instead of one per
        // pair; the contract's participant list and this fact therefore name the same people.
        if (GroupPass.Apply(input.State, input.Storylet.Payload, input.Plan, moves, input.NextFactId) is { } group)
        {
            newFacts.Add(group.Fact);
            steps.Add(new CommitStep("group", group.Detail));
        }

        // --- Stage 3: milestones (the storylet's declared milestone facts). ---
        var committedOutcomes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var check in input.Plan.Checks)
        {
            if (withheld is not null && withheld.Contains(check.CheckId))
            {
                continue;
            }

            committedOutcomes.Add(check.OutcomeId);
        }

        foreach (var milestone in input.Storylet.Payload.Milestones)
        {
            if (milestone.OnOutcome is not null && !committedOutcomes.Contains(milestone.OnOutcome))
            {
                continue;
            }

            var factId = input.NextFactId();
            newFacts.Add(new Fact(
                factId,
                MilestoneFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal),
                Provenance,
                FactChannels.Public,
                true,
                input.Plan.ClockEnd,
                input.Plan.StepIndex,
                true,
                null,
                null));

            milestoneUpdates.Add(new MilestoneUpdate(milestone.RecognizerId, milestone.MilestoneId, factId));
            steps.Add(new CommitStep("milestone", $"{milestone.RecognizerId}:{milestone.MilestoneId}"));
        }

        // --- Stage 2e: refusal wear and the neglect crack (2026-11-22). ---
        // REFUSAL-WEAR & NEGLECT-CRACK: the per-beat bookkeeping the operator asked for Ã¢â‚¬â€ the pair's wear and her refusal
        // afterglow, or their decay when this beat refused nothing; plus her attention deficit and its decay or accrual.
        // It runs AFTER the beat's effects and presence moves (so a refused advance is read from the plan, and presence
        // is the post-move presence) and BEFORE the state is built, so its updates ride the same journaled delta as the
        // effects. One pass for every family: a temptation beat, a ladder rung and a theme spark all pay the same price.
        var bookkeepingState = BuildState(
            input,
            DeltaPaths.Merge(dimensionUpdates),
            newFacts,
            beliefUpdates,
            cooldownUpdates,
            moves,
            input.State.Completion);
        var bookkeeping = BeatBookkeeping.Apply(new BeatBookkeepingInput(
            bookkeepingState,
            input.Plan,
            input.Storylet,
            input.WithheldOutcomeCheckIds));
        dimensionUpdates.AddRange(bookkeeping.DimensionUpdates);
        if (bookkeeping.Refused)
        {
            steps.Add(new CommitStep(
                "bookkeeping",
                $"refused:{bookkeeping.RefusedCheckId}:wear={bookkeeping.WearAfter.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));
        }

        if (bookkeeping.NeglectAccrued || bookkeeping.HusbandAttended)
        {
            steps.Add(new CommitStep(
                "bookkeeping",
                $"neglect:{(bookkeeping.NeglectAccrued ? "accrued" : "attended")}:deficit="
                + bookkeeping.DeficitAfter.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        // D-301 (2026-12-10): the declared skip is a passage of her waiting, not a gap. The anticipation pass reads the
        // post-bookkeeping state, so a skipped hour raises her need/tension and holds her arousal instead of cooling her.
        var anticipationState = BuildState(
            input,
            DeltaPaths.Merge(dimensionUpdates),
            newFacts,
            beliefUpdates,
            cooldownUpdates,
            moves,
            input.State.Completion);
        dimensionUpdates.AddRange(Anticipation.Apply(input.Plan, anticipationState));

        // --- Stage 4: arc recognition over the post-effects facts. ---
        var mergedDimensions = DeltaPaths.Merge(dimensionUpdates);
        var intermediate = BuildState(
            input,
            mergedDimensions,
            newFacts,
            beliefUpdates,
            cooldownUpdates,
            moves,
            input.State.Completion);

        var arcView = new StateCelView(intermediate, input.Settings, input.LocationPrivacy, input.Recent);
        var timelineEnded = input.Plan.ClockEnd >= WorldAdvancer.EndMinute(input.Timeframe);
        var recognition = ArcRecognizerPass.Recognize(
            [],
            input.Recognizers,
            new List<AgentRuntime>(input.State.Agents.Values),
            intermediate.Facts,
            arcView,
            milestoneUpdates,
            timelineEnded);

        foreach (var milestone in recognition.Milestones)
        {
            steps.Add(new CommitStep("arc", $"{milestone.RecognizerId}:{milestone.MilestoneId}"));
        }

        // --- Stage 5: cooldowns (the storylet's declared cooldown). ---
        var declared = input.Storylet.Payload.Cooldown;
        if (declared is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{input.Storylet.Id}' field 'cooldown': required.");
        }

        if (declared.Minutes is null && declared.Steps is null)
        {
            throw ConfigError(
                $"Kind='Storylet', EntryId='{input.Storylet.Id}' field 'cooldown': at least one of 'minutes' or 'steps' is required.");
        }

        string? initiatorAgentId = null;
        var initiatorRole = input.Storylet.Payload.Initiator.Role;
        if (initiatorRole is not null && input.Plan.RoleBindings.TryGetValue(initiatorRole, out var initiator))
        {
            initiatorAgentId = initiator;
        }

        int? untilMinute = null;
        if (declared.Minutes is not null)
        {
            untilMinute = input.Plan.ClockEnd + declared.Minutes.Value;
        }

        int? untilStep = null;
        if (declared.Steps is not null)
        {
            // N steps must block the N steps AFTER the committing one. Eligibility rejects while
            // StepIndex < UntilStep (StoryletSelector), so UntilStep is the first ALLOWED step: commit at S with
            // steps: N writes S + N + 1, blocking S+1..S+N. Without the +1 a 1-step cooldown blocked nothing (the very
            // next step matched S+1 < S+1 = false). The minutes side already reads the same way, because UntilMinute is
            // the first allowed clock minute (ClockMinute < UntilMinute).
            untilStep = input.Plan.StepIndex + declared.Steps.Value + 1;
        }

        foreach (var key in CooldownKeys.For(declared, input.Storylet.Id, initiatorAgentId))
        {
            cooldownUpdates.Add(new CooldownUpdate(key, untilMinute, untilStep));
            steps.Add(new CommitStep("cooldown", key));
        }

        // --- Stage 6: the scene boundary (FINISH-SYSTEM-DESIGN A.1, decision 10; S1b). One idempotent writer, after the
        // effects and before the facts are journaled. It records identity and stamps it on the scene-scoped facts of this
        // step; it never changes what the selector may pick (decision 14). The guard is the fact store, so a retried step
        // (which commits nothing) opens exactly once. The "are they together" test reads the POST-step locations (the
        // built state's), not the pre-step map: a beat whose own move_to brought them together is together.
        var boundaryLocations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var agent in intermediate.Agents)
        {
            boundaryLocations[agent.Key] = agent.Value.LocationId;
        }

        var endsEncounter = false;
        foreach (var check in input.Plan.Checks)
        {
            if (withheld is not null && withheld.Contains(check.CheckId))
            {
                continue;
            }

            if (FindOutcome(input.Storylet, check).EndsEncounter)
            {
                endsEncounter = true;
                break;
            }
        }

        // D-123 A3 (2026-11-28): a FINISH-IN-ACT plan ends the encounter where it runs to the orgasm, with the very flag the
        // finish family's outcome sets - the plan asked for the finish and the finish fact landed, so the scene closes exactly
        // once. A stop-at-act plan never takes this path, so it keeps its own ending.
        if (!endsEncounter
            && string.Equals(input.Plan.StopPoint, StoryletStopPoints.FinishInAct, StringComparison.Ordinal)
            && newFacts.Any(fact => string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)))
        {
            endsEncounter = true;
        }

        var boundary = SceneBoundary.Apply(new SceneBoundaryRequest(
            input.State.Facts,
            newFacts,
            boundaryLocations,
            moves,
            input.Plan.RoleBindings,
            input.SceneSatiety,
            arcView,
            endsEncounter,
            input.Plan.StepIndex,
            input.Plan.ClockEnd,
            input.NextFactId,
            input.Plan.SceneLocationId,
            // D-242: the room graph and the authored roles, so the boundary can resolve a presence move to a vantage and
            // close the scene on a CLEAR sightline to the pair's cover (the bar/the fire/the fridge). Null on a caller
            // without them (a fixture): the room-graph interruption is a no-op.
            input.Locations.Locations.FirstOrDefault(location =>
                string.Equals(location.Id, input.Plan.SceneLocationId, StringComparison.Ordinal)),
            input.State.Agents.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.Role,
                StringComparer.Ordinal),
            // D-379/D-379B: the frame the opening beat resolved, written beside the scene-open this pass may write.
            input.Plan.EncounterFrame,
            // D-379 S2: the committed route's own plan record — the beat's private relocation and whether it fired.
            input.Plan.RouteRelocation,
            input.Plan.RouteApplied,
            // D-437: the opening beat's per-actor speech modes, written beside the scene-open this pass may write.
            input.Plan.SpeechModes,
            MaterialChangeFrames: input.Plan.MaterialChangeFrames,
            EncounterId: input.Plan.EncounterId,
            AgentRuntimes: intermediate.Agents,
            MaxOtherMen: input.Plan.MaxOtherMen,
            PolicyContext: input.EncounterPolicyContext is { } policyContext
                ? policyContext with { State = intermediate with { Agents = new SortedDictionary<string, AgentRuntime>(intermediate.Agents.ToDictionary(
                    pair => pair.Key,
                    pair => boundaryLocations.TryGetValue(pair.Key, out var location)
                        ? pair.Value with { LocationId = location } : pair.Value,
                    StringComparer.Ordinal), StringComparer.Ordinal) } }
                : null));

        // The stamp REPLACES the step's fact list (a stamped fact is a new record with the same id and channel), so the
        // journaled facts and the state agree on the scene every scene-scoped fact happened in.
        newFacts.Clear();
        newFacts.AddRange(boundary.StepFacts);
        foreach (var fact in boundary.NewFacts)
        {
            newFacts.Add(fact);
        }

        foreach (var sceneEvent in boundary.Events)
        {
            steps.Add(new CommitStep(
                string.Equals(sceneEvent.Kind, "scene-stamp", StringComparison.Ordinal) ? "scene-stamp" : "scene",
                sceneEvent.Detail));
        }

        // --- Stage 6a-prelude: the concealed watcher's return (D-322, operator 2026-12-13). ---
        // The watcher pass already decided his response while he was hidden. The boundary has now written the
        // encounter's close, so this is the first point where the release can see it. If he must return, he goes back
        // to the place the wife believes he is in; if no sighting survives, the skip is journaled and no place is
        // invented. The post-release "she was away" reading uses the pre-return map, so his alibi move does not
        // retroactively make the pair look separated.
        var postBoundaryLocations = new SortedDictionary<string, string?>(workingLocations, StringComparer.Ordinal);
        if (WatcherReturn.Decide(
                input.State,
                newFacts,
                input.NextFactId,
                input.Plan.ClockEnd,
                input.Plan.StepIndex) is { } watcherReturn)
        {
            if (watcherReturn.Release is { } releaseFact && watcherReturn.Place is { } returnPlace)
            {
                newFacts.Add(releaseFact);
                // D-378: the rendered return's own plan has already walked him to the believed place in this same
                // commit. Only append the state move when this path somehow has no plan move to rely on; the journal
                // must never show two moves for the one visible return.
                if (!workingLocations.TryGetValue(watcherReturn.HusbandId, out var currentLocation)
                    || !string.Equals(currentLocation, returnPlace, StringComparison.Ordinal))
                {
                    workingLocations[watcherReturn.HusbandId] = returnPlace;
                    moves.Add(new MoveUpdate(watcherReturn.HusbandId, returnPlace));
                }
                steps.Add(new CommitStep(WatcherReturn.CommitStep, watcherReturn.Detail));
            }
            else
            {
                // No sighting of him survives: no place he was "supposed" to be in, and the engine does not invent one.
                steps.Add(new CommitStep("watcher-return-skipped", watcherReturn.Detail));
            }
        }

        // --- Stage 6a: THE RELEASE IS THE PACING (POST-CROSSING, 2026-12-09). ---
        // The finish that landed THIS step moves the actors (Ã‚Â§4): her arousal down (less when she did not come Ã¢â‚¬â€ the
        // frustration leaves it high), her thrill up, her guilt up when she carries the conscience boundary; his arousal
        // and tension down; the husband's tension up when he saw or nearly saw and his attentiveness up when she was away.
        // No cooldown, no counter and no timer is written: the stats are the pacing. It runs AFTER the boundary so the
        // scene's own satiety reading is the pre-release one (the finish is what closes the encounter, not her arousal on
        // the same step), and its updates join the same journaled delta as every other effect.
        var release = PostCrossing.Release(input.State, newFacts, postBoundaryLocations, input.Plan.ClockEnd);
        if (release.Moves.Count > 0)
        {
            // The pair the FINISH named, not the first other man in the cast: a multi-man party must move the man the beat
            // finished with.
            var releaseWife = release.WifeId;
            var releaseOther = release.OtherId;
            var releaseHusband = PostCrossing.AgentForRole(input.State, DramaRoles.Husband);
            if (releaseWife is not null && releaseOther is not null)
            {
                var releaseEffects = new List<CelExpression>(release.Moves.Count);
                foreach (var move in release.Moves)
                {
                    releaseEffects.Add(CelParser.Parse(PostCrossing.EffectSource(move)));
                }

                Absorb(CelEffects.Apply(
                    releaseEffects,
                    view,
                    PostCrossing.ReleaseBindings(releaseWife, releaseOther, releaseHusband),
                    context,
                    DimensionRegistry.ResolveNumericSpec));
                mergedDimensions = DeltaPaths.Merge(dimensionUpdates);
                foreach (var detail in release.Details)
                {
                    steps.Add(new CommitStep("release", detail));
                }
            }
        }

        // --- Stage 6a-bis: an encounter interrupted before the release (POST-CROSSING, 2026-12-09). ---
        // A scene that closed on this step with a contact and no finish is the interrupted case: both stay hot and the
        // beats may name the thing left undone. It reads the boundary's own close facts (the scene and the reason are
        // already decided), never a counter, and writes one `unfinished` per pair per scene.
        foreach (var unfinished in PostCrossing.MarkUnfinished(
                     input.State,
                     newFacts,
                     input.Plan.StepIndex,
                     input.Plan.ClockEnd,
                     input.NextFactId))
        {
            newFacts.Add(unfinished.Fact);
            steps.Add(new CommitStep("unfinished", unfinished.Detail));
        }

        // --- Stage 6b: the awakening drift (AWAKENING COMPLETE, 2026-11-23; THEME-MODEL Ã‚Â§2 #5). ---
        // A good encounter PERMANENTLY moves her numbers. It runs AFTER the scene boundary because the drift is the
        // AFTERMATH of the encounter: the boundary has stamped this step's finish with the scene it happened in (which the
        // pass records), and has possibly closed the encounter. It reads the step's committed facts for the trigger
        // (a landed her-finish at or above the strong tier, or a shared-pleasure fact with a man who is not her husband)
        // and the pre-step state for the night's cap, so its one Backstory fact and its dimension updates are part of the
        // same journaled delta as every effect. Nothing decays these numbers afterwards: the pass never subtracts, and no
        // DriftRule targets the dimensions it writes.
        if (AwakeningDrift.Apply(
                input.State,
                newFacts,
                input.Plan,
                input.Plan.StepIndex,
                input.Plan.ClockEnd,
                input.NextFactId) is { } awakening)
        {
            dimensionUpdates.AddRange(awakening.Updates);
            newFacts.AddRange(awakening.Facts);
            // A capped encounter is journaled too (the beat WAS a good one; the night's cap is what stopped it), so a
            // sweep can see why a fourth good finish moved nothing.
            steps.Add(new CommitStep("awakening", AwakeningDrift.Detail(awakening.Reading)));
            // The drift's dimension updates joined the merged list after arc recognition read it; the FINAL state must
            // include them, so the merge is recomputed once here (the arc reading itself stays the pre-drift reading of
            // the encounter that caused it, which is the order the model describes).
            mergedDimensions = DeltaPaths.Merge(dimensionUpdates);
        }

        // --- Stage 6c: the dyad's history (THE AFFAIR AND THE FLING, 2026-11-23; THEME-MODEL Ã‚Â§3). ---
        // A dyad whose intimacy belongs to an earlier day, at least a night ago, is a dyad with a past: one Backstory
        // fact (`lovers-before`) that makes the Fling's acts ineligible and the Affair's acts eligible, which is the ONE
        // difference between the two themes. It runs at the end, after the boundary has written this step's scene facts,
        // and it never writes twice for one pair.
        foreach (var history in DyadHistory.Apply(
                     input.State,
                     newFacts,
                     input.Plan.StepIndex,
                     input.Plan.ClockEnd,
                     input.NextFactId))
        {
            newFacts.Add(history.Fact);
            steps.Add(new CommitStep("dyad-history", history.Detail));
        }

        // --- Stage 6d: the day cycle (STEP 10, TIME-AND-OCCASIONS Ã‚Â§3.1/Ã‚Â§3.2). ---
        // The chapter boundary: a multi-day span plays one day at a time. When this beat's clock left the day (because the
        // previous beat's bedtime ended it and the world advance applied the night, or because an ordinary beat's advance
        // crossed the day's end), the pass closes the day that ended with its one-line summary and opens the next; the
        // first commit of the span anchors day 1. It runs last Ã¢â‚¬â€ after the boundary stamped the encounter and after the
        // dyad's history read the encounter's day Ã¢â‚¬â€ and it writes NOTHING for a single-chapter span, so the Party has no
        // day facts and never opens a day 2. It reads the committed facts for the day's tally; no clock is re-derived.
        var dayCycle = DayCycle.Apply(
            input.State,
            newFacts,
            input.Plan,
            input.Timeframe,
            input.NightSkipMinutes,
            input.NextFactId,
            // STEP 10: the night-closing declaration is the storylet's own payload (`dayEnd`), read here so no caller has
            // to repeat it and a retried/replayed step reads the same value the beat was selected with.
            input.Storylet.Payload.DayEnd is true);
        if (dayCycle.Facts.Count > 0)
        {
            newFacts.AddRange(dayCycle.Facts);
            steps.Add(new CommitStep("day", DayCycle.Detail(dayCycle)));
        }

        // --- Completion: an arc reaching a basin closes THAT ARC, not the story. Session completion is scheduled only by
        // the completion check at the timeline's end (or an explicit scenario completion), so a resolved arc leaves the
        // night running with ordinary play. ---
        var completion = input.State.Completion;

        var committed = BuildState(
            input,
            mergedDimensions,
            newFacts,
            beliefUpdates,
            cooldownUpdates,
            moves,
            completion);

        return new CommitResult(
            committed,
            steps,
            newFacts,
            mergedDimensions,
            beliefUpdates,
            milestoneUpdates,
            cooldownUpdates,
            moves,
            [],
            completion,
            presenceRejections,
            rejectedFacts);
    }

    /// <summary>
    /// Applies one journaled <see cref="StateDelta"/> to a state and returns the new state. It is the same composition
    /// path <see cref="Commit"/> uses, exposed for replay and inspection tools; it never mutates
    /// <paramref name="state"/>.
    /// </summary>
    public static DramaState ApplyDelta(
        DramaState state,
        StateDelta delta,
        int stepIndex,
        int clockMinute,
        Completion? completion,
        IReadOnlyList<RngDraw> draws)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(delta);
        ArgumentNullException.ThrowIfNull(draws);

        return Compose(
            state,
            delta.DimensionUpdates,
            delta.NewFacts,
            delta.BeliefUpdates,
            delta.CooldownUpdates,
            delta.Moves,
            completion,
            stepIndex,
            clockMinute,
            draws);
    }

    private static DramaState BuildState(
        CommitInput input,
        IReadOnlyList<DimensionUpdate> updates,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyList<BeliefUpdate> beliefs,
        IReadOnlyList<CooldownUpdate> cooldowns,
        IReadOnlyList<MoveUpdate> moves,
        Completion? completion)
        => Compose(
            input.State,
            updates,
            newFacts,
            beliefs,
            cooldowns,
            moves,
            completion,
            input.Plan.StepIndex,
            input.Plan.ClockEnd,
            input.Plan.Draws);

    private static DramaState Compose(
        DramaState state,
        IReadOnlyList<DimensionUpdate> updates,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyList<BeliefUpdate> beliefs,
        IReadOnlyList<CooldownUpdate> cooldowns,
        IReadOnlyList<MoveUpdate> moves,
        Completion? completion,
        int stepIndex,
        int clockMinute,
        IReadOnlyList<RngDraw> draws)
    {
        var agents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal);
        var dyads = new SortedDictionary<string, DyadRuntime>(state.Dyads, StringComparer.Ordinal);
        var couples = new SortedDictionary<string, CoupleRuntime>(state.Couples, StringComparer.Ordinal);
        var reasons = new SortedDictionary<string, ReasonTrack>(state.Reasons, StringComparer.Ordinal);

        foreach (var update in updates)
        {
            var path = DeltaPaths.Parse(update.Path);
            switch (path.Root)
            {
                case "agent":
                {
                    var agent = RequireAgent(agents, path.Owner);
                    var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
                    {
                        [path.Member] = update.After,
                    };
                    agents[path.Owner] = agent with { Dims = dims };
                    break;
                }

                case "dyad":
                {
                    var (a, b) = SplitPair(path.Owner);
                    var key = $"{a}|{b}";
                    if (!dyads.ContainsKey(key))
                    {
                        key = $"{b}|{a}";
                    }

                    if (!dyads.TryGetValue(key, out var dyad))
                    {
                        throw RuntimeError($"dyad '{path.Owner}' does not exist.");
                    }

                    var dims = new SortedDictionary<string, decimal>(dyad.Dims, StringComparer.Ordinal)
                    {
                        [path.Member] = update.After,
                    };
                    dyads[key] = dyad with { Dims = dims };
                    break;
                }

                case "couple":
                {
                    var (a, b) = SplitPair(path.Owner);
                    var key = StateCelView.CoupleKey(a, b);
                    if (!couples.TryGetValue(key, out var couple))
                    {
                        throw RuntimeError($"couple '{path.Owner}' does not exist.");
                    }

                    couples[key] = ApplyCouple(couple, path, update.After);
                    break;
                }

                case "reason":
                {
                    var (agentId, reasonId) = SplitPair(path.Owner);
                    var key = $"{agentId}|{reasonId}";
                    if (!reasons.TryGetValue(key, out var track))
                    {
                        throw RuntimeError($"reason track '{key}' does not exist.");
                    }

                    reasons[key] = track with { Progress = update.After };
                    break;
                }

                case "location":
                    throw RuntimeError(
                        $"'{update.Path}' cannot be committed: location privacy is authored scenario data, not runtime state.");

                default:
                    throw RuntimeError($"delta path '{update.Path}' has no committer for root '{path.Root}'.");
            }
        }

        foreach (var move in moves)
        {
            var agent = RequireAgent(agents, move.AgentId);
            agents[move.AgentId] = agent with { LocationId = move.LocationId };
        }

        var facts = new List<Fact>(state.Facts);
        facts.AddRange(newFacts);

        var beliefMap = new SortedDictionary<string, Belief>(state.Beliefs, StringComparer.Ordinal);
        foreach (var belief in beliefs)
        {
            beliefMap[$"{belief.HolderId}|{belief.PropositionKey}"] = new Belief(
                belief.HolderId,
                belief.PropositionKey,
                belief.BelievedValue,
                belief.Confidence,
                belief.Level,
                belief.AboutAgentId,
                belief.Pretence,
                belief.SourceFactId);
        }

        var cooldownMap = new SortedDictionary<string, Cooldown>(state.Cooldowns, StringComparer.Ordinal);
        foreach (var cooldown in cooldowns)
        {
            cooldownMap[cooldown.Key] = new Cooldown(cooldown.UntilMinute, cooldown.UntilStep);
        }

        var rng = new SortedDictionary<string, long>(state.Rng, StringComparer.Ordinal);
        foreach (var draw in draws)
        {
            var next = draw.Index + 1;
            if (!rng.TryGetValue(draw.StreamName, out var current) || current < next)
            {
                rng[draw.StreamName] = next;
            }
        }

        return state with
        {
            StepIndex = stepIndex,
            Clock = new WorldClock(clockMinute),
            Agents = agents,
            Dyads = dyads,
            Couples = couples,
            Reasons = reasons,
            Beliefs = beliefMap,
            Facts = facts,
            Cooldowns = cooldownMap,
            Rng = rng,
            Completion = completion,
        };
    }

    private static CoupleRuntime ApplyCouple(CoupleRuntime couple, DeltaPath path, decimal after)
    {
        switch (path.Member)
        {
            case "intimacy.frequency":
                return couple with { Frequency = after };
            case "intimacy.variety":
                return couple with { Variety = after };
            case "intimacy.initiativeBalance":
                return couple with { InitiativeBalance = after };
            case "intimacy.satisfaction":
            {
                if (path.Partner is null)
                {
                    throw RuntimeError($"'{path.Root}.{path.Owner}.{path.Member}' has no satisfaction partner.");
                }

                var satisfaction = new SortedDictionary<string, decimal>(couple.Satisfaction, StringComparer.Ordinal)
                {
                    [path.Partner] = after,
                };
                return couple with { Satisfaction = satisfaction };
            }

            default:
                throw RuntimeError($"couple item '{path.Member}' cannot be committed.");
        }
    }

    private static IReadOnlyList<string> Perceivers(
        CommitInput input,
        Fact fact,
        IReadOnlyDictionary<string, string?> workingLocations)
    {
        switch (fact.Channel)
        {
            case FactChannels.Public:
            {
                var present = new List<string>();
                foreach (var pair in workingLocations)
                {
                    if (string.Equals(pair.Value, input.SceneLocationId, StringComparison.Ordinal))
                    {
                        present.Add(pair.Key);
                    }
                }

                return present;
            }

            case FactChannels.Covert:
            {
                var covert = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var action in input.Storylet.Payload.Contract.CovertActions)
                {
                    if (input.Plan.RoleBindings.TryGetValue(action.ActorRole, out var actor))
                    {
                        covert.Add(actor);
                    }
                }

                foreach (var noticing in input.Noticing)
                {
                    if (noticing.Noticed)
                    {
                        covert.Add(noticing.ObserverAgentId);
                    }
                }

                return new List<string>(covert);
            }

            case FactChannels.Private:
                return NamedAgents(input, fact);

            case FactChannels.Backstory:
                return [];

            default:
                throw ConfigError($"Kind='FactType', EntryId='{fact.FactTypeId}' field 'channel': unknown channel '{fact.Channel}'.");
        }
    }

    /// <summary>
    /// The agents a fact's args name, in ordinal id order: every string arg equal to a known agent id names that agent.
    /// It is the committer's counterpart of the view builder's private-fact rule, so perception there and a belief holder
    /// here cannot disagree. Args naming no agent yield no perceivers; an unknown id is not a holder.
    /// </summary>
    private static List<string> NamedAgents(CommitInput input, Fact fact)
    {
        var named = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value && input.State.Agents.ContainsKey(value))
            {
                named.Add(value);
            }
        }

        return new List<string>(named);
    }

    private static bool Influences(FactInfluence influence, Fact fact, string perceiver, string storyletId)
    {
        if (string.Equals(influence.Perceiver, AnyPerceiver, StringComparison.Ordinal))
        {
            return true;
        }

        if (!fact.Args.TryGetValue(influence.Perceiver, out var value))
        {
            throw ConfigError(
                $"Kind='Storylet', EntryId='{storyletId}': fact type '{fact.FactTypeId}' influence names perceiver arg '{influence.Perceiver}', which the fact does not carry.");
        }

        if (value is not string agentId)
        {
            throw ConfigError(
                $"Kind='FactType', EntryId='{fact.FactTypeId}' field 'influence.perceiver': '{influence.Perceiver}' must be an agent arg.");
        }

        return string.Equals(agentId, perceiver, StringComparison.Ordinal);
    }

    private static SortedDictionary<string, object> FactBindings(Fact fact)
        => new(fact.Args, StringComparer.Ordinal);

    /// <summary>
    /// The belief head as it stands before this step's sightings: the pre-step map plus the updates this commit has
    /// already produced. It is what the sighting writer de-duplicates against, so an observer who already holds "I saw
    /// Ken in the living room" does not write the identical belief row every beat.
    /// </summary>
    private static Dictionary<string, Belief> BeliefMap(
        SortedDictionary<string, Belief> before,
        IReadOnlyList<BeliefUpdate> updates)
    {
        var map = new Dictionary<string, Belief>(StringComparer.Ordinal);
        foreach (var pair in before)
        {
            map[pair.Key] = pair.Value;
        }

        foreach (var update in updates)
        {
            map[$"{update.HolderId}|{update.PropositionKey}"] = new Belief(
                update.HolderId,
                update.PropositionKey,
                update.BelievedValue,
                update.Confidence,
                update.Level,
                update.AboutAgentId,
                update.Pretence,
                update.SourceFactId);
        }

        return map;
    }

    /// <summary>
    /// Stamps the evidence a perception belief was formed from, and scores the belief from that evidence. The fact is the
    /// source, the proposition about a person names that person, and confidence/level come from the fact type's
    /// observability: an Observable event a character watched is believed at 0.9 and level 2, while an Interpretive
    /// reading of a scene is believed at 0.6 and level 1. That is what stops every belief in the tree from being the same
    /// constant proposition (AWARENESS-PROFILES-FIT section 1); a belief a storylet writes as a direct <c>believe()</c>
    /// effect still keeps the confidence its author declared, because no perceived fact produced it.
    /// </summary>
    private static StateDelta WithEvidence(StateDelta delta, Fact fact, string perceiver, CommitInput input)
    {
        if (delta.BeliefUpdates.Count == 0)
        {
            return delta;
        }

        var observability = FindFactTypeOrNull(input.FactTypes, fact.FactTypeId)?.Observability;
        // S4 (SCENE-FRAMING DESIGN D.2/D.3): the evidence a belief was formed from scores it. A fact that records HOW it
        // was perceived (`saw` / `heard` / `told` / `found-evidence` / `cover-failure` / `excuse`) is worth exactly that
        // evidence; a fact that records none keeps the pre-S4 reading from its observability (an Observable event 0.9,
        // an Interpretive reading 0.6). This is what stops a glimpsed shape, a sound through a wall and an excuse that
        // does not add up from all being the same 0.6, and it is why a suspicion can never score as high as a discovery.
        var (confidence, level, _) = EvidenceScale.Score(fact, observability);

        var stamped = new List<BeliefUpdate>(delta.BeliefUpdates.Count);
        foreach (var update in delta.BeliefUpdates)
        {
            var about = update.AboutAgentId;
            if (about is null)
            {
                about = OtherAgent(fact, perceiver, input);
            }

            var source = update.SourceFactId;
            if (source is null)
            {
                source = fact.FactId;
            }

            stamped.Add(update with
            {
                Confidence = confidence,
                Level = level,
                AboutAgentId = about,
                SourceFactId = source,
            });
        }

        return delta with { BeliefUpdates = stamped };
    }

    /// <summary>
    /// The agent a fact is ABOUT, from the perceiver's side: the first Agent-typed argument naming a known agent other
    /// than the perceiver, in ordinal argument order. Null when the fact names nobody else (a world event).
    /// </summary>
    private static string? OtherAgent(Fact fact, string perceiver, CommitInput input)
    {
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value
                && !string.Equals(value, perceiver, StringComparison.Ordinal)
                && input.State.Agents.ContainsKey(value))
            {
                return value;
            }
        }

        return null;
    }

    private static string SightingDetail(Fact sighting)
    {
        var observer = sighting.Args.TryGetValue(SightingWriter.ObserverArg, out var rawObserver)
            ? rawObserver as string
            : null;
        if (observer is null)
        {
            observer = "?";
        }

        var target = sighting.Args.TryGetValue(SightingWriter.TargetArg, out var rawTarget)
            ? rawTarget as string
            : null;
        if (target is null)
        {
            target = "?";
        }

        return observer + ":" + target + ":" + sighting.FactId;
    }

    private static bool IsBelieve(CelExpression effect)
        => effect is CelCall call && call.Target is CelIdentifier identifier && identifier.Name == "believe";

    private static StoryletOutcome FindOutcome(StoryletEntry storylet, ResolvedCheck check)
    {
        foreach (var declared in storylet.Payload.Checks)
        {
            if (!string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var outcome in declared.Outcomes)
            {
                if (string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                {
                    return outcome;
                }
            }

            throw ConfigError(
                $"Kind='Storylet', EntryId='{storylet.Id}' field 'checks.{check.CheckId}.outcomes': no branch '{check.OutcomeId}'.");
        }

        throw ConfigError($"Kind='Storylet', EntryId='{storylet.Id}' field 'checks': no check '{check.CheckId}'.");
    }

    private static FactType FindFactType(IReadOnlyList<FactTypeEntry> factTypes, string factTypeId)
    {
        foreach (var entry in factTypes)
        {
            if (string.Equals(entry.Id, factTypeId, StringComparison.Ordinal))
            {
                return entry.Payload;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='FactType', EntryId='{factTypeId}': the committed fact type is not in the pinned catalog.");
    }

    /// <summary>
    /// The catalog payload for a fact type, or <c>null</c> when the id is not a catalog fact type. The engine's own
    /// types (<see cref="MilestoneFactType"/>, the prologue-aspect coverage fact) are deliberately not catalog entries,
    /// and presence resolution must skip them rather than fail a step on its own bookkeeping.
    /// </summary>
    private static FactType? FindFactTypeOrNull(IReadOnlyList<FactTypeEntry> factTypes, string factTypeId)
    {
        foreach (var entry in factTypes)
        {
            if (string.Equals(entry.Id, factTypeId, StringComparison.Ordinal))
            {
                return entry.Payload;
            }
        }

        return null;
    }

    /// <summary>
    /// The first Agent-typed argument of <paramref name="fact"/> that names an agent the session does not contain, or null
    /// when every agent argument resolves. Reading the fact type's own schema is what makes this precise: a Text argument
    /// that happens to look like a name is not touched, and a fact type with no agent arguments can never fail it. This is
    /// the commit boundary's guarantee that an extraction claim about a character who does not exist is a refused FACT,
    /// never a dead step (session 840bd051 step 17).
    /// </summary>
    /// <summary>
    /// D-124 / D-090 (C3): a PROSE-EXTRACTED <c>husband-stance</c> claim that would move the night backwards is refused by
    /// name (the same per-fact-claim shape as the unknown-agent rejection). The current value is the newest stance among
    /// the committed facts plus this step's own effect facts and kept claims, so a beat that changes the stance forward in
    /// its own effects is the new reference. A beat's own authored stance effect is never passed through here.
    /// </summary>
    private static FactRejection? StanceRegression(Fact fact, DramaState state, IReadOnlyList<Fact> alreadyAdded)
    {
        if (!string.Equals(fact.FactTypeId, HusbandStance.FactType, StringComparison.Ordinal)
            || !fact.Args.TryGetValue("stance", out var value)
            || value is not string proposed)
        {
            return null;
        }

        var current = HusbandStance.Current(state.Facts.Concat(alreadyAdded));
        if (!HusbandStance.Regresses(current, proposed))
        {
            return null;
        }

        return new FactRejection(
            HusbandStance.Code,
            fact.FactId,
            fact.FactTypeId,
            "stance",
            proposed,
            $"the night already records stance '{current}', so '{proposed}' would move it backwards (D-124: a stance may "
            + "change only forward, and only through the beat that shows the change). The claim was refused and nothing "
            + "moved; the step commits.");
    }

    private static FactRejection? UnknownAgentArgument(Fact fact, CommitInput input)
    {
        for (var i = 0; i < input.FactTypes.Count; i++)
        {
            var declared = input.FactTypes[i];
            if (!string.Equals(declared.Id, fact.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var argument in declared.Payload.Args)
            {
                if (argument.Type != FactArgType.Agent)
                {
                    continue;
                }

                if (!fact.Args.TryGetValue(argument.Name, out var raw)
                    || raw is not string agentId
                    || agentId.Length == 0
                    || input.State.Agents.ContainsKey(agentId))
                {
                    continue;
                }

                return new FactRejection(
                    UnknownAgentArgumentCode,
                    fact.FactId,
                    fact.FactTypeId,
                    argument.Name,
                    agentId,
                    $"the {fact.Provenance}-originated fact '{fact.FactId}' of type '{fact.FactTypeId}' names "
                    + $"'{agentId}' in its '{argument.Name}' argument, and no agent of that id or name is in the session's "
                    + $"cast ({input.State.Agents.Count} agents). The fact was refused and nothing moved; the step commits.");
            }

            return null;
        }

        return null;
    }

    private static AgentRuntime RequireAgent(SortedDictionary<string, AgentRuntime> agents, string agentId)
    {
        if (!agents.TryGetValue(agentId, out var agent))
        {
            throw RuntimeError($"agent '{agentId}' does not exist.");
        }

        return agent;
    }

    private static (string A, string B) SplitPair(string owner)
    {
        var parts = owner.Split('|');
        if (parts.Length != 2)
        {
            throw RuntimeError($"'{owner}' is not an 'a|b' owner key.");
        }

        return (parts[0], parts[1]);
    }

    private static DramaConfigurationException RuntimeError(string message) => new("DRAMA-CEL-003", message);

    private static DramaConfigurationException ConfigError(string reason) => new("DRAMA-CFG-002", reason);

/// <summary>D-338: the agents the beat's own plan moves (its arrivals plus the relocation/arrival updates already queued).</summary>
    private static IReadOnlySet<string> PlannedMoverIds(StepPlan plan, IReadOnlyList<MoveUpdate> moves)
    {
        var ids = new HashSet<string>(plan.ArrivedAgentIds, StringComparer.Ordinal);
        foreach (var move in moves)
        {
            ids.Add(move.AgentId);
        }

        return ids;
    }

    /// <summary>D-338: the cast's principals (the pair and the other man), the only agents a prose move may not displace.</summary>
    private static IReadOnlySet<string> PrincipalIds(DramaState state)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var agent in state.Agents.Values)
        {
            if (agent.Principal)
            {
                ids.Add(agent.AgentId);
            }
        }

        return ids;
    }
}

/// <summary>DATA-MODEL 12.1: the fact channels a committed fact may carry.</summary>
public static class FactChannels
{
    public const string Public = "Public";

    public const string Covert = "Covert";

    public const string Private = "Private";

    public const string Backstory = "Backstory";

}
