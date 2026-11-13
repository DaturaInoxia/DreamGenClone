using System.Text;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs of one contract build (stage 4, ARCHITECTURE-V2 section 11).</summary>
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
    IReadOnlyDictionary<string, string>? AgentDisplayNames = null);

/// <summary>The positions of one step, ordered by the storylet's role order.</summary>
public sealed record ContractSet(IReadOnlyList<PositionPlan> Positions);

/// <summary>
/// B-170 T-S2-32 / ARCHITECTURE-V2 section 12.3: builds the one-render beat contract for every rendering position.
/// A position's contract is the storylet's own contract clauses plus the clauses of the outcome branch each check it
/// subjects actually took, the tempo word band, the resolved intensity ceiling, the covert actions it authors, the
/// covert actions it noticed, and the hard boundary rule ids the render must respect. Contracts describe only the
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

            // A5-03: the resolved branch REPLACES the storylet's default action clause. The template's must-include is
            // the attempt as it reads when it succeeds ("Get him alone...", "Ask how she is doing..."), so appending the
            // resolved branch to it told a falls-flat step to do both: land the attempt AND have it land on nobody. The
            // writer followed the success clause and the state recorded the refusal. When this position is the subject
            // of a resolved check, the branch's clauses are the contract; the template's success clause is not issued.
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
                    mustInclude.Add(clause);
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

            // A rendering position that is not the subject of a resolved check keeps the storylet's own contract: it is
            // the other character in the scene, not the actor whose attempt was decided.
            if (resolvedOutcomes.Count == 0)
            {
                foreach (var clause in storylet.Contract.MustInclude)
                {
                    mustInclude.Add(clause);
                }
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
    /// The deterministic contract text a render prompt carries and the <c>DramaContractIssued</c> event records. One
    /// line per clause group, in a fixed order, so two runs of the same plan produce identical text.
    /// </summary>
    public static string Render(BeatContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);

        // Written in words the model can act on. This used to open with a raw agent GUID and render the tempo, the heat
        // ceiling and the boundary rules as internal identifiers ("position 4a3e… | tempo tempo.steady | intensity
        // ceiling 3 | boundaries boundary.no-same-sex"), which carry no instruction. A section of opaque tokens teaches
        // a model to skim the very constraints it is supposed to obey.
        var text = new StringBuilder();
        text.Append("Words: ").Append(contract.WordTarget.Min).Append('-').Append(contract.WordTarget.Max)
            .Append("; ").Append(contract.WordTarget.Min).Append(" is a floor, not a preference.")
            .AppendLine();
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
    /// The actor/perceiver is named from the branch's own facts first and from the storylet's roles only when the beat
    /// has exactly one other principal. Nothing is invented: when the branch carries no fact naming what happened, the
    /// clause falls back to the check's subject and the storylet's action rather than guessing a subject the beat does
    /// not support.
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
        var facts = ReadBranchFacts(branch);
        var successFacts = ReadBranchFacts(successBranch);
        var factTypes = new HashSet<string>(facts.Select(fact => fact.FactType), StringComparer.Ordinal);
        var otherRole = PartnerRole(request.Storylet.Payload, subjectRole, facts);
        var other = otherRole is null ? null : NameOf(request, otherRole);
        var action = ActionClause(successBranch, request.Storylet.Payload);
        var clauses = new List<string>(2);

        if (!lands && BranchWording.IsAttemptClass(check.Class))
        {
            // The headline every non-landing ATTEMPT branch carries: it names who attempts and what the attempt is, so
            // "the attempt lands on nobody" can no longer be satisfied by omitting the attempt.
            clauses.Add($"The attempt IS made and it does not land: {AttemptInstruction(subject, action)}");
        }

        switch (check.Class)
        {
            case OutcomeClass.Perception:
            {
                // A Perception branch decides the perceiver's noticing, not an attempt. The perceiver comes from the
                // branch facts (`noticed{a, b}`: a perceives; `hides-knows{a, b}`: a hides and b is kept unaware),
                // else from the counterpart. The check's subject is the actor being observed when the fact says so -
                // the live wife.conceal case, where Becky hides the evening and Ken is who might notice.
                var perceiverRole = PerceiverRole(request.Storylet.Payload, subjectRole, facts, successFacts);
                var perceiver = perceiverRole is null ? subject : NameOf(request, perceiverRole);
                var subjectIsPerceiver = perceiverRole is null
                    || string.Equals(perceiverRole, subjectRole, StringComparison.Ordinal);
                var observed = subjectIsPerceiver ? other : subject;
                var concealment = HasFact(facts, "hides-knows") || HasFact(successFacts, "hides-knows");

                if (!lands)
                {
                    // Non-landing Perception: the perceiver does NOT notice. When the subject is the one being observed
                    // (a concealment) the concealment holds; when the subject IS the perceiver (a watchful beat) the
                    // moment simply goes unremarked. Never "the attempt goes nowhere": that told the writer the
                    // opposite of what the dice decided, and the verifier then rejected the correct scene.
                    if (subjectIsPerceiver)
                    {
                        clauses.Add(other is null
                            ? $"{subject} does not notice; the moment passes unremarked and nothing about it registers."
                            : $"{subject} does not notice anything about {other}; the moment passes unremarked.");
                    }
                    else if (concealment)
                    {
                        clauses.Add(
                            $"{perceiver} does not notice what {subject} is hiding; the concealment holds and the moment "
                            + "passes unremarked.");
                    }
                    else
                    {
                        clauses.Add(
                            $"{perceiver} does not notice; the moment passes unremarked and nothing about {subject} "
                            + "registers.");
                    }

                    break;
                }

                var knowledge = KnowledgeClause(facts, perceiver, observed);
                if (knowledge is not null)
                {
                    clauses.Add(knowledge);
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
                    clauses.Add(other is not null
                        ? $"{subject} tries to cross the line with {other} and is refused; the advance is made and "
                          + "turned back, and the line is not crossed."
                        : $"{subject} tries to cross the line the beat names and is refused; the advance is made and "
                          + "turned back, and the line is not crossed.");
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
        return new BranchDecision(all, clauses, factTypes);
    }

    /// <summary>
    /// The Perception perceiver's role: the role the branch fact names as the one who perceives, or the counterpart
    /// when no fact names one.
    /// <para>
    /// The perception facts are actor-first (<c>noticed{a, b}</c>: a perceives b; likewise <c>discovered</c>,
    /// <c>suspected</c>, <c>evidence-found</c>, <c>near-discovery</c>). <c>hides-knows{a, b}</c> is the mirror: a knows
    /// and hides it, b is kept unaware, so b is who might notice. The taken branch is read first, then the branch the
    /// beat was trying to reach, because a non-landing branch often records only the refusal (advance-refused) while
    /// the success branch names the perception. When no fact names a perceiver, the counterpart is the one who might
    /// have noticed and the check's subject is the actor being observed; null when the beat has no counterpart at all.
    /// </para>
    /// </summary>
    private static string? PerceiverRole(
        Storylet storylet,
        string subjectRole,
        IReadOnlyList<BranchFact> takenFacts,
        IReadOnlyList<BranchFact> successFacts)
    {
        foreach (var facts in new[] { takenFacts, successFacts })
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
        }

        var counterpart = PartnerRole(storylet, subjectRole, takenFacts);
        return counterpart is not null ? counterpart : PartnerRole(storylet, subjectRole, successFacts);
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
        IReadOnlySet<string> FactTypes);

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
