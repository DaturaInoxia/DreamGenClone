using System.Text;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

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
    string? SceneLocationLabel = null);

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
            var mustNot = new List<string>(storylet.Contract.MustNot);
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
            if (arrived && storylet.Relocation is not null)
            {
                AddDistinct(mustInclude, RelocationClause(NameOf(request, role.Name), request.SceneLocationLabel));
            }
            else if (arrived)
            {
                AddDistinct(mustInclude, ArrivalClause(NameOf(request, role.Name)));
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
                resolvedOutcomes);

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
        text.Append("Stop when: ").Append(contract.StopCondition).AppendLine();
        AppendClauses(text, "Cover or imply", [.. contract.CovertActionIds.Select(id => Readable(id, "action."))]);
        AppendClauses(text, "You noticed", [.. contract.NoticedActionIds.Select(id => Readable(id, "action."))]);
        AppendClauses(text, "Boundaries you may not cross", [.. contract.BoundaryRuleIds.Select(id => Readable(id, "boundary."))]);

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

    /// <summary>
    /// The must-include clause for a character the beat's declared movement brings into the scene. It names the arrival
    /// as staged action ("comes to her", "walks in") rather than a state ("is in the room"), because the movement is
    /// committed with the beat and the reader must see it happen rather than infer a teleport.
    /// </summary>
    private static string ArrivalClause(string name)
        => $"{name} arrives in this scene during the beat: show the approach and the moment of arriving, not {name} "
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
