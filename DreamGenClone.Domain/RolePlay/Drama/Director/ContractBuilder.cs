using System.Text;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs of one contract build (stage 4, ARCHITECTURE-V2 section 11).</summary>
/// <param name="ArrivedAgentIds">
/// The bound agents the plan records as brought into the scene by the beat's own declared <c>move</c>/<c>move_to</c>
/// (<see cref="StepPlan.ArrivedAgentIds"/>). A position whose agent arrived gets the arrival as a must-include clause, so
/// "he comes to her" is an event of the beat rather than a silent teleport. Null/empty means the beat moved nobody.
/// </param>
/// <param name="SceneLocationLabel">
/// The authored label of the plan's recorded place, when the caller knows it. A storylet that declares a relocation
/// gets a must-include clause naming where the beat takes the pair ("she leads him out to the garden"), because a
/// relocation is a WALK the reader has to see, not a cut to a new room; without a label the clause falls back to the
/// place id.
/// </param>
/// <param name="RelocationApplied">
/// Whether the storylet's private-relocation policy actually moved the beat (S4b, 2026-11-20): an unconditional
/// <c>private</c> always does; a <c>private-if-needed</c> does only when the place it started in was not private enough.
/// A suppressed policy is a beat in the room the pair are already in, so an arrival there is the ordinary
/// "he comes to her" clause and NOT the relocation walk. Defaults to <c>true</c> so a caller that predates the
/// conditional policy keeps the unconditional reading of <see cref="Storylet.Relocation"/>.
/// </param>
public sealed record ContractRequest(
    StoryletEntry Storylet,
    IReadOnlyDictionary<string, string> Bindings,
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<ResolvedNoticing> Noticing,
    TempoBounds Tempo,
    string TempoId,
    int Rung,
    IReadOnlyList<string> BoundaryRuleIds,
    IReadOnlyDictionary<string, AgentControl> AgentControl,
    IReadOnlyDictionary<string, string>? AgentDisplayNames = null,
    IReadOnlyDictionary<string, string>? Spouses = null,
    IReadOnlyList<string>? ArrivedAgentIds = null,
    string? SceneLocationLabel = null,
    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN A.6): the scene brief. Its <see cref="SceneBrief.MustNotClauses"/> are the frame's
    /// ENFORCEABLE half and are appended to every position's <c>mustNot</c>, because a place's limit that only the writer
    /// knows is a suggestion. The brief never adds a must-include and never changes the resolved branch.
    /// </summary>
    SceneBrief? Brief = null,
    bool RelocationApplied = true,
    /// <summary>
    /// 2026-11-21: the beat records the marriage bed as its place and her husband is one door away (the place ranking's
    /// <c>MaritalRisk</c>). Every position's contract then carries the door/risk clause, because the marital room is a
    /// deliberate choice with consequences, not a private room like any other.
    /// </summary>
    bool MaritalRoomRisk = false,
    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the ending the engine selected from the move catalog. When set, the scene
    /// section states where it lands and how she takes it — the beat itself carries no place, so without this the writer has
    /// to invent one, which is exactly the drift the per-act finish beats encoded.
    /// </summary>
    FinishChoice? Finish = null,

    /// <summary>
    /// 2026-11-21: the authored label of the place the most recent encounter happened in (the newest <c>scene-open</c>'s
    /// <c>loc</c>). A beat that carries her confession gets a grounding clause naming it, so a confession cannot invent
    /// "on this table" when the encounter was in the guest room.
    /// </summary>
    string? EncounterPlaceLabel = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): the condition a mid-scene <c>scene-transforming</c> theme added to this scene ("someone
    /// is watching"). It joins every position's must-include; it never replaces the beat's own action or its resolved
    /// branch, which is what "add a condition to the scene rather than replace the scene's contract" means.
    /// </summary>
    string? SceneCondition = null,
    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the payloads of the hard boundary rules in force for this step, so each position's
    /// contract can carry the rule's CONCRETE must-not clause. <see cref="BoundaryRuleIds"/> is the applicable set (the
    /// caller applies <c>BoundaryRuleApplicability</c>); a rule whose payload is absent here simply contributes no clause,
    /// which keeps a caller that predates the payload (a fixture) compiling and behaving as before.
    /// </summary>
    IReadOnlyList<BoundaryRuleEntry>? BoundaryRules = null,
    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23, THEME-MODEL §4): the scenario's other men, in pool order (<c>other</c>, then
    /// <c>other2</c>, …). When there are two or more, every position of a beat that binds a pool role carries a clause
    /// naming the bound suitor and a prohibition on handing his part to the other man. Null/one means the scenario has a
    /// single other man, so every caller that predates this field builds a byte-identical contract.
    /// </summary>
    IReadOnlyList<string>? OtherManNames = null,
    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): how much of a betrayal her night has reached, read from committed state by the
    /// caller (<see cref="BetrayalHistory.Of"/>). A confession beat and a discovery beat use it to name what actually
    /// happened — "a blowjob", not "cheating" — instead of writing the binary disclosure. Null means the caller does not
    /// run the scale (a fixture, a preview) and every contract is exactly as it was before this release.
    /// </summary>
    BetrayalRecord? Betrayal = null,
    /// <summary>
    /// B2 (2026-11-28, session 4b579265): the bound agents who ALREADY arrived at the house earlier in the night. A beat that
    /// brings one of them into a room must stage a move from elsewhere in the house, never a second party arrival - the audit
    /// night replayed the prologue's arrival at beat 6, bag in hand and front door not yet shut, an hour after it happened.
    /// Appended LAST so every positional caller keeps its meaning.
    /// </summary>
    IReadOnlyCollection<string>? AlreadyInTheHouseAgentIds = null,
    /// <summary>B5: the agents' live runtimes, so a spoken move carries the register its own state implies. Appended LAST.</summary>
    IReadOnlyDictionary<string, AgentRuntime>? Agents = null,
    /// <summary>D-063: the one-line disposition note for a claim beat, from ClaimModes. Null for every other beat.</summary>
    string? ClaimDisposition = null,
    /// <summary>D-063: the mode the plan intends her to reach, written into the clause so the page shows a choice.</summary>
    string? ClaimPlannedMode = null,
    /// <summary>
    /// D-142 spec v2 §3/§8: the act the scene has open, read from committed state by the caller
    /// (<see cref="ActContinuity.Open"/>). While it is set, an ACT beat's own "one act per beat" sentence and its "a new
    /// act starting" prohibition are the contradiction the spec resolves: they are suppressed and replaced by the
    /// continuity clause — named for the wife/other positions, soft (never naming the act) for the husband's. Null means no
    /// act is open, so every contract is exactly as it was before this input existed.
    /// </summary>
    OpenAct? ActInProgress = null);

/// <summary>The positions of one step, ordered by the storylet's role order.</summary>
public sealed record ContractSet(IReadOnlyList<PositionPlan> Positions);

/// <summary>
/// B-170 T-S2-32 / ARCHITECTURE-V2 section 12.3: builds the one-render beat contract for every rendering position.
/// A position's contract composes the storylet's own action with the clauses of the outcome branch each check it
/// subjects actually took, the tempo word band, the resolved intensity ceiling, the covert actions it authors, the
/// covert actions it noticed, and the hard boundary rule ids the render must respect. Composing rather than replacing
/// is deliberate: the action is what the character DOES, the branch is what the dice decided about it, and a contract
/// with only one of them is either unwritable (a Perception failure with no behaviour: live <c>wife.keep-distance</c>)
/// or contradictory (a success action asserted beside a refusal: the A5-03 attempt case). Contracts describe only the
/// current moment (I-18): there is no stage, phase, or next beat in a contract. Pure and deterministic.
/// </summary>
public static class ContractBuilder
{
    public static ContractSet Build(ContractRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Bindings);
        ArgumentNullException.ThrowIfNull(request.Checks);
        ArgumentNullException.ThrowIfNull(request.Noticing);
        ArgumentNullException.ThrowIfNull(request.Tempo);
        ArgumentNullException.ThrowIfNull(request.BoundaryRuleIds);
        ArgumentNullException.ThrowIfNull(request.AgentControl);

        var storylet = request.Storylet.Payload;
        var roles = new List<StoryletRole>(storylet.Roles);
        roles.Sort(CompareRoles);

        // GROUP SCENES (2026-11-23, THEME-MODEL §2 "Group is not a theme — it is a scene shape"). A three-principal beat
        // declares its participants (in the room, wife first). The three clause groups are computed ONCE per beat and
        // attached to every PARTICIPANT's contract:
        //   - the group clause names all of them and says none is a bystander (the positive, must-include half);
        //   - one pair clause per pair the beat's own intimacy-steps stage (the positions/acts belong to that pair);
        //   - one boundary line per participant, projected from the rules in force by that person's sex, so "each
        //     participant's boundaries" is stated for each of them rather than as one undifferentiated list.
        // A bound witness who is NOT in the room (the excluded husband in the hall) does not get these clauses: the
        // group clause is about the room he is outside of. The catalog guarantees the first rendering role is a
        // participant, so the scene render — which uses that role's contract — always carries them.
        var group = GroupClauses(request, storylet);

        var positions = new List<PositionPlan>();
        foreach (var role in roles)
        {
            if (!role.Renders)
            {
                continue;
            }

            if (!request.Bindings.TryGetValue(role.Name, out var agentId))
            {
                throw ConfigError($"Kind='Storylet', EntryId='{request.Storylet.Id}': rendering role '{role.Name}' is not bound.");
            }

            if (!request.AgentControl.TryGetValue(agentId, out var control))
            {
                throw ConfigError($"session settings agentControl has no entry for agent '{agentId}'.");
            }

            // B-170 / live DRAMA-VER-001 (wife.keep-distance): the resolved branch and the beat's own action are
            // COMPOSED, never one replacing the other. The earlier A5-03 fix stopped issuing the raw success clause for
            // a non-landing attempt, which was right for the attempt classes because their failure clause supplies an
            // alternative action ("tries to cross and is refused"). Applying "replace" to every class dropped the
            // action for Perception too, leaving the writer no behaviour to stage: the live scene staged a charged
            // moment instead. The rule is now:
            //   - the branch clause states the resolved outcome;
            //   - the beat's action is ALWAYS present, qualified by the branch for an attempt class, unchanged for a
            //     Perception or Presence branch;
            //   - the raw action is never asserted beside a failure (the attempt's qualified form is what is issued).
            var mustInclude = new List<string>();
            // A4.3 (2026-11-28): the hard-class marker belongs to the verifier, not to the writer - the clause reaches the page
            // without it and stays recognisable to the corroboration rule.
            var mustNot = new List<string>(
                storylet.Contract.MustNot.Select(StripHardClassMarker));

            // B4 (2026-11-28, session 4b579265): A DISPLAY IS AN OFFER, AND THE PAGE MUST SAY WHETHER IT LANDED. Beat 5 staged
            // `display.flash.ass` aimed at Dean, the prose said Dean "did not look up", and the state recorded the display as
            // seen. Every display act now carries the sentence that makes the page answer the question, so the extraction can
            // report `missed` instead of a gaze nobody made. It is one clause for the whole family rather than twelve content
            // edits, because it is a property of what a display IS.
            // FINISH-LOCATIONS IS THE FINISH (2026-11-30): the engine selected the move, so the page states it — where it
            // lands, how she takes it, whether she willed it or he took it. The beat has no place of its own by design.
            if (request.Finish is { } finish)
            {
                var where = finish.Move.Key;
                AddDistinct(
                    mustInclude,
                    finish.Overridden
                        ? $"The finish: he comes {where}. He took it rather than asked — his control is '{finish.Control}', and "
                          + $"she reads as '{finish.Receptivity}' while it happens; the page does not pretend she wanted it."
                        : $"The finish: he comes {where}, with his control '{finish.Control}' and her answer '{finish.Receptivity}'.");
                AddDistinct(
                    mustNot,
                    "a different landing than the one the ending names, or her reaction contradicting the register given");
            }

            // NO UNDEMANDED ENDING (2026-11-30, session 5e926fee): the writer staged his orgasm on two ACT beats whose own
            // contracts asked for the act and nothing more — "the beat ends on this act" and a stop hint are notes the model
            // does not obey. On every beat that is NOT the ending renderer the prohibition is now explicit AND enforceable:
            // the blunt sentence is the instruction the writer reads, the short phrases are what the deterministic verifier
            // matches (S2-11: a rule sentence is dead weight, a forbidden phrase fires).
            if (request.Finish is null)
            {
                AddDistinct(
                    mustNot,
                    "Do NOT write his orgasm in this beat. He does not come, cum, ejaculate, finish or spill here: the beat "
                    + "stops with the act still in progress, and his ending is a separate beat with its own instruction.");

                foreach (var phrase in FinishingPhrases)
                {
                    AddDistinct(mustNot, phrase);
                }
            }

            if (request.Storylet.Id.StartsWith("display.", StringComparison.Ordinal))            {
                AddDistinct(
                    mustInclude,
                    "State whether it landed: if the person it is aimed at does not look, was turned away, or was not there to "
                    + "see it, the page says so plainly and does NOT say he saw it.");
            }
            // S2: the frame's enforceable half. A place's limit that only the writer knows is worthless (SCENE-FRAMING
            // A.6), so the brief's must-not clauses join the storylet's own before the contradiction guard runs. They are
            // never removed by that guard: it only removes a prohibition whose fact types the landed branch establishes,
            // and a frame clause names no fact type.
            if (request.Brief is { MustNotClauses.Count: > 0 } brief)
            {
                foreach (var clause in brief.MustNotClauses)
                {
                    mustNot.Add(clause);
                }
            }
            var resolvedOutcomes = new List<ContractOutcome>();
            var branchFactTypes = new HashSet<string>(StringComparer.Ordinal);

            foreach (var check in request.Checks)
            {
                if (!string.Equals(check.SubjectAgentId, agentId, StringComparison.Ordinal))
                {
                    continue;
                }

                var declared = FindDeclaredCheck(request.Storylet, check);
                var branch = FindOutcome(request.Storylet, check);
                foreach (var clause in branch.Contract.MustInclude)
                {
                    AddDistinct(mustInclude, clause);
                }

                foreach (var clause in branch.Contract.MustNot)
                {
                    mustNot.Add(clause);
                }

                // S2 resolves exactly two outcomes: the first is taken when the draw is below the propensity (the
                // attempt succeeds) and the second otherwise. The contract states which one happened; it never leaves
                // the writer to infer it from the presence of both clauses.
                var lands = string.Equals(declared.Outcomes[0].Id, check.OutcomeId, StringComparison.Ordinal);
                string? alternative = null;
                foreach (var outcome in declared.Outcomes)
                {
                    if (!string.Equals(outcome.Id, check.OutcomeId, StringComparison.Ordinal))
                    {
                        alternative = outcome.Id;
                        break;
                    }
                }

                // The decision alone ("this branch lands") is not a playable instruction: a Perception branch needs to
                // say who notices what, a Disclosure who tells whom, and so on. The class clause is additive; it never
                // replaces the resolved-outcome line the render already states. It travels on the ContractOutcome rather
                // than in MustInclude so the verifier's lexical term check does not reject a scene that depicts the act
                // without repeating the clause's abstract vocabulary. The SUCCESS branch is passed beside the taken one:
                // a non-landing branch's own clause states the failure, so the attempt it must show is read from the
                // branch the beat was trying to reach.
                var decision = DescribeBranch(request, check, declared, branch, declared.Outcomes[0], lands);

                // The action half the writer must stage, joined to the resolved outcome rather than lost with the
                // template's success clause. For an attempt that fell flat this is the qualified attempt; for a
                // Perception or Presence branch it is the beat's authored action verbatim.
                if (decision.ContractAction is { Length: > 0 } contractAction)
                {
                    AddDistinct(mustInclude, contractAction);
                }

                // EROTIC-ARC-PLAN Phase 1 (2026-12-02): AN ACCEPTANCE MUST HAVE A REASON, exactly as a refusal must.
                // `DesireAcceptance` has carried the two-sided propensity since D-079 and a refusal cause clause that
                // nothing ever consumed, so a night could escalate without the page saying why she let it happen. On a
                // beat whose propensity IS the acceptance formula, the branch the dice took names its cause: the desire
                // terms when she lands, the resistance terms when she refuses. The clause the writer is given is the
                // clause the formula actually evaluated.
                if (DesireAcceptance.IsAcceptanceFormula(declared.Propensity))
                {
                    AddDistinct(
                        mustInclude,
                        lands
                            ? DesireAcceptance.AcceptanceClause(DramaRoles.Wife, DramaRoles.Other, DramaRoles.Husband)
                            : DesireAcceptance.CauseClause(DramaRoles.Wife, DramaRoles.Other, DramaRoles.Husband));
                }

                foreach (var factType in decision.FactTypes)
                {
                    branchFactTypes.Add(factType);
                }

                resolvedOutcomes.Add(new ContractOutcome(
                    check.CheckId,
                    check.Class,
                    check.OutcomeId,
                    alternative,
                    lands,
                    decision.Clauses,
                    decision.PlayableClauses));
            }

            // Requirement: a must-not may scope a prohibition to what the beat did not establish, but it may not forbid
            // the very act the resolved branch requires. The content pack carries the scoped wording; this guard keeps
            // an older or third-party payload from building an unsatisfiable contract.
            RemoveContradictoryProhibitions(mustNot, branchFactTypes);

            // The instruction set is the one authored for the rung the beat actually renders at, and it is the LANDED
            // branch's content (iteration 7): a clause written for rung 2 ("barely touching lips") overrides a rung-4
            // directive in practice, which is how a rung-4 ladder beat was written at a tender register on seeds
            // 20261118 and 7. A REFUSED branch never receives the register set: it carries the refusal clause instead
            // (the storylet declares it there), or the same instructions would demand the act the refusal is about and
            // the step would die on the contradiction the way it did before this rule existed.
            var landedHere = resolvedOutcomes.Count == 0 || resolvedOutcomes.All(outcome => outcome.Lands);
            if (storylet.Contract.MustIncludeByRung is { Count: > 0 } && landedHere)
            {
                foreach (var clause in MustIncludeForRung(storylet.Contract, request.Rung))
                {
                    AddDistinct(mustInclude, clause);
                }
            }

            // A rendering position that is not the subject of a resolved check keeps the storylet's own contract: it is
            // the other character in the scene, not the actor whose attempt was decided.
            else if (resolvedOutcomes.Count == 0)
            {
                foreach (var clause in storylet.Contract.MustInclude)
                {
                    AddDistinct(mustInclude, clause);
                }
            }

            // D-142 spec v2 §3: THE ONE-ACT CONTRADICTION, RESOLVED. While an act is open, an act beat would carry both the
            // act's own "one act per beat" sentence and the continuity instruction — two clauses that cannot both be
            // obeyed, which is exactly how "Dean touches her breasts while Becky is still giving him a handjob" reached the
            // page (session 7ad52cbb). The suppression is keyed on the OPEN ACT'S CODE, not on a free-text match: the beat
            // is an act beat when the storylet writes a ladder code, and an act is open when the state says so. The two
            // authored sentences are removed by their exact text (the pack's own words) and the continuity clause takes
            // their place, scoped per position: the wife and the other man read the act's name, the husband never does.
            if (request.ActInProgress is { } openAct && ActRungs.CodeOf(storylet) is not null)
            {
                var open = openAct;
                mustInclude.RemoveAll(clause => string.Equals(clause.Trim(), OneActClause, StringComparison.Ordinal));
                mustNot.RemoveAll(clause => string.Equals(clause.Trim(), NewActProhibition, StringComparison.Ordinal));
                if (IsHusbandPosition(request, agentId))
                {
                    AddDistinct(mustInclude, HusbandContinuityClause);
                }
                else
                {
                    AddDistinct(mustInclude, ContinuityClause(open, request));
                }
            }

            // 2026-11-21 (split 2026-11-21 night): the marital room with her husband one door away. The place ranking only
            // ever chooses it when the state makes it deliberate; the contract then says so, because "the room you share
            // with him, and he could come to it at any time" is the beat's risk, not a fact the writer can infer from the
            // room's name. The REQUIREMENT (the room is the marriage bed) is a short must-include event phrase; the
            // PROHIBITION (do not restage it as the other man's own room / an anonymous hotel) is a short distinctive
            // must-not phrase. The two are deliberately separate: one long explanatory sentence on either channel was
            // echoed by the writer and then failed the lexical mirror check for obeying it (seed 40, step 24).
            if (request.MaritalRoomRisk)
            {
                AddDistinct(mustInclude, MaritalRoomRequirement);
                AddDistinct(mustNot, MaritalRoomProhibition);
            }

            if (!string.IsNullOrWhiteSpace(request.SceneCondition))
            {
                // THEMES-IGNITE: additive, never a replacement. The condition is the scene's, so every rendering position
                // carries it beside its own action.
                AddDistinct(mustInclude, request.SceneCondition);
            }

            // D-123 (2026-11-28): THE ACT'S MECHANICS, COMPOSED. Identity line + mechanics + "use the bodies as described" + stop
            // line. The clause never names a body: the per-character bodies are the prompt's BODIES IN THIS SCENE block, so the
            // same act reads correctly for every cast, and the clause cannot tell the writer to do something the bodies make
            // impossible.
            // D-123 C (2026-11-28, operator ruling): the clause composes for EVERY physical beat - an act or a finish - not only
            // one that declares mechanics. A finish carries no mechanics and its clause must still exist, carry the bodies
            // sentence and end on its own "It ends ...". Mechanics are the optional half, not the gate.
            if (storylet.Mechanics is { } mechanics || IsPhysicalBeat(storylet))
            {
                AddDistinct(mustInclude, PhysicalClause(storylet, storylet.Mechanics));

                // 2026-12-02 (THE STAGING IS DATA, operator ruling): an act is a KIND of act, not a picture. Where the
                // bodies are, who drives and what is between them at the contact are read from data — the frame's
                // position table filtered by this place's surfaces, and the act's code depth capped by the place's
                // undress limit — instead of being frozen into the act's own mechanics. A finish has its own move and a
                // warm-up rung belongs to no family, so both get no staging line; a caller with no brief gets none.
                if (ActStaging.Select(storylet, request.Brief, RegisterKindOf(storylet)) is { } staging)
                {
                    AddDistinct(mustInclude, ActStaging.Clause(staging));
                }
            }

            // 2026-11-21, defect 3(b): a beat that plans her confession tells the writer to ground it in the recorded
            // encounter - the place and the act that actually happened - so the page cannot move it to another room.
            if (PlansConfession(storylet))
            {
                AddDistinct(mustInclude, ConfessionGrounding.ContractClause(request.EncounterPlaceLabel));
            }

            // THE CHEATING GRADIENT (2026-11-23): the confession and the discovery name the ACT, not the binary. The
            // caller supplies her night's highest betrayal weight; a blowjob is a mouth-band act and intercourse is the sex
            // band, and the clause below the threshold says so explicitly, so the page cannot upgrade a handjob to "we had
            // sex" (or soften intercourse to hands). Null keeps every fixture and preview contract byte-identical.
            if (request.Betrayal is { Gravity: > 0 } betrayal)
            {
                if (PlansConfession(storylet))
                {
                    AddDistinct(mustInclude, BetrayalConfessionClause(betrayal));
                }
                else if (PlansDisclosure(storylet))
                {
                    AddDistinct(mustInclude, BetrayalDiscoveryClause(betrayal));
                }
            }

            // The pair the beat stages (iteration 7; channel split 2026-11-19). A must-include is verified as an EVENT
            // the prose must contain, so it can carry only the POSITIVE half of the declaration: the intimacy belongs
            // to the pair. The other half - nobody else touches either of them or takes a part - is an ABSENCE and can
            // never be an event; it travels on the forbidden channel, which is exactly where "must not happen" lives.
            // Measured defect: a public-room ladder.1a failed all three attempts because the must-include demanded "no
            // other character present takes either part" and every real party has bystanders.
            if (storylet.ExclusivePair is true)
            {
                AddDistinct(mustInclude, ExclusivePairClause(request, role, roles));
                AddDistinct(mustNot, ExclusivePairProhibition);
            }

            // B13 ROOT CAUSE (2026-11-26, session f04216cc): THE OTHER MAN WAS ONLY NAMED WHEN THERE WERE TWO SUITORS. In a
            // one-other session `fling.approach` asked for "a man she has never had and makes the first move" with no name in
            // it, and the writer sent her to a background guest (Dana) instead of the bound man - then kept the facts pointing
            // at Dean, so the page and the state disagreed and a same-sex boundary was crossed on the way.
            // The pairing clause below is not a fix for that beat: it is the contract telling every beat of this kind WHO the
            // other man is, that he is the one she wants, and that anyone else in the room is not a party to it. That is the
            // level the defect lives at, and it is why no repair instruction is needed to prevent it.
            if (storylet.ExclusivePair is not true
                && DramaRoles.OtherBindings(request.Bindings).Count > 0
                && !storylet.Tags.Contains(HumiliationTag, StringComparer.Ordinal)
                && BeatIsAboutTheOtherMan(request.Storylet))
            {
                AddDistinct(mustInclude, TheOtherManIsTheTargetClause(request));
                AddDistinct(mustNot, OtherManImpersonationProhibition);
            }

            // GROUP SCENES: the participant's own clauses. `group` is null for every ordinary beat, so no existing
            // contract changes.
            if (group is { } scene && scene.ParticipantAgentIds.Contains(agentId, StringComparer.Ordinal))
            {
                AddDistinct(mustInclude, scene.GroupClause);
                foreach (var pairClause in scene.PairClauses)
                {
                    AddDistinct(mustInclude, pairClause);
                }
            }

            // COHESION STAGE 1, defect 2 (2026-11-22): the humiliation family's receiver must be bound in WORDS, not only
            // in the fact. The measured beat recorded humiliation(a=Becky, b=Ken) while the prose staged Becky in bed
            // with Ken and made DEAN wait outside — the humiliation landed on the other man because the contract never
            // said which of the two men it belongs to. Every content:humiliate beat therefore carries the speaker, the
            // receiver and the other man's non-acting presence, plus the prohibition that names the swap. It is keyed by
            // TAG, so a future humiliate.* storylet cannot ship without it.
            if (storylet.Tags.Contains(HumiliationTag, StringComparer.Ordinal))
            {
                AddDistinct(mustInclude, HumiliationBindingClause(request));
                AddDistinct(mustNot, HumiliationBindingProhibition(request));
            }

            // MULTIPLE OTHER MEN (2026-11-23): with two or more other men in the cast, "the other man" is ambiguous on the
            // page. Every position of a beat that binds a pool role states WHICH suitor the beat is about, and carries the
            // prohibition that keeps one man's part from being handed to the other. Single-other scenarios are untouched
            // (OtherManNames is null or one there), so no existing contract changes.
            if (request.OtherManNames is { Count: >= 2 }
                && DramaRoles.OtherBindings(request.Bindings).Count > 0)
            {
                AddDistinct(mustInclude, OtherManBindingClause(request));
                AddDistinct(mustNot, OtherManBindingProhibition);
            }

            // The scene loop (2026-11-20): an escalation beat inside an OPEN scene is told, in the contract the writer
            // must satisfy, that this beat is more of the encounter. Without it the measured default night cut back to
            // the party after every landed rung: the brief was advisory and the storylet's own contract named only the
            // single act, so the writer had no instruction that the act was already underway. The clause travels on
            // must-include only for the LANDED branch (a refused crossing must not be told to continue the act it
            // refused) and only for the ladder/finish families, where "the encounter" is unambiguous.
            if (landedHere
                && !AnyCheckRefused(request)
                && request.Brief is { SceneOpen: true }
                && (storylet.Tags.Contains("ladder", StringComparer.Ordinal)
                    || storylet.Tags.Contains("finish", StringComparer.Ordinal)))
            {
                AddDistinct(mustInclude, ContinueEncounterClause);
            }

            // ARCHITECTURE-V2 section 16.1 rule 3: the beat's declared movement is an EVENT OF THE BEAT. A position the
            // plan brings into the scene says so in its contract, so the writer stages the walk-in instead of cutting to
            // the character already in the room (the live 3d22aa48 shape: the husband stayed in the hallway for eleven
            // beats because no beat could stage him arriving).
            //
            // A beat that RELOCATES the pair (a declared 'relocation', added 2026-11-19) gets the stronger clause: the
            // place is named and the leaving is part of the beat. That is the difference between "he comes to her" in a
            // room they were both already in and "she takes his hand and leads him out": the second is a walk the reader
            // must see, and the measured nymphomaniac night stayed in the living room for 18 of 25 beats because no
            // clause ever asked them to go anywhere.
            var arrived = request.ArrivedAgentIds is not null
                && request.ArrivedAgentIds.Contains(agentId, StringComparer.Ordinal);
            // B2 (2026-11-28): an act whose own must-include says the character STAYS cannot also be told to stage their
            // arrival - the two clauses contradicted each other in one contract ("show him not moving while the room moves
            // around him" beside "Ken arrives in this scene during the beat"), and the writer obeyed the arrival.
            var staysPut = SaysStaysPut(storylet.Contract);
            if (arrived && !staysPut && storylet.Relocation is not null && request.RelocationApplied)
            {
                AddDistinct(mustInclude, RelocationClause(NameOf(request, role.Name), request.SceneLocationLabel));
            }
            else if (arrived && !staysPut)
            {
                AddDistinct(
                    mustInclude,
                    ArrivalClause(
                        NameOf(request, role.Name),
                        request.AlreadyInTheHouseAgentIds is not null
                        && request.AlreadyInTheHouseAgentIds.Contains(agentId, StringComparer.Ordinal)));
            }

            var covertActions = new List<string>();
            foreach (var action in storylet.Contract.CovertActions)
            {
                if (request.Bindings.TryGetValue(action.ActorRole, out var actor)
                    && string.Equals(actor, agentId, StringComparison.Ordinal))
                {
                    covertActions.Add(action.Id);
                }
            }

            var noticed = new List<string>();
            foreach (var resolution in request.Noticing)
            {
                if (resolution.Noticed
                    && string.Equals(resolution.ObserverAgentId, agentId, StringComparison.Ordinal)
                    && !noticed.Contains(resolution.ActionId, StringComparer.Ordinal))
                {
                    noticed.Add(resolution.ActionId);
                }
            }

            // BOUNDARY-PROSE (2026-11-22): a hard boundary rule's PROSE half. The rule set is the plan's applicable set,
            // and the concrete clause lives in the payload, so every rendering position is told the prohibition in the
            // same words the verifier's lexicon enforces. The clauses are their own list (not MustNot entries): the
            // must-not lexical check treats a clause as present only when EVERY content word appears, and a long boundary
            // sentence would become a coincidental word-mirror. Deduplicated in rule-id order, so the shipped no-same-sex
            // rule and the gay deal-breaker (same prohibition) state it once.
            var boundaryClauses = new List<string>();
            if (request.BoundaryRules is { Count: > 0 } boundaryPayloads)
            {
                foreach (var boundaryId in request.BoundaryRuleIds)
                {
                    foreach (var boundary in boundaryPayloads)
                    {
                        if (!string.Equals(boundary.Id, boundaryId, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var boundaryClause = boundary.Payload.Clause;
                        if (!string.IsNullOrWhiteSpace(boundaryClause))
                        {
                            AddDistinct(boundaryClauses, boundaryClause);
                        }

                        break;
                    }
                }
            }

            // GROUP SCENES: the journaled participant list and the per-participant boundary lines belong to the
            // participants' contracts. A non-participant witness gets null on all three, which is the truth about his
            // beat: he is not in the room and the group's limits are not his to satisfy.
            var inGroup = group is { } g && g.ParticipantAgentIds.Contains(agentId, StringComparer.Ordinal);

            // D-063 (2026-11-26): THE MODE AND THE DISPOSITION. A claim beat is where she decides what to do about her husband,
            // and the measured night recorded only `decided{answer: agreed}` - the choice itself was never a value, so the prose
            // could not be held to one. The plan now states the mode she should reach and the one line her own numbers imply,
            // so the writer stops making an appetite wife hesitate for permission and stops giving a loyal wife a decision she
            // has not made.
            if (string.Equals(request.Storylet.Id, "om.claim", StringComparison.Ordinal)
                || string.Equals(request.Storylet.Id, "wife.test-him", StringComparison.Ordinal))
            {
                if (!string.IsNullOrWhiteSpace(request.ClaimDisposition))
                {
                    AddDistinct(mustInclude, request.ClaimDisposition);
                }

                if (!string.IsNullOrWhiteSpace(request.ClaimPlannedMode))
                {
                    AddDistinct(mustInclude, ClaimModeClause(request.ClaimPlannedMode));
                }
            }

            // B5 REGISTER (2026-11-28, session 4b579265): the om family's moves are spoken, and HOW he speaks them is a state
            // reading, not a writer choice. The clause lands on the position of the man doing the asking, resolved from his own
            // assertiveness and self-regard.
            if (RegisterClause.Applies(request.Storylet.Id)
                && request.Bindings.TryGetValue(DramaRoles.Other, out var speakerId)
                && string.Equals(speakerId, agentId, StringComparison.Ordinal))
            {
                var register = RegisterClause.Of(
                    request.Agents is not null && request.Agents.TryGetValue(agentId, out var speaker) ? speaker : null);
                if (register is not null)
                {
                    AddDistinct(mustInclude, register);

                    // D-070 (2026-11-26): the register and the act's own clause disagreed in so many words - the act said "He asks
                    // ONE question... names no act" and the register said "no question mark where a statement belongs", so the
                    // writer obeyed the register and produced a statement naming the act (Pass 4, beat 4). The precedence is
                    // stated in the same block, once, so a writer reading the two clauses in sequence is told which one governs.
                    AddDistinct(
                        mustInclude,
                        "Where this beat's own clause says what he must say or do - ask one question, name no act, say it plainly - "
                        + "THAT clause wins. The register above describes the tone of it, never whether it happens.");
                }
            }

            var contract = new BeatContract(
                agentId,
                mustInclude,
                mustNot,
                storylet.Contract.StopCondition,
                request.TempoId,
                request.Rung,
                request.Tempo.WordTarget,
                covertActions,
                noticed,
                request.BoundaryRuleIds,
                resolvedOutcomes,
                boundaryClauses,
                inGroup ? group!.ParticipantAgentIds : null,
                inGroup ? group!.PairClauses : null,
                inGroup ? group!.ParticipantBoundaries : null);

            positions.Add(new PositionPlan(agentId, control, contract));
        }

        return new ContractSet(positions);
    }

    /// <summary>
    /// The private-interiority word budget for one rendering position. A position render writes only its covert actions
    /// and its own interiority; the public moment belongs to the shared scene. The tempo <see cref="BeatContract.WordTarget"/>
    /// (200-400 words for <c>tempo.steady</c>) is the SCENE's band, and telling the position to reach it with private text
    /// is what produced long, word-filling interiority. At most two sentences of want, fear or decision is the target;
    /// this is its enforceable, approximate word form. The maximum is checked by the deterministic verifier and the
    /// minimum is advisory only (a character with nothing to say is never failed for writing less).
    /// </summary>
    public static readonly WordRange PrivateWordTarget = new(20, 80);

    /// <summary>
    /// The deterministic contract text a render prompt carries and the <c>DramaContractIssued</c> event records. One
    /// line per clause group, in a fixed order, so two runs of the same plan produce identical text.
    /// <paramref name="includeWordTarget"/> is false for a position prompt: the position writes private interiority, not
    /// the beat's public prose, so the tempo word band would demand exactly the padding the private target forbids.
    /// </summary>
    public static string Render(BeatContract contract, bool includeWordTarget = true)
    {
        ArgumentNullException.ThrowIfNull(contract);

        // Written in words the model can act on. This used to open with a raw agent GUID and render the tempo, the heat
        // ceiling and the boundary rules as internal identifiers ("position 4a3e… | tempo tempo.steady | intensity
        // ceiling 3 | boundaries boundary.no-same-sex"), which carry no instruction. A section of opaque tokens teaches
        // a model to skim the very constraints it is supposed to obey.
        var text = new StringBuilder();
        if (includeWordTarget)
        {
            text.Append("Words: ").Append(contract.WordTarget.Min).Append('-').Append(contract.WordTarget.Max)
                .Append("; ").Append(contract.WordTarget.Min).Append(" is a floor, not a preference.")
                .AppendLine();
        }

        text.Append("Pace: ").Append(Readable(contract.TempoId, "tempo."))
            .Append("; do not jump forward in time inside this moment.")
            .AppendLine();

        // The resolved decision, before the clauses that express it. Without this line the only trace of a failure was
        // the vague branch phrase ("the attempt lands on nobody") sitting beside the template's success action (A5-03).
        AppendResolvedOutcomes(text, contract.ResolvedOutcomes);
        AppendClauses(text, "Must include", contract.MustInclude);
        AppendClauses(text, "Must not", contract.MustNot);

        // GROUP SCENES: whose limit each rule is. The lines are prohibitions attributed by person; the verifier's
        // lexicon (the "Boundaries" block below) is still the enforcement, so this block can never widen what is allowed.
        if (contract.ParticipantBoundaries is { Count: > 0 } participantBoundaries)
        {
            AppendClauses(text, "Each person's limits", participantBoundaries);
        }

        text.Append("Stop when: ").Append(contract.StopCondition).AppendLine();
        AppendClauses(text, "Cover or imply", [.. contract.CovertActionIds.Select(id => Readable(id, "action."))]);
        AppendClauses(text, "You noticed", [.. contract.NoticedActionIds.Select(id => Readable(id, "action."))]);

        // BOUNDARY-PROSE (2026-11-22): state the prohibition in concrete words. The readable rule ids ("no same-sex")
        // name a category, not an act, and a writer cannot act on a category. The payload's clause is the one source of
        // truth; the readable ids remain the fallback for a rule that has no clause yet.
        if (contract.BoundaryClauses is { Count: > 0 } boundaryClauses)
        {
            AppendClauses(text, "Boundaries you may not cross", boundaryClauses);
        }
        else
        {
            AppendClauses(text, "Boundaries you may not cross", [.. contract.BoundaryRuleIds.Select(id => Readable(id, "boundary."))]);
        }

        return text.ToString();
    }

    /// <summary>
    /// The word allowance the shared scene's maximum carries for the reader close, which is rendered after the scene and
    /// to which the tempo band does not otherwise apply.
    /// <para>
    /// DESIGN GAP: ARCHITECTURE-V2 section 13 names a deterministic word band but states no formula for the scene, and
    /// DATA-MODEL defines no close word target at all. The formula implemented here is a proposal:
    /// <c>min = sum of the rendering positions' wordTarget.min</c>,
    /// <c>max = sum of the rendering positions' wordTarget.max + this allowance</c>.
    /// The scene is the beat's one public prose and carries every rendering position's part of the beat plus the close,
    /// so a single position's band cannot describe it. The 80-word allowance stands in for the undefined close target
    /// (one generous reader paragraph) and is deliberately small enough that a single-position 600-word scene is still
    /// over the band at a 20% tolerance. If the design later declares a close target, this constant should be replaced by
    /// it rather than tuned here.
    /// </para>
    /// </summary>
    public const int SceneCloseAllowanceWords = 80;

    /// <summary>
    /// The shared scene's word target: the sum of the positions the scene renders, plus
    /// <see cref="SceneCloseAllowanceWords"/>. See the design-gap note on that constant.
    /// </summary>
    public static WordRange SceneWordTarget(IReadOnlyList<PositionPlan> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);
        if (positions.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "A scene word target needs at least one rendering position; the scene renders the beat's positions.");
        }

        long min = 0;
        long max = SceneCloseAllowanceWords;
        foreach (var position in positions)
        {
            if (position.Contract.WordTarget.Min < 0 || position.Contract.WordTarget.Max < position.Contract.WordTarget.Min)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Position '{position.AgentId}' has an invalid word target "
                    + $"{position.Contract.WordTarget.Min}-{position.Contract.WordTarget.Max}; a scene word target cannot "
                    + "be derived from it.");
            }

            min += position.Contract.WordTarget.Min;
            max += position.Contract.WordTarget.Max;
        }

        return new WordRange(CheckedWords(min, "minimum"), CheckedWords(max, "maximum"));
    }

    /// <summary>
    /// The word band the deterministic verifier enforces for the shared scene, and the band the scene prompt states.
    /// The tolerance is the verifier policy's <c>WordBandTolerancePercent</c>; applying it here is what makes the
    /// prompt's "Words: a-b" line and the verifier's rejected band the SAME band (the live failure stated 200-400 in
    /// the prompt while the verifier rejected 662 against 170-460).
    /// </summary>
    public static WordRange SceneWordBand(IReadOnlyList<PositionPlan> positions, int tolerancePercent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tolerancePercent);
        var target = SceneWordTarget(positions);
        var min = (int)(target.Min * (100m - tolerancePercent) / 100m);
        var max = (int)(target.Max * (100m + tolerancePercent) / 100m);
        return new WordRange(min, max);
    }

    private static int CheckedWords(long value, string end)
    {
        if (value > int.MaxValue)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The scene word target's {end} overflows an int ({value}); the positions' word targets are implausible.");
        }

        return (int)value;
    }

    /// <summary>
    /// The resolved-outcome lines alone: the scene and the reader close both carry the plan's decision. A close written
    /// without it reinforces whichever branch the prose happened to show, which is how a falls-flat step's closing
    /// paragraph used to read as a success (A5-03).
    /// </summary>
    public static string RenderOutcomes(IReadOnlyList<ContractOutcome>? outcomes)
    {
        var text = new StringBuilder();
        AppendResolvedOutcomes(text, outcomes);
        return text.ToString().TrimEnd();
    }

    private static void AppendResolvedOutcomes(StringBuilder text, IReadOnlyList<ContractOutcome>? outcomes)
    {
        if (outcomes is null || outcomes.Count == 0)
        {
            return;
        }

        foreach (var outcome in outcomes)
        {
            text.Append("Resolved outcome: check '").Append(outcome.CheckId).Append("' took branch '")
                .Append(outcome.OutcomeId).Append('\'');
            if (outcome.AlternativeOutcomeId is { } alternative)
            {
                text.Append(" (not '").Append(alternative).Append("')");
            }

            text.AppendLine(".");
            text.Append(DecisionLine(outcome));
            text.AppendLine();

            // The class-specific instruction that makes the decision playable: who notices what, who tells whom, where
            // the line is crossed or refused. It is additive to the two lines above (A5-03 keeps the decision stated);
            // it is not part of MustInclude because its terms describe the act rather than quote the scene.
            if (outcome.PlayableClauses is not null)
            {
                AppendClauses(text, "Resolved branch must show", outcome.PlayableClauses);
            }
        }
    }

    /// <summary>
    /// The decision line the scene, the close and the verifier's contract share. Only an ATTEMPT class (Crossing,
    /// Disclosure, Commitment) renders as an attempt: its landing branch is the attempt succeeding and its non-landing
    /// branch the attempt failing. A Perception branch renders the perceiver's noticing (or its absence, which is the
    /// concealment holding), and a Presence branch renders the character's presence - neither is an attempt, and telling
    /// the writer to render "the attempt failing" for them is what rejected the correct live concealment scene.
    /// </summary>
    private static string DecisionLine(ContractOutcome outcome)
        => outcome.Class switch
        {
            OutcomeClass.Perception => outcome.Lands
                ? "This branch lands: the perceiver notices what the branch fact names, and the scene shows the noticing."
                : "This branch does NOT land: the perceiver does not notice and the moment passes unremarked; never "
                  + "render the perceiver noticing it.",
            OutcomeClass.Presence => outcome.Lands
                ? "This branch lands: the character is present in the moment the branch establishes."
                : "This branch does NOT land: the character is not present, the move does not happen, and the scene "
                  + "shows who is absent.",
            _ => outcome.Lands
                ? "This branch lands: render the attempt succeeding."
                : "This branch does NOT land: render the attempt failing and show what the moment becomes instead, "
                  + "never the attempt succeeding.",
        };

    /// <summary>
    /// The playable clause(s) for the resolved branch of one check, and the branch fact types they were derived from.
    /// The actor/perceiver is named from the branch's own facts first, then the actor's spouse (the marriage is the
    /// relation a withdrawal is hidden from), then the storylet's other principal (the counterpart). Nothing is
    /// invented: the check's subject is named as the perceiver only when the beat's action is itself a perception or
    /// when the branch landed and the fact names her.
    /// <para>
    /// The class clause is COMPOSED with the beat's authored action, never issued in place of it (live
    /// <c>wife.keep-distance</c>: the contract carried only "the noticing does not happen" and the writer staged a
    /// charged moment because there was no behaviour to play). An ATTEMPT class's non-landing branch qualifies the
    /// action ("tries ... and is refused") instead of asserting it, which is what keeps the A5-03 fix intact.
    /// </para>
    /// <para>
    /// Only an ATTEMPT class (Crossing, Disclosure, Commitment) is an attempt, and only its non-landing branch opens
    /// with the explicit "the attempt IS made and it does not land" instruction: the branch's own clause ("the attempt
    /// lands on nobody") reads as absence, and the writer satisfied it by writing no attempt at all - the live
    /// DRAMA-VER-001 step had the character draw a breath to speak and then simply leave. Perception and Presence are
    /// decided states, not attempts (see <see cref="BranchWording"/>): a Perception branch says who notices, or that
    /// nobody does and the concealment holds (live DRAMA-VER-001 step
    /// <c>12b950c7-71e9-4ccd-ae77-dc666afee88d:step:2:1</c>), and a Presence branch says whether the character is
    /// present. "Attempt" wording therefore never appears in either class's clause. The success clause is embedded in
    /// the attempt instruction only when it is an action phrase (<see cref="IsActionPhrase"/>); a state or noun phrase
    /// uses the generic form, so the attempt clause is always grammatical.
    /// </para>
    /// </summary>
    private static BranchDecision DescribeBranch(
        ContractRequest request,
        ResolvedCheck check,
        StoryletCheck declared,
        StoryletOutcome branch,
        StoryletOutcome successBranch,
        bool lands)
    {
        var subjectRole = declared.SubjectRole;
        var subject = NameOf(request, subjectRole);
        // The role whose action the beat stages. For the generated agenda shape it is the check subject; an authored
        // OBSERVER beat names a different role as the subject (the person who might notice), while the initiator still
        // performs the action. See ActorRole.
        var actorRole = ActorRole(request.Storylet.Payload, subjectRole);
        var actor = NameOf(request, actorRole);
        var facts = ReadBranchFacts(branch);
        var successFacts = ReadBranchFacts(successBranch);
        var factTypes = new HashSet<string>(facts.Select(fact => fact.FactType), StringComparer.Ordinal);
        var otherRole = PartnerRole(request.Storylet.Payload, subjectRole, facts);
        var other = otherRole is null ? null : NameOf(request, otherRole);
        // The action the beat authors: the storylet's own first clause, else the success branch's. It is separate from
        // the attempt wording because a non-landing attempt may name a state rather than an action.
        var action = BeatAction(request.Storylet.Payload, successBranch);
        var attemptAction = ActionClause(successBranch, request.Storylet.Payload);
        var clauses = new List<string>(2);

        if (!lands && BranchWording.IsAttemptClass(check.Class))
        {
            // The headline every non-landing ATTEMPT branch carries: it names who attempts and what the attempt is, so
            // "the attempt lands on nobody" can no longer be satisfied by omitting the attempt.
            clauses.Add($"The attempt IS made and it does not land: {AttemptInstruction(subject, attemptAction)}");
        }

        switch (check.Class)
        {
            case OutcomeClass.Perception:
            {
                // A Perception branch decides the perceiver's noticing, not an attempt. The perceiver comes from the
                // branch facts (`noticed{a, b}`: a perceives; `hides-knows{a, b}`: a hides and b is kept unaware), else
                // from the observed actor, else from the actor's spouse or the counterpart. The authored observer shape
                // makes the check subject the perceiver outright (the subject is NOT the actor); the generated agenda
                // shape names the actor as the subject and leaves the noticing to someone else.
                var perceiverRole = PerceiverRole(request, subjectRole, actorRole, facts, successFacts, lands, action);
                var perceiver = perceiverRole is null ? subject : NameOf(request, perceiverRole);
                var subjectIsPerceiver = perceiverRole is null
                    || string.Equals(perceiverRole, subjectRole, StringComparison.Ordinal);
                // When the subject is the perceiver and the actor is someone else, the thing observed is the actor; a
                // watching beat observes its counterpart, and a concealment observes the subject.
                var observed = subjectIsPerceiver
                    ? (Same(subjectRole, actorRole) ? other : actor)
                    : subject;
                var concealment = HasFact(facts, "hides-knows") || HasFact(successFacts, "hides-knows");

                if (!lands)
                {
                    // Non-landing Perception: the perceiver does NOT notice. When the subject is the one being observed
                    // (a concealment) the concealment holds; when the subject IS the perceiver (a watchful beat) the
                    // moment simply goes unremarked. Never "the attempt goes nowhere": that told the writer the
                    // opposite of what the dice decided, and the verifier then rejected the correct scene. The
                    // clause COMPOSES the actor's behaviour with the non-event, so neither half can be dropped.
                    string nonNoticing;
                    if (subjectIsPerceiver)
                    {
                        nonNoticing = observed is null
                            ? $"{subject} does not notice; the moment passes unremarked and nothing about it registers."
                            : $"{subject} does not notice anything about {observed}; the moment passes unremarked.";
                    }
                    else if (concealment)
                    {
                        nonNoticing =
                            $"{perceiver} does not notice what {subject} is hiding; the concealment holds and the moment "
                            + "passes unremarked.";
                    }
                    else
                    {
                        nonNoticing =
                            $"{perceiver} does not notice; the moment passes unremarked and nothing about {subject} "
                            + "registers.";
                    }

                    clauses.Add(ComposeAction(actor, action, nonNoticing));
                    break;
                }

                var knowledge = KnowledgeClause(facts, perceiver, observed);
                if (knowledge is not null)
                {
                    clauses.Add(ComposeAction(actor, action, knowledge));
                }
                else
                {
                    // No knowledge fact the beat supports: the perceiver is named from the branch and the clause states
                    // what the storylet's action implies. It never invents a second character the beat does not name.
                    clauses.Add($"{perceiver} notices what the beat establishes: {ActionOrBeatAction(action)}.");
                }

                break;
            }

            case OutcomeClass.Disclosure:
                if (lands)
                {
                    var verb = DisclosureVerb(facts, subjectRole);
                    if (verb is not null && other is not null)
                    {
                        clauses.Add($"{subject} {verb} {other}; the disclosure is actually made to {other} and heard.");
                    }
                    else if (other is not null)
                    {
                        clauses.Add(
                            $"{subject} makes the disclosure to {other}; the words are actually spoken and {other} hears them.");
                    }
                    else
                    {
                        clauses.Add($"{subject} makes the disclosure the beat's action implies: {ActionOrBeatAction(action)}.");
                    }
                }
                else if (other is not null)
                {
                    clauses.Add(
                        $"{subject} tries to tell {other} and is refused: the words do not come, or {other} turns them "
                        + "aside. The moment ends with the attempt made and nothing said.");
                }
                else
                {
                    clauses.Add(
                        $"{subject} tries to make the disclosure the beat's action implies and is refused: the words do "
                        + "not come. The moment ends with the attempt made and nothing said.");
                }

                break;

            case OutcomeClass.Crossing:
                if (lands)
                {
                    clauses.Add(other is not null
                        ? $"{subject} crosses the line with {other}: the physical step the branch names is shown on the "
                          + "page, and the beat's boundary rules still hold."
                        : $"{subject} crosses the line the beat names; the crossing is shown on the page, and the beat's "
                          + "boundary rules still hold.");
                }
                else
                {
                    // A crossing that did not land is a line that was not crossed, and the branch's own authored
                    // must-include names WHY: the other party refused the advance, or the actor's own resolve held
                    // (the temptation shape, wife.keep-distance: she chooses to keep her distance). The generic clause
                    // therefore states only the outcome and never asserts a refusal the beat did not author.
                    clauses.Add(other is not null
                        ? $"{subject} does not cross the line with {other}: the step is not taken, and the line holds."
                        : $"{subject} does not cross the line the beat names: the step is not taken, and the line holds.");
                }

                break;

            case OutcomeClass.Commitment:
                if (lands)
                {
                    clauses.Add(other is not null
                        ? $"{subject} commits to {other}: the agreement is actually made and the scene shows {subject} "
                          + "choosing it."
                        : $"{subject} commits: the agreement is actually made and the scene shows the choice.");
                }
                else
                {
                    clauses.Add(other is not null
                        ? $"{subject} tries to commit to {other} and is refused: the agreement is withheld, and the "
                          + "scene shows the attempt made."
                        : $"{subject} tries to commit and is refused: the agreement is withheld, and the scene shows the "
                          + "attempt made.");
                }

                break;

            case OutcomeClass.Presence:
                // A Presence branch decides whether the character is present or moved; it is not an attempt, so a
                // non-landing branch says the character is absent and the move does not happen. "Tries to make the move
                // and does not: the step is attempted and it fails" falsely implied the character acted and failed,
                // when the engine simply decided they are not in this moment.
                clauses.Add(lands
                    ? $"{subject} is present in the moment the beat establishes: the arrival, departure or move happens "
                      + "on the page."
                    : $"{subject} is not present in the moment the beat establishes: the move does not happen and the scene "
                      + "shows who is absent.");
                break;

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"check '{check.CheckId}' has unknown outcome class '{check.Class}'.");
        }

        var all = new List<string>(branch.Contract.MustInclude.Count + clauses.Count);
        all.AddRange(branch.Contract.MustInclude);
        all.AddRange(clauses);

        // The action half of the composed contract. An attempt that fell flat issues its QUALIFIED form (the headline
        // "tries ... and is refused"), never the raw success action, which is the contradiction A5-03 removed. A branch
        // that did not land and whose decided outcome NEGATES the action - a Presence branch (the character is absent,
        // the move does not happen) or a Perception branch (the perceiver does NOT notice) - must not carry the raw
        // action at all: "The husband notices something that does not fit and begins to watch" beside "the noticing does
        // not happen" is a contract NO prose can satisfy, and it killed the 2026-11-19 session at step 7 with two
        // mutually exclusive must-include misses on the same branch. The decision and the actor's behaviour travel as
        // resolved-outcome clauses instead (they are render instructions, not verifier-checked requirements); every
        // branch that does not negate its action carries the authored action unchanged.
        string? contractAction;
        if (!lands && BranchWording.IsAttemptClass(check.Class))
        {
            contractAction = clauses[0];
        }
        else if (!lands && check.Class is OutcomeClass.Presence or OutcomeClass.Perception)
        {
            contractAction = null;
        }
        else
        {
            contractAction = action;
        }

        return new BranchDecision(all, clauses, factTypes, contractAction);
    }

    /// <summary>
    /// The Perception perceiver's role: who the noticing (or its absence) belongs to.
    /// <para>
    /// The perception facts are actor-first (<c>noticed{a, b}</c>: a perceives b; likewise <c>discovered</c>,
    /// <c>suspected</c>, <c>evidence-found</c>, <c>near-discovery</c>). <c>hides-knows{a, b}</c> is the mirror: a knows
    /// and hides it, b is kept unaware, so b is who might notice. The taken branch is read first, then the branch the
    /// beat was trying to reach, because a non-landing branch often records only the refusal (advance-refused) while
    /// the success branch names the perception.
    /// </para>
    /// <para>
    /// The check subject is NOT automatically the perceiver. Two generated shapes exist:
    /// <list type="bullet">
    /// <item>The ordinary agenda shape names the initiator as the subject and as the first argument of the success
    /// branch's <c>noticed</c> fact. For a beat whose action is a BEHAVIOUR (a withdrawal, a social move) the subject is
    /// the ACTOR and the person who might notice is someone else: the actor's spouse when the session records one (the
    /// person the withdrawal is hidden from), else the storylet's other principal (the counterpart).</item>
    /// <item>The authored OBSERVER shape names a different role as the subject: the subject IS the perceiver and the
    /// initiator performs the action. That role is the answer on BOTH branches, so the two outcomes cannot name
    /// different perceivers.</item>
    /// </list>
    /// A beat whose action is itself a perception ("Watch the room...", "Keep half an eye on her...") keeps the
    /// subject: there the subject genuinely is the perceiver, and a non-landing branch means she saw nothing.
    /// </para>
    /// </summary>
    private static string? PerceiverRole(
        ContractRequest request,
        string subjectRole,
        string actorRole,
        IReadOnlyList<BranchFact> takenFacts,
        IReadOnlyList<BranchFact> successFacts,
        bool lands,
        string? action)
    {
        var takenPerceiver = FactPerceiver(takenFacts);
        var successPerceiver = FactPerceiver(successFacts);
        var storylet = request.Storylet.Payload;
        var counterpart = PartnerRole(storylet, subjectRole, takenFacts);
        if (counterpart is null)
        {
            counterpart = PartnerRole(storylet, subjectRole, successFacts);
        }

        if (lands)
        {
            // The check landed: the fact names who actually noticed, and that may legitimately be the subject.
            if (successPerceiver is not null)
            {
                return successPerceiver;
            }

            if (takenPerceiver is not null)
            {
                return takenPerceiver;
            }

            if (counterpart is not null)
            {
                return counterpart;
            }

            return subjectRole;
        }

        if (takenPerceiver is not null && !Same(takenPerceiver, subjectRole))
        {
            return takenPerceiver;
        }

        if (successPerceiver is not null && !Same(successPerceiver, subjectRole))
        {
            return successPerceiver;
        }

        // The authored observer shape: the subject is a role distinct from the actor, so the subject is the declared
        // perceiver and the non-noticing belongs to the subject on this branch too. This is checked before the
        // behaviour/spouse fallback, which only answers when the subject IS the actor being observed.
        if (!Same(subjectRole, actorRole))
        {
            return subjectRole;
        }

        // The only named perceiver is the check subject. For a watching beat that is the answer; for a behavioural
        // beat it is the actor, and the non-noticing belongs to someone else.
        if (IsPerceptionAction(action))
        {
            return subjectRole;
        }

        var spouse = SpouseRole(request, subjectRole);
        if (spouse is not null && !Same(spouse, subjectRole))
        {
            return spouse;
        }

        if (counterpart is not null)
        {
            return counterpart;
        }

        return subjectRole;
    }

    /// <summary>The first perceiver the branch's facts name, or null. Mirrors <see cref="PerceiverFactTypes"/>.</summary>
    private static string? FactPerceiver(IReadOnlyList<BranchFact> facts)
    {
        foreach (var fact in facts)
        {
            if (PerceiverFactTypes.Contains(fact.FactType) && fact.Subject is not null)
            {
                return fact.Subject;
            }

            if (string.Equals(fact.FactType, "hides-knows", StringComparison.Ordinal) && fact.Other is not null)
            {
                return fact.Other;
            }
        }

        return null;
    }

    /// <summary>
    /// The role whose action the beat stages: the storylet's initiator when it names one of the storylet's roles, else
    /// the check subject. Usually they are the same and nothing changes. The authored observer shape makes them differ:
    /// the initiator performs the action and the check subject is the observer who might notice it. Reading the action's
    /// owner from the initiator is what keeps the composed clause from attributing the actor's behaviour to the observer.
    /// </summary>
    private static string ActorRole(Storylet storylet, string subjectRole)
    {
        var initiator = storylet.Initiator?.Role;
        if (string.IsNullOrWhiteSpace(initiator))
        {
            return subjectRole;
        }

        foreach (var role in storylet.Roles)
        {
            if (string.Equals(role.Name, initiator, StringComparison.Ordinal))
            {
                return initiator;
            }
        }

        return subjectRole;
    }

    /// <summary>
    /// The role of <paramref name="role"/>'s spouse, from the session's couples. Returns the spouse's agent id when that
    /// agent has no role in this storylet (a behavioural perception beat whose subject is the actor: the husband is a
    /// cast member of the marriage but not a rendering role of the beat), but only when the caller supplied a display
    /// name for him; with no name the caller falls back to the counterpart rather than putting a GUID in the prose. Null
    /// when the session records no spouse for the actor.
    /// </summary>
    private static string? SpouseRole(ContractRequest request, string role)
    {
        if (request.Spouses is null || request.Spouses.Count == 0)
        {
            return null;
        }

        if (!request.Bindings.TryGetValue(role, out var agentId)
            || !request.Spouses.TryGetValue(agentId, out var spouseAgentId)
            || string.IsNullOrWhiteSpace(spouseAgentId))
        {
            return null;
        }

        foreach (var binding in request.Bindings)
        {
            if (string.Equals(binding.Value, spouseAgentId, StringComparison.Ordinal))
            {
                return binding.Key;
            }
        }

        // The spouse is a cast member but not a role of this storylet (the live wife.keep-distance: the husband is not
        // one of the beat's rendering roles). Name the agent id only when the caller supplied its display name; an id
        // in the prose would be worse than falling back to the counterpart.
        if (request.AgentDisplayNames is not null
            && request.AgentDisplayNames.TryGetValue(spouseAgentId, out var displayName)
            && !string.IsNullOrWhiteSpace(displayName))
        {
            return spouseAgentId;
        }

        return null;
    }

    private static bool Same(string left, string right)
        => string.Equals(left, right, StringComparison.Ordinal);

    /// <summary>
    /// Whether the authored action is itself an act of perceiving (watching, noticing, looking). That is the line
    /// between a Perception check whose subject really is the perceiver and one whose subject is the actor being
    /// observed. Deliberately a small, deterministic verb list: the alternative is a parser, and guessing wrong in the
    /// other direction (treating a watcher as an actor) would name a character the beat never puts in the scene.
    /// </summary>
    private static bool IsPerceptionAction(string? action)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return false;
        }

        var words = action.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 0 && PerceptionActionVerbs.Contains(WordOf(words[0])))
        {
            return true;
        }

        // "Keep half an eye on her..." / "keep an eye on him" is a looking action whose first word is not a perception
        // verb, while "keep her distance" / "keep the conversation easy" is not.
        return action.Contains("eye on", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The beat's authored action: the storylet's own first must-include clause, else the success branch's. The
    /// storylet's clause is preferred because it is the beat, while a branch's clause may name the outcome of the
    /// checked act ("The fantasy is raised") rather than the act itself.
    /// </summary>
    private static string? BeatAction(Storylet storylet, StoryletOutcome successBranch)
    {
        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                // Keep the authored clause verbatim (its full stop is part of the sentence the pack authors).
                return clause;
            }
        }

        foreach (var clause in successBranch.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause;
            }
        }

        return null;
    }

    /// <summary>
    /// The actor's behaviour composed with the class clause. The action is quoted in the imperative the pack authors
    /// ("Stay on the far side of the room...") after "What {subject} does:" rather than conjugated, so no grammar
    /// heuristic can garble a clause whose later verbs or objects it does not know. The composed clause is the
    /// Perception branch's BOTH HALVES: what the actor does and whose noticing did not happen.
    /// </summary>
    private static string ComposeAction(string subject, string? action, string outcome)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return outcome;
        }

        var text = action.Trim();
        if (text.EndsWith('.'))
        {
            text = text[..^1];
        }

        return $"What {subject} does: {text}. {outcome}";
    }

    /// <summary>A4.3: removes the leading hard-class marker from a clause before it is rendered to the writer.</summary>
    private static string StripHardClassMarker(string clause)
    {
        var trimmed = clause.TrimStart();
        if (!trimmed.StartsWith(MustNotDeviations.HardClassMarker, StringComparison.OrdinalIgnoreCase))
        {
            return clause;
        }

        return trimmed[MustNotDeviations.HardClassMarker.Length..].TrimStart();
    }

    /// <summary>
    /// D-123 (2026-11-28): the act's mechanics, composed as ONE clause so the writer reads it as a single instruction. The
    /// identity line names the act (its authored <c>betrayalWhat</c> when it has one, else its title), the mechanics say what
    /// hands/body/sound/response/pacing are, the bodies sentence points at the prompt's per-character block, and the stop line
    /// ends it. No body is ever named here - that is the block's job, per character.
    /// </summary>
    /// <summary>
    /// D-123 A1 (2026-11-28): the act''s identity, never empty. `betrayalWhat` is the authored one-word act when the storylet
    /// declares it; the acts do NOT (that was the empty "The act is ." the handoff caught), so the identity falls back to the
    /// act''s own first must-include - the sentence that describes the beat - and only then to its id. Tests that assert the
    /// clause contains its six mechanics cannot see an empty first sentence, which is why this is a chain with a guaranteed
    /// non-empty tail rather than a single lookup.
    /// </summary>
    private static string IdentityOf(Storylet storylet)
    {
        if (!string.IsNullOrWhiteSpace(storylet.BetrayalWhat))
        {
            return storylet.BetrayalWhat.Trim();
        }

        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause.Trim().TrimEnd('.').Trim();
            }
        }

        return "the act";
    }
    /// <summary>
    /// D-123 A1/C (2026-11-28): the composed physical clause for an act OR a finish. Identity line, the mechanics when the beat
    /// declares any, the bodies sentence ALWAYS, and a stop line - the mechanics' stopHint, else the beat's own "It ends ..."
    /// (a finish's ending), else its stopCondition. Mechanics are the optional half, never the gate.
    /// </summary>
    public static string PhysicalClause(Storylet storylet, StoryletMechanics? mechanics)
    {
        var parts = new List<string>();
        foreach (var (label, value) in new[]
                 {
                     ("hands", mechanics?.Hands),
                     ("bodies", mechanics?.Body),
                     ("sound", mechanics?.Sound),
                     ("her response", mechanics?.Response),
                     ("pacing", mechanics?.Pacing),
                 })
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parts.Add(label + ": " + value!.Trim());
            }
        }

        var clause = new StringBuilder();
        // A label, not a sentence: the acts' identity is their own description sentence, which often ends in a phrase like
        // "in plain words", so "The act is ... in plain words." read as broken English when printed end to end (D-123 A1).
        clause.Append("The act: ").Append(IdentityOf(storylet)).Append('.');
        if (parts.Count > 0)
        {
            clause.Append(" Its mechanics: ").Append(string.Join("; ", parts)).Append('.');
        }



        // D-123 C: the bodies sentence is ALWAYS present on a physical clause, mechanics or not.
        clause.Append(" Use the bodies as described in BODIES IN THIS SCENE - for each character present, as that block states "
            + "them - and do not invent a body that is not described there.");

        // D-122 operator refinement (2026-11-28): THE REGISTER COMES FROM THE CODE'S FAMILY, NOT THE CLAMPED RUNG. A 2e act clamped
        // to rung 2 still has to be written as explicit touching - rung 2's own text is what made night e3dd3480's clamped act read
        // tame. The ceiling is the code's number; the register is the family row; one input each.
        if (ActRegisters.RegisterOf(ActRungs.CodeOf(storylet)) is { } register)
        {
            clause.Append(" Write it at this register: ").Append(register).Append('.');
        }
        var stopLine = !string.IsNullOrWhiteSpace(mechanics?.StopHint)
            ? mechanics!.StopHint!.Trim()
            : FinishStopLine(storylet) ?? storylet.Contract.StopCondition;
        if (!string.IsNullOrWhiteSpace(stopLine))
        {
            clause.Append(" Stop at: ").Append(stopLine.Trim().TrimEnd('.').Trim()).Append('.');
        }

        return clause.ToString();
    }

    /// <summary>The older name, kept for callers that have the mechanics in hand.</summary>
    public static string MechanicsClause(Storylet storylet, StoryletMechanics mechanics)
        => PhysicalClause(storylet, mechanics);

    /// <summary>
    /// A finish's own stop line: the clause that says where it ends ("It ends inside her ...", "It ends, and where ..."). It is the
    /// finish's authored ending, so it is read rather than replaced by a mechanics stopHint - which a finish does not have.
    /// </summary>
    private static string? FinishStopLine(Storylet storylet)
    {
        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (clause.TrimStart().StartsWith("It ends", StringComparison.OrdinalIgnoreCase))
            {
                return clause.Trim();
            }
        }

        return null;
    }

    /// <summary>
    /// D-123 C: a PHYSICAL beat - one that stages bodies doing something. The escalation acts and the finish family are the two
    /// families that do; agenda, world and theme framing beats do not and get no physical clause.
    /// </summary>
    public static bool IsPhysicalBeat(Storylet storylet)
        => storylet.Tags.Contains("ladder", StringComparer.Ordinal)
        || storylet.Tags.Contains("finish", StringComparer.Ordinal);

    /// <summary>
    /// 2026-12-02: the register variant an act row is (<c>act.kiss.hungry</c> → <c>hungry</c>), read from the row's own
    /// <c>act-register</c> effect rather than from its id — the fact is what a night reads, so the staging prefers the
    /// same source. Null for a base row and for every row that carries no register, which is every other family.
    /// </summary>
    private static string? RegisterKindOf(Storylet storylet)
    {
        foreach (var effect in storylet.Effects)
        {
            var match = Regex.Match(effect, "fact\\('act-register'[^)]*kind:\\s*'([a-z]+)'", RegexOptions.CultureInvariant);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        return null;
    }
    private static void AddDistinct(List<string> target, string clause)
    {
        if (string.IsNullOrWhiteSpace(clause))
        {
            return;
        }

        if (!target.Contains(clause, StringComparer.Ordinal))
        {
            target.Add(clause);
        }
    }

    /// <summary>
    /// The knowledge fact a Perception LANDING branch commits: the perceiver notices, or registers a concealment. The
    /// perceiver and the observed party are passed in (both were read from the branch facts, never assumed to be the
    /// check's subject), so the sentence never makes the hider the one who notices, and never pairs a character with
    /// themselves. Null when the beat has no observed party or the branch carries no knowledge fact.
    /// </summary>
    private static string? KnowledgeClause(IReadOnlyList<BranchFact> facts, string perceiver, string? observed)
    {
        if (observed is null)
        {
            return null;
        }

        foreach (var fact in facts)
        {
            if (Array.IndexOf(KnowledgeFactTypes, fact.FactType) < 0)
            {
                continue;
            }

            if (string.Equals(fact.FactType, "hides-knows", StringComparison.Ordinal))
            {
                // Landing = the perceiver registers the concealment: the branch fact names that the observed party knows
                // something and is hiding it.
                return $"{perceiver} notices that {observed} knows something and is hiding it; the concealment does not "
                    + $"hold and the scene shows {perceiver} registering it.";
            }

            return fact.FactType switch
            {
                "noticed" => $"{perceiver} notices something about {observed} — a sign that something is wrong or hidden "
                    + $"— and the scene shows {perceiver} registering it.",
                "suspected" => $"{perceiver} begins to suspect {observed}; the scene shows the suspicion forming, not merely "
                    + "being reported.",
                "discovered" => $"{perceiver} discovers what {observed} did; the scene shows the moment of discovery "
                    + "itself.",
                "evidence-found" => $"{perceiver} finds the evidence involving {observed}; the scene shows the find "
                    + "itself.",
                "near-discovery" => $"{perceiver} nearly discovers what {observed} is hiding; the scene shows the near "
                    + "miss.",
                _ => null,
            };
        }

        return null;
    }

    private static bool HasFact(IReadOnlyList<BranchFact> facts, string factType)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactType, factType, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string? DisclosureVerb(IReadOnlyList<BranchFact> facts, string subjectRole)
    {
        foreach (var factType in DisclosureFactTypes)
        {
            // desire-spoken is keyed by the dyad (wife, other) whichever of the two spoke it, so its first argument is
            // not necessarily the check's subject. Every other disclosure fact is actor-first.
            var namesTheSubject = string.Equals(factType, "desire-spoken", StringComparison.Ordinal)
                || facts.Any(fact => fact.FactType == factType && fact.Subject == subjectRole);
            if (!namesTheSubject || !facts.Any(fact => fact.FactType == factType))
            {
                continue;
            }

            return factType switch
            {
                "told" => "tells",
                "asked" => "asks",
                "confessed" => "confesses to",
                "desire-spoken" => "says the desire out loud to",
                "loyalty-reaffirmed" => "reaffirms to",
                _ => null,
            };
        }

        return null;
    }

    private static IReadOnlyList<BranchFact> ReadBranchFacts(StoryletOutcome branch)
    {
        var facts = new List<BranchFact>(branch.Effects.Count);
        foreach (var effect in branch.Effects)
        {
            var match = FactEffect.Match(effect);
            if (!match.Success)
            {
                continue;
            }

            string? subject = null;
            string? other = null;
            foreach (Match argument in FactArgument.Matches(match.Groups["args"].Value))
            {
                var name = argument.Groups["name"].Value;
                var role = argument.Groups["role"].Value;
                if (string.Equals(name, "a", StringComparison.Ordinal))
                {
                    subject = role;
                }
                else if (string.Equals(name, "b", StringComparison.Ordinal))
                {
                    other = role;
                }
            }

            facts.Add(new BranchFact(match.Groups["fact"].Value, subject, other));
        }

        return facts;
    }

    private static string? PartnerRole(Storylet storylet, string subjectRole, IReadOnlyList<BranchFact> facts)
    {
        // An actor-first fact (the subject is its first argument) names the counterpart directly. This covers noticed,
        // told, asked, intimacy-step and the other pair facts whose actor is the check's subject.
        foreach (var fact in facts)
        {
            if (fact.Other is not null && fact.Subject == subjectRole)
            {
                return fact.Other;
            }
        }

        // A dyad fact may be keyed in a fixed order rather than actor-first (desire-spoken is always {a: wife,
        // b: other}). Only a storylet with exactly one other principal supports naming that person; a three-hander does
        // not, and naming one of its roles would invent a relationship the beat did not establish.
        StoryletRole? partner = null;
        foreach (var role in storylet.Roles)
        {
            if (string.Equals(role.Name, subjectRole, StringComparison.Ordinal))
            {
                continue;
            }

            if (partner is not null)
            {
                return null;
            }

            partner = role;
        }

        return partner?.Name;
    }

    /// <summary>
    /// The action the beat is attempting: the branch's own clause when it states an action, otherwise the storylet's.
    /// A non-landing branch's clause states the failure ("the attempt is made and it goes nowhere"), which is not an
    /// action, so its caller passes the SUCCESS branch here.
    /// </summary>
    private static string? ActionClause(StoryletOutcome branch, Storylet storylet)
    {
        foreach (var clause in branch.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause.TrimEnd('.');
            }
        }

        foreach (var clause in storylet.Contract.MustInclude)
        {
            if (!string.IsNullOrWhiteSpace(clause))
            {
                return clause.TrimEnd('.');
            }
        }

        return null;
    }

    /// <summary>
    /// The attempt instruction a non-landing ATTEMPT branch opens with: who tries, what they try, and that it goes
    /// nowhere. Only Crossing, Disclosure and Commitment use it (<see cref="BranchWording.IsAttemptClass"/>); Perception
    /// and Presence are decided states and never carry it.
    /// The success branch's clause is embedded after "tries to" ONLY when it reads as an action phrase
    /// (<see cref="IsActionPhrase"/>); otherwise a grammatical generic form names the beat's action without splicing a
    /// noun phrase into a verb slot. The live DRAMA-EXT-001 contract read
    /// <c>"Ken tries to the fantasy is raised and it goes nowhere."</c> because the success branch's must-include
    /// ("The fantasy is raised") is a state, not an action (session 456bbd83 step 5).
    /// </summary>
    private static string AttemptInstruction(string subject, string? action)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            return $"{subject} tries and it goes nowhere.";
        }

        return IsActionPhrase(action!)
            ? $"{subject} tries to {LowerFirst(action!)} and it goes nowhere."
            : $"{subject} tries to make the move the beat names and it goes nowhere.";
    }

    /// <summary>
    /// Whether a success-branch clause reads as an ACTION phrase — whether it can follow "tries to" without producing a
    /// garbled sentence. There is no parser here, so the test is the conservative syntactic shape of an English
    /// imperative: a clause that opens with a base-form verb.
    /// <list type="number">
    /// <item>The first word must not be a word that can only start a noun phrase or a declarative clause: articles and
    /// determiners ("the", "a", "this", …), possessives ("his", "her", …), pronouns ("he", "she", …), quantifiers, and
    /// prepositions or conjunctions ("with", "and", …). "The fantasy is raised" fails here.</item>
    /// <item>The first word must not be an auxiliary or copula ("is", "was", "has", "will", "don't", …): those open a
    /// state or a negated clause, not an action ("is raised" is a passive state).</item>
    /// <item>The second word must not be a finite verb — a copula/auxiliary or a third-person singular form ("tries",
    /// "crosses", "goes", "lands", "ends"): that is what separates an imperative ("Say the thing …") from a
    /// subject-first clause naming a character ("Ken tries to …"), which the embedding would turn into "tries to ken
    /// tries to …".</item>
    /// </list>
    /// The test errs towards NOT embedding: a false negative costs specificity and falls back to the generic form,
    /// which is grammatical for any beat, while a false positive produces the garbled sentence this exists to prevent.
    /// A one-word clause ("Kiss", "Apologise") passes when that word is not a function word or an auxiliary.
    /// </summary>
    private static bool IsActionPhrase(string clause)
    {
        var words = clause.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return false;
        }

        var first = WordOf(words[0]);
        if (first.Length == 0 || NonActionStarters.Contains(first) || FiniteVerbs.Contains(first))
        {
            return false;
        }

        if (words.Length < 2)
        {
            return true;
        }

        var second = WordOf(words[1]);
        if (second.Length == 0)
        {
            return true;
        }

        if (FiniteVerbs.Contains(second))
        {
            return false;
        }

        // A third-person-singular verb form ("tries", "crosses") after the first word makes the clause subject-first.
        // The test never lowercases away the "-ss" endings ("kiss", "press"), which are not third-person forms.
        return !(second.Length > 2
            && second.EndsWith('s')
            && !second.EndsWith("ss", StringComparison.Ordinal));
    }

    /// <summary>The letters (and apostrophes) of one token, lower-cased: "The" → "the", "Don't" → "don't".</summary>
    private static string WordOf(string token)
    {
        var word = new StringBuilder(token.Length);
        foreach (var character in token)
        {
            if (char.IsLetter(character) || character == '\'')
            {
                word.Append(char.ToLowerInvariant(character));
            }
        }

        return word.ToString();
    }

    /// <summary>
    /// The words that cannot begin an English verb phrase in this content: articles/determiners, possessives, pronouns,
    /// quantifiers, prepositions, conjunctions, and "there"/"here". Kept as a closed list because the test must be
    /// deterministic and locale-free; a clause that starts with a word outside it is treated as an action phrase.
    /// </summary>
    private static readonly HashSet<string> NonActionStarters = new(StringComparer.Ordinal)
    {
        "the", "a", "an", "this", "that", "these", "those",
        "his", "her", "their", "its", "my", "your", "our",
        "he", "she", "it", "they", "we", "you", "i",
        "someone", "something", "somebody", "everyone", "everybody", "nobody", "nothing",
        "there", "here", "with", "without", "at", "in", "on", "of", "to", "for", "from", "by", "as",
        "and", "but", "or", "if", "when", "while", "after", "before", "because", "who", "which", "whose",
        "some", "any", "all", "both", "each", "every", "no", "not", "never",
    };

    /// <summary>
    /// The finite verb forms that make a clause declarative rather than imperative: copulas, auxiliaries (including
    /// their contractions), and the "-s" third-person forms the test recognises as finite by their ending
    /// (<see cref="IsActionPhrase"/>).
    /// </summary>
    private static readonly HashSet<string> FiniteVerbs = new(StringComparer.Ordinal)
    {
        "is", "are", "was", "were", "am", "be", "been", "being",
        "has", "have", "had", "do", "does", "did",
        "will", "would", "shall", "should", "can", "could", "may", "might", "must", "cannot",
        "don't", "doesn't", "didn't", "won't", "wouldn't", "can't", "couldn't",
        "isn't", "aren't", "wasn't", "weren't", "hasn't", "haven't", "hadn't", "shouldn't",
    };

    /// <summary>The action a clause embeds, or the plain words for "no authored action" (a configuration error).</summary>
    private static string ActionOrBeatAction(string? action)
        => string.IsNullOrWhiteSpace(action) ? "the beat's action" : action;

    /// <summary>
    /// A clause embedded mid-sentence after "tries to": its first letter is lowered unless the whole first word is an
    /// initialism. "Say the thing..." reads "tries to say the thing..." in the attempt instruction.
    /// </summary>
    private static string LowerFirst(string text)
    {
        if (text.Length == 0 || char.IsLower(text[0]) || !char.IsLetter(text[0]))
        {
            return text;
        }

        var firstWord = text.Split(' ', 2)[0];
        if (firstWord.Length > 1 && firstWord.All(character => !char.IsLetter(character) || char.IsUpper(character)))
        {
            return text;
        }

        return char.ToLowerInvariant(text[0]) + text[1..];
    }

    private static void RemoveContradictoryProhibitions(List<string> mustNot, IReadOnlySet<string> branchFactTypes)
    {
        if (branchFactTypes.Count == 0 || mustNot.Count == 0)
        {
            return;
        }

        mustNot.RemoveAll(clause => Contradicts(clause, branchFactTypes));
    }

    /// <summary>
    /// The narrow set of contradictions between a generic prohibition and the branch the engine already decided. A
    /// scoped prohibition ("did not establish", "unfounded", "resolved ... exempt") is never a contradiction: it is the
    /// pack's own wording for forbidding only the unfounded version of the event.
    /// </summary>
    private static bool Contradicts(string clause, IReadOnlySet<string> branchFactTypes)
    {
        if (clause.Contains("did not establish", StringComparison.OrdinalIgnoreCase)
            || clause.Contains("unfounded", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (clause.Contains("noticing", StringComparison.OrdinalIgnoreCase)
            && KnowledgeFactTypes.Any(branchFactTypes.Contains))
        {
            return true;
        }

        return (branchFactTypes.Contains("hides-knows")
                && clause.Contains("hiding what they know", StringComparison.OrdinalIgnoreCase))
            || (branchFactTypes.Contains("discovered")
                && clause.Contains("discovery of the affair", StringComparison.OrdinalIgnoreCase))
            || (branchFactTypes.Contains("confessed")
                && clause.Contains("confession of the affair", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The must-include instructions for the rung the beat renders at: the storylet's per-rung set when it declares one
    /// for this rung, else the storylet's single set (iteration 7).
    /// </summary>
    private static IReadOnlyList<string> MustIncludeForRung(StoryletContract contract, int rung)
    {
        if (contract.MustIncludeByRung is { Count: > 0 } byRung
            && byRung.TryGetValue(rung, out var clues)
            && clues.Count > 0)
        {
            return clues;
        }

        return contract.MustInclude;
    }

    /// <summary>
    /// The forbidden-content half of an <c>exclusivePair</c> beat: nobody else touches either of them or takes either
    /// part. It lives on <see cref="BeatContract.MustNot"/> because it describes something that must NOT happen - the
    /// writer's prose cannot "contain" an absence, which is why must-include could never verify it. The same clause
    /// states, in the same breath, that bystanders are allowed: a low rung may happen in a public room, and a watching
    /// husband is a witness, not a participant. The ladder converter authors this same string into each ladder
    /// storylet's contract; <see cref="BeatContract"/> construction de-duplicates it when both carry it.
    /// </summary>
    public const string ExclusivePairProhibition =
        "No other character touches either of them, joins in, or takes either part; others may be present and may watch "
        + "or look away.";

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): the forbidden half of the other-man binding. Two suitors in one night are two
    /// men, not one role: a line or action staged for the bound suitor may not be given to the other, and the beat may not
    /// merge them into a single lover. It is a prohibition (what must NOT happen) and never a no-second-suitor rule.
    /// </summary>
    public const string OtherManBindingProhibition =
        "one other man taking the other's part (an act, line or touch staged for one suitor given to the other, or the two "
        + "other men treated as one man)";

    /// <summary>
    /// MULTIPLE OTHER MEN: the positive half of the other-man binding for a two-suitor scenario. It names the suitor(s)
    /// the beat bound by display name and states which of them acts, so the writer cannot silently substitute the other
    /// man. It is keyed by the bound roles, not by a second cast table.
    /// </summary>
    private static string OtherManBindingClause(ContractRequest request)
    {
        var bound = DramaRoles.OtherBindings(request.Bindings);
        if (bound.Count == 1)
        {
            return $"In this beat the other man is {NameOf(request, bound[0].Key)}: the beat is his, and no second "
                + "suitor acts in it or takes his part.";
        }

        var names = string.Join(
            " and ",
            bound.Select(pair => $"{NameOf(request, pair.Key)} ({pair.Key})"));
        var initiator = request.Storylet.Payload.Initiator?.Role;
        if (initiator is not null && DramaRoles.IsOtherMan(initiator) && request.Bindings.ContainsKey(initiator))
        {
            return $"In this beat there are two other men, {names}, and the one it belongs to is "
                + $"{NameOf(request, initiator)}: the other suitor is present as himself and does not take "
                + $"{NameOf(request, initiator)}'s part.";
        }

        return $"In this beat there are two other men, {names}: both are present, each is himself, and neither man's "
            + "words, touches or acts may be given to the other.";
    }


    /// <summary>
    /// The escalation contract's continuation clause inside an open scene (2026-11-20). It is a must-include on a
    /// landed ladder/finish beat so the writer is told the encounter is already underway; the scene brief carries the
    /// same instruction in the prompt, and this is the enforceable half. It deliberately does not name the act (the
    /// storylet's own must-include does) and does not apply to a refused branch.
    /// </summary>
    public const string ContinueEncounterClause =
        "Continue the encounter already open: this beat is the next part of the same act, not a cut back to the party "
        + "and not a restart of the moment.";

    /// <summary>
    /// D-142 spec v2 §3: the sentence every ladder act authors as its must-include, and the prohibition it authors
    /// beside it. They are the "one act per beat" rule and they are what makes an act read as independent. While an act is
    /// OPEN they are suppressed (removed by these exact texts) and <see cref="ContinuityClauseBody"/> takes their place.
    /// The constants live here so the builder and the tests cannot drift from the pack's own wording.
    /// </summary>
    /// <summary>
    /// THE ONE-ACT CLAUSE, UNAMBIGUOUS (2026-12-01, operator: *"could be interpreted as the sex scene ends in this beat so
    /// add orgasms"*). The old wording — "the beat ends on this act, not on the next one" — reads like a scene ending, and the
    /// writer resolved it by giving the beat an orgasm (measured in session 5e926fee, twice). It now says what it means: one
    /// act per beat, the beat does NOT end the encounter, and his finish belongs to a different beat.
    /// </summary>
    public const string OneActClause =
        "This beat stages this act and no other: do not start a second act in it. The encounter is NOT over — this beat does "
        + "not end it, and it does not include his orgasm. The act continues past this beat; his finish is a separate beat.";

    /// <summary>The phrases the deterministic verifier matches when a non-ending beat stages his orgasm (2026-11-30).</summary>
    public static readonly IReadOnlyList<string> FinishingPhrases =
    [
        "he comes", "he cums", "he ejaculates", "his orgasm", "he finishes inside", "he finishes on", "he spills",
    ];

    /// <summary>D-142: the "a new act starting" prohibition an act authors, suppressed while an act is open.</summary>
    public const string NewActProhibition = "a new act starting in this beat";

    /// <summary>
    /// D-142 spec v2 §3: what replaces the one-act rule while an act is open. Additive in the sense that it forbids a
    /// different act and a stop; it never demands a new act, so it is a promotion/continuation rule, not a script (I-18).
    /// </summary>
    public const string ContinuityClauseBody =
        "This beat continues the act in progress, or escalates it. It does not start a different act and it does not stop "
        + "the open one. It also does not include his orgasm: the encounter is not over, and his finish is a separate beat.";

    /// <summary>
    /// D-142 spec v2 §8: the husband's position never receives the act's name — he is not a party to it and the beat is a
    /// display to him, so his clause is the soft one. Tested by `HusbandPosition_NeverReceivesTheNamedAct`.
    /// </summary>
    public const string HusbandContinuityClause =
        "Something is being kept from you; do not name it.";

    /// <summary>
    /// D-142 spec v2 §8: the named continuity clause for the wife and the other man — the open act's own words, then the
    /// dressing derived from the PLACE (its label and the audibility the brief read), never a fixed "the party audible"
    /// phrase. A garden or a corridor therefore reads its own way.
    /// </summary>
    public static string ContinuityClause(OpenAct open, ContractRequest request)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(request);

        var place = string.IsNullOrWhiteSpace(request.SceneLocationLabel) ? "this place" : request.SceneLocationLabel!;
        var audibility = request.Brief?.Audibility;
        var dressing = audibility switch
        {
            "carries" => "The party is audible from " + place + ", so keep the sound of it in the prose.",
            "muffled" => "The party is a muffled noise out past " + place + ".",
            "quiet" => "Nothing of the party reaches " + place + "; the room is quiet.",
            _ => "The party is somewhere behind " + place + "; keep the room and the party both in the prose.",
        };

        return ContinuityClauseBody + " The act is " + open.What + ". " + dressing;
    }

    /// <summary>
    /// True when this rendering position is her husband's. The role binding is the truth (a facade beat binds the husband
    /// role); it is not a name match and it is not the spouse map, which pairs him with her rather than marking the beat.
    /// </summary>
    private static bool IsHusbandPosition(ContractRequest request, string agentId)
        => request.Bindings.TryGetValue(DramaRoles.Husband, out var husband)
            && string.Equals(husband, agentId, StringComparison.Ordinal);

    /// <summary>
    /// The marital room's door/risk REQUIREMENT (split 2026-11-21 night). The place ranking chooses the marriage bed only
    /// when the state makes it deliberate (her husband is an invited participant, he is away, the house is genuinely
    /// quiet, or she is reckless); the contract then establishes WHAT the room is, as a short event phrase a scene can
    /// satisfy. It is the positive half only; the "do not restage it" half is <see cref="MaritalRoomProhibition"/>.
    /// </summary>
    public const string MaritalRoomRequirement =
        "The room is established as the one she shares with her husband.";

    /// <summary>
    /// The marital room's PROHIBITION (split 2026-11-21 night): a short, distinctive forbidden phrase, not a description.
    /// The reported defect (seed 40, step 24) was an explanatory must-include/must-not sentence the writer echoed and the
    /// lexical all-words mirror then failed: "This is the room she shares with her husband: his things are here…". The
    /// prohibition now names the one mis-staging it forbids — the other man's own room (or an anonymous hotel) — so the
    /// prose that really does that is caught, and prose that obeys the requirement is not.
    /// </summary>
    public const string MaritalRoomProhibition =
        "the other man's own room";

    /// <summary>
    /// Whether the storylet's own effects write a <c>confessed</c> fact (any outcome branch). It is a content read, like
    /// <see cref="FinishAliasFolder.PlansFinish"/>: the confession grounding clause belongs to the beats that carry the
    /// confession, not to every beat that happens to mention one.
    /// </summary>
    private static bool PlansConfession(Storylet storylet)
    {
        foreach (var effect in storylet.Effects)
        {
            if (IsConfessionFact(effect))
            {
                return true;
            }
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (IsConfessionFact(effect))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsConfessionFact(string effect)
        => string.Equals(PlannedFactType(effect), "confessed", StringComparison.Ordinal);

    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): whether the beat plans a DISCOVERY's knowledge fact (<c>discovered</c> or
    /// <c>evidence-found</c>). The gravity clause belongs to the beats that actually carry what he learned, exactly as the
    /// confession grounding belongs to the beats that carry her confession.
    /// </summary>
    private static bool PlansDisclosure(Storylet storylet)
    {
        foreach (var effect in storylet.Effects)
        {
            if (IsDiscoveryFact(effect))
            {
                return true;
            }
        }

        foreach (var check in storylet.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    if (IsDiscoveryFact(effect))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsDiscoveryFact(string effect)
    {
        var factType = PlannedFactType(effect);
        return string.Equals(factType, "discovered", StringComparison.Ordinal)
            || string.Equals(factType, "evidence-found", StringComparison.Ordinal);
    }

    /// <summary>The fact type a <c>fact('x', {...})</c> effect writes, or null for anything else.</summary>
    private static string? PlannedFactType(string effect)
    {
        if (string.IsNullOrWhiteSpace(effect)
            || CelParser.Parse(effect) is not CelCall call
            || call.Target is not CelIdentifier name
            || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
            || call.Arguments.Count < 1
            || call.Arguments[0].Value is not CelString factType)
        {
            return null;
        }

        return factType.Value;
    }

    /// <summary>
    /// THE CHEATING GRADIENT: what her confession must name. Below the sex threshold she confesses the act she actually
    /// did ("a blowjob", "a handjob") and must not upgrade it to intercourse; at or above it the confession names sex
    /// plainly. The act words come from the journaled <c>betrayal-act</c> record, so the page and the journal agree.
    /// </summary>
    public static string BetrayalConfessionClause(BetrayalRecord betrayal)
    {
        ArgumentNullException.ThrowIfNull(betrayal);
        var what = BetrayalWords(betrayal);
        if (betrayal.BelowSexThreshold)
        {
            return $"Her confession names what she actually did: {what}. It was not intercourse, and she must not claim "
                + "it was; what she tells him is the hands and the mouth, in her own words.";
        }

        return $"Her confession names it plainly: {what}. They had sex, and the page must not soften it to hands or a mouth.";
    }

    /// <summary>
    /// THE CHEATING GRADIENT: what he has discovered. A discovery about a hand/mouth act is a lesser betrayal and the page
    /// must say so; a discovery of intercourse is the sex band. It is the discovery-side twin of
    /// <see cref="BetrayalConfessionClause"/>, so the two halves of the same night cannot describe it differently.
    /// </summary>
    public static string BetrayalDiscoveryClause(BetrayalRecord betrayal)
    {
        ArgumentNullException.ThrowIfNull(betrayal);
        var what = BetrayalWords(betrayal);
        if (betrayal.BelowSexThreshold)
        {
            return $"What he has found is {what}, not intercourse: the evidence proves the hands and the mouth, and the "
                + "page must not upgrade it to sex.";
        }

        return $"What he has found is {what}: the evidence is sex, and the page must not soften it to hands or a mouth.";
    }

    /// <summary>The act in words from the record, or a band phrase when a legacy record carries none.</summary>
    private static string BetrayalWords(BetrayalRecord betrayal)
    {
        if (!string.IsNullOrWhiteSpace(betrayal.What))
        {
            return betrayal.What;
        }

        return "a " + betrayal.Band + " act";
    }

    /// <summary>
    /// The positive half of an <c>exclusivePair</c> beat, for the must-include channel: who the pair are, named in the
    /// display names the writer will use, so the intimacy cannot be handed to another character. It is a statement the
    /// prose can satisfy WITH bystanders in the room ("the charged moment belongs to the two of them"), unlike the old
    /// "no other character present takes either part", which required an absence.
    /// </summary>
    private static string ExclusivePairClause(
        ContractRequest request,
        StoryletRole role,
        IReadOnlyList<StoryletRole> roles)
    {
        var partner = roles.FirstOrDefault(other => !string.Equals(other.Name, role.Name, StringComparison.Ordinal));
        if (partner is null)
        {
            return "In this beat the intimacy belongs to the two characters it stages: the charged moment happens "
                + "between them, and a witness may be present and may watch.";
        }

        return $"In this beat the intimacy is between {NameOf(request, role.Name)} and {NameOf(request, partner.Name)}: "
            + "they are the pair the charged moment happens between, and a witness may be present and may watch.";
    }

    /// <summary>The tag that marks the humiliation family (one place, read by the selector and the contract builder).</summary>
    public const string HumiliationTag = "content:humiliate";

    /// <summary>
    /// D-063: the one line that makes the mode visible on the page. It names the choice in the vocabulary the <c>decided</c>
    /// fact uses, so the extraction has something concrete to record and the reader can see what she decided.
    /// </summary>
    private static string ClaimModeClause(string plannedMode) => plannedMode switch
    {
        "secret" => "The choice she makes is SECRET: she arranges to be alone with him behind her husband's back, and the page "
            + "shows her making that arrangement - where and for how long - not merely wanting it.",
        "facade" => "The choice she makes is a FACADE: she tells her husband something true that hides the intent, and the page "
            + "shows the true thing she says and what it conceals.",
        "permitted" => "The choice she makes is PERMITTED: she acts on an arrangement her husband has actually given, and the page "
            + "shows her relying on it rather than asking again.",
        "include" => "The choice she makes is to INCLUDE him: she brings her husband in, and the page shows her doing it.",
        "test-him" => "The choice she makes is to TEST HIM: she puts the advance to her husband to see what he does with it, and "
            + "the page shows his one concrete response.",
        _ => "The choice she makes is to REFUSE, and the page shows her doing it and what it costs her.",
    };

    /// <summary>
    /// B13 (2026-11-26, session f04216cc): whether this beat is ABOUT the other man - the families where he is the object of
    /// the beat rather than a bystander. A beat that merely has him present (a confrontation, a husband beat) keeps its own
    /// subject and must not be told he is the man she wants.
    /// </summary>
    private static bool BeatIsAboutTheOtherMan(StoryletEntry storylet)
    {
        foreach (var family in OtherManBeatPrefixes)
        {
            if (storylet.Id.StartsWith(family, StringComparison.Ordinal))
            {
                return true;
            }
        }

        foreach (var tag in storylet.Payload.Tags)
        {
            if (string.Equals(tag, "agenda:pursue", StringComparison.Ordinal)
                || tag.StartsWith("theme:", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The storylet-id families whose subject is the other man.</summary>
    private static readonly string[] OtherManBeatPrefixes = ["ladder.", "fling.", "om.", "display.", "theme."];

    /// <summary>
    /// B13: the positive half of the single-other-man binding. It names him, says he is the one she is drawn to, and says
    /// everyone else in the room is background. Without this the writer is free to aim the beat at any present character, which
    /// is how a background guest came to receive a beat that was written for the bound man.
    /// </summary>
    private static string TheOtherManIsTheTargetClause(ContractRequest request)
    {
        var bound = DramaRoles.OtherBindings(request.Bindings);
        var names = string.Join(
            " and ",
            bound.Select(pair => NameOf(request, pair.Key)));
        return $"In this beat the other man is {names}, and he is who this beat is about: she is drawn to HIM, so her "
            + $"attention, her words and everything the beat stages are aimed at {names} and at nobody else. Anyone else in "
            + "the room is background - present, not a party - and takes no part in it.";
    }

    /// <summary>
    /// B13: the forbidden half. A background guest receiving her attention, or another man taking the bound man's part, is the
    /// defect this addresses - it is an ABSENCE, so it belongs on the must-not channel.
    /// </summary>
    public const string OtherManImpersonationProhibition =
        "her attention or the beat's move given to someone other than the other man (a background guest, a bystander, or "
        + "another man taking his part)";

    /// <summary>
    /// COHESION STAGE 1, defect 2: the positive half of the humiliation binding. It names all three by display name and
    /// states which man the humiliation belongs to, so the writer cannot hand the humiliation to the other man while the
    /// husband takes the lover's part. The clause is a scene event ("the three are in the room together when this
    /// begins") because selection now requires all three co-present, and the beat may still send the husband out as its
    /// own action.
    /// <para>
    /// CUCKOLD COMPLETE (2026-11-23): theme 7 has two shapes the room-of-three sentence would falsify, and the clause now
    /// follows the act's own declared state instead of overriding it:
    /// <list type="bullet">
    /// <item><b>the structural exclusion</b> (<c>humiliate.wait-in-the-hall</c>, <c>humiliate.listen-at-the-door</c>): the
    /// act writes <c>excluded{how: 'hall'|'door'}</c> and its gate requires the husband present and NOT in the couple's
    /// room, so the clause must keep him outside;</item>
    /// <item><b>the told-after forms</b> (<c>humiliate.tell-him</c>, <c>humiliate.told-blind</c>): the act binds only the
    /// couple, so naming a third person would invent a witness the beat does not have.</item>
    /// </list>
    /// The two shapes are read off the act's own payload — the bound roles and the declared exclusion — not from a
    /// second tag table, so a future act of either shape cannot ship with the wrong clause.
    /// </para>
    /// </summary>
    private static string HumiliationBindingClause(ContractRequest request)
    {
        var wife = NameOf(request, "wife");
        var husband = NameOf(request, "husband");
        var other = NameOf(request, "other");
        var payload = request.Storylet.Payload;

        if (!payload.Roles.Any(role => string.Equals(role.Name, "other", StringComparison.Ordinal)))
        {
            return $"The humiliation in this beat belongs to {wife} and lands on {husband}: {wife} is the one who speaks "
                + $"and acts, and {husband} is the one it is done to. The beat is the two of them — only {wife} and "
                + $"{husband} have positions in it — so the telling is between the two of them and the room is theirs.";
        }

        if (ExclusionPlace(payload) is { } place)
        {
            return $"The humiliation in this beat belongs to {wife} and lands on {husband}: {wife} is the one who speaks "
                + $"and acts, {husband} is the one it is done to, and {other} is in the room with {wife}. {husband} is "
                + $"NOT in the room: he is {place} — present and kept out of it — and the beat must not put him inside "
                + "the room or give him a view of it.";
        }

        return $"The humiliation in this beat belongs to {wife} and lands on {husband}: {wife} is the one who speaks "
            + $"and acts, {husband} is the one it is done to, and {other} is in the room and does not act. The three of "
            + "them are together in this room when the beat begins.";
    }

    /// <summary>
    /// The place the act keeps the husband in, read from the act's own <c>excluded</c> declaration: <c>hall</c> and
    /// <c>door</c> are the two where the room-of-three sentence would be false. <c>no-touch</c> and <c>dismissed</c> are
    /// exclusions INSIDE the room (his hands, then his presence), so those keep the room-of-three clause.
    /// </summary>
    private static string? ExclusionPlace(Storylet payload)
    {
        foreach (var effect in payload.Effects)
        {
            if (!effect.Contains("fact('excluded'", StringComparison.Ordinal))
            {
                continue;
            }

            if (effect.Contains("how: 'hall'", StringComparison.Ordinal))
            {
                return "waiting in the hall, on the other side of the door";
            }

            if (effect.Contains("how: 'door'", StringComparison.Ordinal))
            {
                return "on the far side of the door, listening";
            }
        }

        return null;
    }

    /// <summary>
    /// COHESION STAGE 1, defect 2: the forbidden half. It names the exact mis-staging the measured beat produced — the
    /// other man taking the humiliation (waiting outside, being sent out, being made to thank her) while the husband is
    /// the one in the room with her. It is a must-not because it describes an absence; the deterministic reconciler's
    /// planned-pair rule is the second, fact-side catch (an extracted humiliation on the wrong pair contradicts the plan).
    /// <para>
    /// CUCKOLD COMPLETE (2026-11-23): the told-after forms bind no other man, so their prohibition names no one who is not
    /// in the beat; the clause instead says whose the humiliation is and that nobody else is present to take it.
    /// </para>
    /// </summary>
    private static string HumiliationBindingProhibition(ContractRequest request)
    {
        var husband = NameOf(request, "husband");
        var payload = request.Storylet.Payload;
        if (!payload.Roles.Any(role => string.Equals(role.Name, "other", StringComparison.Ordinal)))
        {
            return $"the humiliation belongs to {husband} alone: nobody else in this beat is degraded, and no third "
                + "person is present to be made to wait, sent out or made to thank her.";
        }

        var other = NameOf(request, "other");
        return $"{other} is never the one humiliated, made to wait outside, sent out of the room, or made to thank her; "
            + $"the humiliation belongs to {husband} alone.";
    }

    /// <summary>
    /// The must-include clause for a character the beat's declared movement brings into the scene. It names the arrival
    /// as staged action ("comes to her", "walks in") rather than a state ("is in the room"), because the movement is
    /// committed with the beat and the reader must see it happen rather than infer a teleport.
    /// </summary>
    /// <summary>
    /// B2 (2026-11-28): whether this act tells the reader the character does NOT move. A "stays" beat and an arrival clause
    /// inside one contract contradict each other, and the writer obeys the arrival - measured at beat 6 of the audit night,
    /// where a stay-in-the-conversation act carried both and the prose staged an arrival.
    /// </summary>
    private static bool SaysStaysPut(StoryletContract contract)
    {
        foreach (var clause in contract.MustInclude)
        {
            if (clause.Contains("stays", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("not moving", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("does not move", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("stays put", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string ArrivalClause(string name, bool alreadyInTheHouse)
        // B2 (2026-11-28, session 4b579265): the clause used to say the bare word "arrives", and the writer rendered it as a
        // PARTY arrival - "Ken stood at the mouth of the living room with his bag still in his hand, the front door not yet
        // shut behind him" - an hour after the prologue had already staged exactly that. It now says which kind of arrival it
        // is and never uses the word, which is what the writer read as "arriving at the party".
        => alreadyInTheHouse
            ? $"{name} comes into this room from elsewhere in the house during the beat: show the walk and the moment of "
                + $"stepping in, not {name} already in place, and not {name} coming to the house again - they are already here."
            : $"{name} comes into this scene during the beat: show the approach and the moment of entering, not {name} "
                + "already in place.";

    /// <summary>
    /// The must-include clause for a character a RELOCATING beat takes somewhere else (a storylet that declares
    /// <c>relocation</c>, added 2026-11-19). It names the destination and asks for the leaving as well as the arrival,
    /// because the relocation is a decision and a walk: a scene that opens with the pair already alone in another room
    /// has skipped the only part of the beat that shows the escalation choosing privacy.
    /// </summary>
    private static string RelocationClause(string name, string? place)
    {
        var where = string.IsNullOrWhiteSpace(place) ? "somewhere private" : place;
        return $"{name} leaves where this beat started and goes to {where} during it: show the leaving, the walk and the "
            + $"moment of arriving there, not a cut to a new place.";
    }

    /// <summary>
    /// GROUP SCENES (2026-11-23): everything the three-principal contract needs, computed once per beat.
    /// <see cref="ParticipantAgentIds"/> is the journaled "who was in the room", <see cref="GroupClause"/> names them,
    /// <see cref="PairClauses"/> names every pair the beat's own intimacy-steps stage, and
    /// <see cref="ParticipantBoundaries"/> states each participant's limits.
    /// </summary>
    private sealed record GroupContract(
        IReadOnlyList<string> ParticipantAgentIds,
        string GroupClause,
        IReadOnlyList<string> PairClauses,
        IReadOnlyList<string> ParticipantBoundaries);

    /// <summary>
    /// Builds the group contract for a <c>groupScene</c> beat, or null for an ordinary beat.
    /// <para>
    /// <b>Participants.</b> The declared roles, in declaration order, resolved through the plan's bindings. A declared
    /// participant role the plan did not bind is a configuration failure, never a silently missing person: a beat that
    /// says three people are in the room and binds two would render a scene the contract cannot describe.
    /// </para>
    /// <para>
    /// <b>Pairs.</b> One clause per participant pair the beat's own <c>intimacy-step</c> effects name (see
    /// <see cref="GroupSceneRules.Pairs"/>). A group beat that stages no pair contact (a beat about watching, a beat
    /// about deciding) gets no pair clauses — the absence is a declaration, not a gap.
    /// </para>
    /// <para>
    /// <b>Participant boundaries.</b> The step's applicable rules (<see cref="ContractRequest.BoundaryRuleIds"/>, whose
    /// payloads arrive in <see cref="ContractRequest.BoundaryRules"/>) are projected for each participant by sex: a rule
    /// with <c>sex: same</c> binds a male participant only when another male participant is in the room (it forbids what
    /// he may do with the other man) and never binds the wife; <c>sex: opposite</c> binds every participant when both
    /// sexes are present; a rule without a sex constraint binds everyone. A participant with no projected rule gets an
    /// explicit "no separate limit" line, because silence would read as "not checked".
    /// </para>
    /// </summary>
    private static GroupContract? GroupClauses(ContractRequest request, Storylet storylet)
    {
        if (!GroupSceneRules.IsDeclared(storylet))
        {
            return null;
        }

        var participantRoles = GroupSceneRules.Participants(storylet);
        var agentIds = new List<string>(participantRoles.Count);
        var names = new List<string>(participantRoles.Count);
        var sexes = new List<bool?>(participantRoles.Count);
        foreach (var participant in participantRoles)
        {
            if (!request.Bindings.TryGetValue(participant, out var agentId))
            {
                throw ConfigError(
                    $"Kind='Storylet', EntryId='{request.Storylet.Id}': group participant role '{participant}' is not "
                    + "bound; a group scene must bind every participant it names.");
            }

            agentIds.Add(agentId);
            names.Add(NameOf(request, participant));
            sexes.Add(BoundarySexes.OfRole(participant));
        }

        var joined = JoinNames(names);
        var groupClause =
            $"In this beat the room holds {joined} together: every one of them is present in it, each takes his or her own "
            + "part in what happens, and none of them is a bystander or an observer.";

        var pairClauses = new List<string>();
        foreach (var (first, second) in GroupSceneRules.Pairs(storylet))
        {
            pairClauses.Add(
                $"In this beat {NameOf(request, first)} and {NameOf(request, second)} are a pair: the position they take and "
                + "the act between them belong to the two of them, and what one of them does with the other is not done "
                + "with, or given to, the third person in the room.");
        }

        var boundaryLines = new List<string>(participantRoles.Count);
        for (var index = 0; index < participantRoles.Count; index++)
        {
            var clauses = new List<string>();
            foreach (var ruleId in request.BoundaryRuleIds)
            {
                if (FindBoundaryPayload(request, ruleId) is not { } rule)
                {
                    continue;
                }

                if (!BindsParticipant(rule.Payload, sexes[index], sexes))
                {
                    continue;
                }

                var clause = rule.Payload.Clause;
                AddDistinct(clauses, string.IsNullOrWhiteSpace(clause) ? ruleId : clause);
            }

            boundaryLines.Add(
                clauses.Count == 0
                    ? $"{names[index]}: no separate hard limit of their own beyond the ones stated above."
                    : $"{names[index]}: {string.Join("; ", clauses)}.");
        }

        return new GroupContract(agentIds, groupClause, pairClauses, boundaryLines);
    }

    /// <summary>The applicable rule's payload, when the caller supplied it (a fixture may not).</summary>
    private static BoundaryRuleEntry? FindBoundaryPayload(ContractRequest request, string ruleId)
    {
        if (request.BoundaryRules is not { Count: > 0 } rules)
        {
            return null;
        }

        foreach (var rule in rules)
        {
            if (string.Equals(rule.Id, ruleId, StringComparison.Ordinal))
            {
                return rule;
            }
        }

        return null;
    }

    /// <summary>
    /// Whether a rule constrains <paramref name="participant"/>'s own conduct in this room. A same-sex rule binds a man
    /// only when another man is in the room (there is nobody of his own sex for the wife to be constrained towards); a
    /// pair-agnostic rule binds everyone. `sex: opposite` binds every participant as soon as both sexes are present.
    /// </summary>
    private static bool BindsParticipant(BoundaryRule rule, bool? participantMale, IReadOnlyList<bool?> sexes)
    {
        var sameSex = string.Equals(rule.Sex, BoundaryRule.SameSex, StringComparison.OrdinalIgnoreCase);
        var oppositeSex = string.Equals(rule.Sex, BoundaryRule.OppositeSex, StringComparison.OrdinalIgnoreCase);
        if (!sameSex && !oppositeSex)
        {
            return true;
        }

        if (participantMale is not { } male)
        {
            // An unknown sex can be half of neither a same-sex nor an opposite-sex contact: the rule cannot bind a person
            // the session cannot place. The verifier's matcher takes the same position.
            return false;
        }

        var sameOthers = false;
        var oppositeOthers = false;
        foreach (var other in sexes)
        {
            if (other is not { } otherMale)
            {
                continue;
            }

            if (otherMale == male)
            {
                sameOthers = true;
            }
            else
            {
                oppositeOthers = true;
            }
        }

        return sameSex ? sameOthers : oppositeOthers;
    }

    /// <summary>"A", "A and B", "A, B and C" — one place, so the group clause and the tests read the same names.</summary>
    private static string JoinNames(IReadOnlyList<string> names)
    {
        if (names.Count == 1)
        {
            return names[0];
        }

        if (names.Count == 2)
        {
            return names[0] + " and " + names[1];
        }

        return string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1];
    }

    private static string NameOf(ContractRequest request, string roleOrAgentId)
    {
        if (request.Bindings.TryGetValue(roleOrAgentId, out var agentId))
        {
            if (request.AgentDisplayNames is not null
                && request.AgentDisplayNames.TryGetValue(agentId, out var name)
                && !string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            return agentId;
        }

        if (request.AgentDisplayNames is not null
            && request.AgentDisplayNames.TryGetValue(roleOrAgentId, out var direct)
            && !string.IsNullOrWhiteSpace(direct))
        {
            return direct;
        }

        return roleOrAgentId;
    }

    private sealed record BranchFact(string FactType, string? Subject, string? Other);

    private sealed record BranchDecision(
        IReadOnlyList<string> Clauses,
        IReadOnlyList<string> PlayableClauses,
        IReadOnlySet<string> FactTypes,
        string? ContractAction);

    private static readonly Regex FactEffect = new(
        @"fact\(\s*'(?<fact>[^']+)'\s*,\s*\{(?<args>[^{}]*)\}",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex FactArgument = new(
        @"(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*:\s*(?<role>[A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled | RegexOptions.Singleline);

    /// <summary>The Perception fact types a landing branch can commit, most specific first.</summary>
    private static readonly string[] KnowledgeFactTypes =
        ["hides-knows", "discovered", "suspected", "noticed", "evidence-found", "near-discovery"];

    /// <summary>
    /// The knowledge fact types that name the PERCEIVER as their first argument (<c>noticed{a, b}</c>: a perceives b).
    /// <c>hides-knows</c> is deliberately absent: its first argument is the one who knows and hides, and its second is
    /// who might notice.
    /// </summary>
    private static readonly HashSet<string> PerceiverFactTypes = new(StringComparer.Ordinal)
    {
        "noticed",
        "discovered",
        "suspected",
        "evidence-found",
        "near-discovery",
    };

    /// <summary>
    /// The verbs an authored action can open with when the action itself is perceiving. Used only to decide whether a
    /// Perception check's subject is the perceiver (a watching beat) or the actor whose behaviour might be noticed (the
    /// live <c>wife.keep-distance</c>). See <see cref="IsPerceptionAction"/>.
    /// </summary>
    private static readonly HashSet<string> PerceptionActionVerbs = new(StringComparer.Ordinal)
    {
        "watch", "notice", "observe", "see", "look", "listen", "hear",
        "spot", "study", "scan", "survey", "monitor", "spy", "peek", "glimpse", "eye", "check", "search",
    };

    private static readonly string[] DisclosureFactTypes =
        ["confessed", "told", "asked", "desire-spoken", "loyalty-reaffirmed"];

    /// <summary>
    /// An internal id as the words a reader would use: "tempo.steady" to "steady", "boundary.no-same-sex" to
    /// "no same sex". The model has no way to act on a dotted key; it can act on words.
    /// </summary>
    private static string Readable(string id, string prefix)
    {
        var tail = id.StartsWith(prefix, StringComparison.Ordinal) ? id[prefix.Length..] : id;
        return tail.Replace('-', ' ').Replace('_', ' ').Replace('.', ' ');
    }

    private static void AppendClauses(StringBuilder text, string label, IReadOnlyList<string> clauses)
    {
        if (clauses.Count == 0)
        {
            return;
        }

        text.Append(label).Append(": ").Append(string.Join(" | ", clauses)).AppendLine();
    }

    private static StoryletCheck FindDeclaredCheck(StoryletEntry storylet, ResolvedCheck check)
    {
        foreach (var declared in storylet.Payload.Checks)
        {
            if (string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal))
            {
                return declared;
            }
        }

        throw ConfigError($"Kind='Storylet', EntryId='{storylet.Id}' field 'checks': no check '{check.CheckId}'.");
    }

    /// <summary>
    /// Whether any of the beat's decided checks took a non-landing branch. The continuation clause belongs to the beat's
    /// landed state; a refused crossing (including one decided for a position other than this one) must not be told to
    /// continue the act the plan refused. A beat with no checks (a finish, an always-landing rung) is never refused.
    /// </summary>
    private static bool AnyCheckRefused(ContractRequest request)
    {
        foreach (var check in request.Checks)
        {
            var declared = FindDeclaredCheck(request.Storylet, check);
            if (!string.Equals(declared.Outcomes[0].Id, check.OutcomeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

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

    private static int CompareRoles(StoryletRole left, StoryletRole right)
    {
        var order = left.Order.CompareTo(right.Order);
        return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
}
