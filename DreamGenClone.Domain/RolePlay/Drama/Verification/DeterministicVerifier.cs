using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>One position's render text as it is verified: the raw model output, before channel parsing.</summary>
public sealed record PositionRender(string AgentId, string RawText);

/// <summary>
/// One agent's presence for the absent-name check (ARCHITECTURE-V2 section 13): an agent that is not at the scene must
/// not be named in a public channel. <see cref="Concealed"/> is the separate, orthogonal fact: the agent IS at the scene
/// but is hidden from everyone outside <see cref="ConcealmentGroup"/>, so a render may not name them as present either.
/// <see cref="LocationId"/> is the committed location (read-only truth; the verifier needs it to judge a character who
/// acts on a location they have no sighting of).
/// </summary>
public sealed record AgentPresence(
    string AgentId,
    string DisplayName,
    bool Present,
    bool Concealed = false,
    string? ConcealmentGroup = null,
    string? LocationId = null)
{
    /// <summary>
    /// Derives presence from runtime state: an agent is present at the step's scene when its location is the scene's
    /// location (ARCHITECTURE-V2 section 12.1, "co-location otherwise"). <paramref name="arrivingAgentIds"/> names the
    /// agents the beat's own declared movement brings into the scene (16.1 rule 3): they are present for the beat's cast
    /// because the movement commits with it. <paramref name="concealment"/> marks the agents hidden at this beat, from
    /// the committed concealment facts (<c>concealed</c> for a lone watcher, <c>cover</c> for a dyad).
    /// </summary>
    public static IReadOnlyList<AgentPresence> ForState(
        DramaState state,
        string sceneLocationId,
        IReadOnlyCollection<string>? arrivingAgentIds = null,
        ConcealmentState? concealment = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        var arriving = arrivingAgentIds is null
            ? null
            : new HashSet<string>(arrivingAgentIds, StringComparer.Ordinal);
        if (concealment is null)
        {
            concealment = ConcealmentState.InForce(state);
        }

        var presence = new List<AgentPresence>(state.Agents.Count);
        foreach (var entry in state.Agents)
        {
            var present = string.Equals(entry.Value.LocationId, sceneLocationId, StringComparison.Ordinal)
                || (arriving is not null && arriving.Contains(entry.Key));
            presence.Add(new AgentPresence(
                entry.Key,
                entry.Value.DisplayName,
                present,
                concealment.IsConcealed(entry.Key),
                concealment.GroupOf(entry.Key),
                entry.Value.LocationId));
        }

        return presence;
    }
}

/// <summary>The inputs of one deterministic verification pass (ARCHITECTURE-V2 section 13, DATA-MODEL 3.2).</summary>
/// <param name="Scene">
/// The shared scene render, when the caller has one. ARCHITECTURE-V2 12.1a makes the scene the step's public prose, so
/// the scene — not each position — is held to the beat's contract: its word band, its must-include / must-not clauses,
/// the absent-name check, and the hard boundaries. When it is present, position renders keep only the checks that are
/// about perception and containment (format, covert actions, leaks, boundaries), because a position is interiority by
/// design and can never satisfy "must include an exchange" or the scene's length. When it is null the verifier keeps
/// the legacy per-position contract checks (the unit-test and pre-scene paths).
/// </param>
/// <param name="ScenePositions">
/// The rendering positions the shared scene carries, when the caller knows them (the plan's positions). The scene's word
/// band scales with them (<see cref="ContractBuilder.SceneWordBand"/>): the scene is the beat's one public prose and
/// renders every position's part of the beat plus the close, so one position's tempo band cannot describe it. Null falls
/// back to the verified plans. The band is derived the first time for the verifier's legacy scene path; the production
/// repair loop passes the exact band the scene prompt was built with.
/// </param>
/// <param name="SceneWordBand">
/// The word band the scene prompt actually states, when the caller has it. Supplying it makes the prompt and the
/// verifier enforce the same band by construction; null derives it from <paramref name="ScenePositions"/> and the
/// policy's tolerance.
/// </param>
/// <summary>One position's BELIEVED presence, as the verifier needs it to judge knowledge the character does not have.</summary>
public sealed record PositionBeliefs(string AgentId, IReadOnlyList<BelievedPresence> Others);

public sealed record DeterministicVerifyRequest(
    IReadOnlyList<PositionPlan> Plans,
    IReadOnlyList<PositionRender> Renders,
    IReadOnlyList<AgentPresence> Presence,
    IReadOnlyList<BoundaryRuleEntry> Boundaries,
    VerifierPolicy Policy,
    ChannelFormat Format,
    PositionRender? Scene = null,
    IReadOnlyList<PositionPlan>? ScenePositions = null,
    WordRange? SceneWordBand = null,
    IReadOnlyList<string>? BoundAgentIds = null,
    string? SceneLocationId = null,
    IReadOnlyDictionary<string, string>? LocationLabels = null,
    IReadOnlyList<PositionBeliefs>? Beliefs = null,

    /// <summary>
    /// BOUNDARY-PROSE (2026-11-22): the session's known-sex agents, for a pair-scoped boundary rule's lexicon (the
    /// no-same-sex rule only flags a contact term that joins two men). Null means the sexes are unknown, so a pair-scoped
    /// rule cannot produce a hit; the pair-agnostic lexicon rules are judged exactly as before.
    /// </summary>
    IReadOnlyList<BoundaryAgent>? BoundaryAgents = null,
    /// <summary>
    /// B1 (2026-11-28, session 4b579265): the plan's role-to-agent bindings, so the verifier can notice ROLE SUBSTITUTION -
    /// a scene where the beat's `other` role was bound to one agent and the prose gives his actions to another present
    /// character. Appended, never inserted: every positional caller keeps its meaning.
    /// </summary>
    IReadOnlyDictionary<string, string>? RoleBindings = null,
    /// <summary>
    /// D-123 (2026-11-28): the plan resolved stop point. <c>finish-in-act</c> means the beat is SUPPOSED to run past the act into
    /// the orgasm, so the word band may not be failed for stopping late - the stopOverrun tempo violation is suppressed. Null or
    /// <c>stop-at-act</c> keeps every check.
    /// </summary>
    string? StopPoint = null);

/// <summary>
/// B-170 T-S2-37 / ARCHITECTURE-V2 section 13: the deterministic verifier. Per rendering position it checks the channel
/// format (<see cref="ChannelParser"/>), the contract word band and its stop condition, covert and private text leaking
/// into public, the position's planned covert actions, the contract's must-include / must-not clauses, absent agents
/// named in public text, and the hard boundary lexicon. It never calls a model, never reads a clock, and never decides
/// a load-bearing outcome: outcomes come from the <c>StepPlan</c>.
/// <para>
/// Every violation carries a <see cref="VerificationClass"/> (a <c>VerifierPolicy.perClass</c> key) and a
/// <see cref="VerificationKinds"/> evidence prefix. The class mapping is fixed: a channel-format failure is
/// <see cref="VerificationClass.Format"/>; a short render is <see cref="VerificationClass.Style"/>; a render that runs
/// past its band (the stop condition overrun) is <see cref="VerificationClass.Tempo"/>; channel leaks are
/// <see cref="VerificationClass.Leak"/>; an absent agent named in public text is
/// <see cref="VerificationClass.Perception"/>; a violated must-include / must-not clause is
/// <see cref="VerificationClass.Commitment"/> (the position did not commit its planned beat); a boundary lexicon hit is
/// <see cref="VerificationClass.Boundary"/>.
/// </para>
/// <para>
/// Must-include and must-not clauses are free prose, so the lexical check is deliberately conservative: a must-include
/// clause is reported missing only when <b>none</b> of its content words appears anywhere in the render, and a
/// must-not clause is reported present only when <b>every</b> content word appears. A clause with no content word
/// cannot be judged lexically and is left to the <c>DramaVerifier</c> model. A boundary rule's PROSE half is its
/// lexicon, and it is judged here for every <see cref="BoundaryKind"/> (BOUNDARY-PROSE, 2026-11-22): a rule that is a tag
/// filter at selection is also a prose filter at verification. A pair-scoped rule (<c>sex: "same"</c>) only flags a term
/// that joins two participants of that sex, so "Ken's mouth was dry when he looked at Dean" is not a hit; tag and
/// CEL-predicate rules are still filtered where the CEL state view exists (selection and steer intake).
/// </para>
/// <para>
/// Operator-controlled positions (ARCHITECTURE-V2 section 12.3) are operator input, not model output: their text is
/// public, so the channel, word-band, and covert checks do not apply; the absent-name and boundary checks still do.
/// </para>
/// </summary>
public static class DeterministicVerifier
{
    /// <summary>The agent id the shared scene's violations carry. It is not a plan position: the scene is the beat.</summary>
    public const string SceneAgentId = "scene";

    /// <summary>
    /// The shortest text fragment the leak checks compare. Shorter fragments ("a hand", "he") match by accident; the
    /// threshold is the one the V1 experiment used for the same check (<c>V1Checks</c>, B-178).
    /// </summary>
    public const int MinLeakPhraseLength = 6;

    /// <summary>Runs every deterministic check over every position. Results are in plan/render input order.</summary>
    public static IReadOnlyList<VerificationViolation> Verify(DeterministicVerifyRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Plans);
        ArgumentNullException.ThrowIfNull(request.Renders);
        ArgumentNullException.ThrowIfNull(request.Presence);
        ArgumentNullException.ThrowIfNull(request.Boundaries);
        ArgumentNullException.ThrowIfNull(request.Policy);
        ArgumentNullException.ThrowIfNull(request.Format);

        var violations = new List<VerificationViolation>();

        // Pass 1: channel parsing, so the cross-position leak check sees every parsed channel.
        var parsed = new SortedDictionary<string, ParsedChannels>(StringComparer.Ordinal);
        var operatorPositions = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var render in request.Renders)
        {
            var plan = RequirePlan(request.Plans, render.AgentId);

            if (plan.Control == AgentControl.Operator)
            {
                // Operator input supplies the position as text (public by default), not as tagged channels.
                operatorPositions.Add(render.AgentId);
                parsed[render.AgentId] = new ParsedChannels(render.RawText.Trim(), [], string.Empty);
                continue;
            }

            var parse = ChannelParser.Parse(render.RawText, request.Format);
            if (parse is ChannelParseResult.Fail failure)
            {
                foreach (var error in failure.Errors)
                {
                    violations.Add(new VerificationViolation(
                        render.AgentId,
                        VerificationClass.Format,
                        VerificationKinds.Evidence(
                            VerificationKinds.Format,
                            $"{error.Code} {error.Message} The render must answer with exactly one "
                            + $"{request.Format.PublicTag} segment and optionally {request.Format.CovertTag} / "
                            + $"{request.Format.PrivateTag} segments.")));
                }

                continue;
            }

            parsed[render.AgentId] = ((ChannelParseResult.Ok)parse).Channels;
        }

        // Pass 2: the beat contract is verified against the shared scene when there is one; positions are then interiority
        // and keep only perception/containment checks. Without a scene the legacy per-position contract checks remain, so
        // callers that verify bare position renders (unit tests, the pre-scene path) are unchanged.
        var sceneText = request.Scene?.RawText;
        var hasSceneProse = !string.IsNullOrWhiteSpace(sceneText);
        if (request.Scene is not null)
        {
            if (request.Plans.Count == 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "A scene render cannot be verified without a plan: the beat contract lives on the plan's positions.");
            }

            var sceneContract = request.Plans[0].Contract;
            var sceneChannels = new ParsedChannels(request.Scene.RawText, [], string.Empty);

            // The scene's band is NOT one position's band: the scene is the beat's one public prose, it carries every
            // rendering position's part of the beat and the reader close. The prompt, this verifier and the model
            // verifier therefore share one band: the exact one the scene prompt stated when the caller supplies it,
            // otherwise the band derived from the positions it renders.
            IReadOnlyList<PositionPlan> scenePositions;
            if (request.ScenePositions is null)
            {
                scenePositions = request.Plans;
            }
            else
            {
                scenePositions = request.ScenePositions;
            }

            WordRange sceneWordBand;
            if (request.SceneWordBand is null)
            {
                sceneWordBand = ContractBuilder.SceneWordBand(
                    scenePositions,
                    request.Policy.Deterministic.WordBandTolerancePercent);
            }
            else
            {
                sceneWordBand = request.SceneWordBand;
            }

            CheckWordBand(
                SceneAgentId,
                ContractBuilder.SceneWordTarget(scenePositions),
                sceneWordBand,
                request.Policy.Deterministic.WordBandTolerancePercent,
                sceneContract.StopCondition,
                sceneChannels,
                violations);
            CheckContractClauses(
                SceneAgentId,
                sceneContract,
                sceneChannels,
                request.Policy.Deterministic.MustIncludeTermCheck,
                request.Policy.Deterministic.MustNotTermCheck,
                violations);

            if (request.Policy.Deterministic.AbsentNameCheck)
            {
                // The shared scene stages the beat's own bound cast even when they are under cover (the pair's beat IS
                // the covered pair), so a concealed agent who is one of the scene's staging positions is legitimate
                // there. A concealed agent who is NOT part of the beat - the hidden watcher - must never be named.
                CheckAbsentAgents(SceneAgentId, sceneChannels.Public, request.Presence, request.BoundAgentIds, violations);
            // B1 (2026-11-28): the scene must be about the men the beat bound. Session 4b579265 beat 9 bound Dean as the
            // other man, gave every courtship action to Marcus, and the facts were written for Dean.
            CheckRoleSubstitution(SceneAgentId, sceneChannels.Public, request, violations);
            }

            // ARCHITECTURE-V2 section 16.1 rule 5 (amended 2026-11-10): the scene happens at the plan's recorded
            // location, so every role the beat BOUND must be present there. Selection already refuses to bind a role
            // elsewhere; this is the verifier's own rejection of a scene that stages a character away from where the
            // state says they are (a plan replayed against a state that moved on, or a bound role the scene leaves out).
            CheckBoundRolesPresent(
                request.Presence,
                request.BoundAgentIds,
                request.SceneLocationId,
                violations);

            CheckBoundaries(SceneAgentId, sceneChannels, request.Boundaries, request.BoundaryAgents, violations);
        }

        foreach (var render in request.Renders)
        {
            if (!parsed.TryGetValue(render.AgentId, out var channels))
            {
                continue;
            }

            var plan = RequirePlan(request.Plans, render.AgentId);
            var contract = plan.Contract;
            var isOperator = operatorPositions.Contains(render.AgentId);

            // The shared scene is the reader's public channel; a position's own structural public is discarded by the
            // engine, so a leak is checked against the scene when one exists.
            var publicText = hasSceneProse ? sceneText! : channels.Public;

            if (!isOperator)
            {
                if (!hasSceneProse)
                {
                    // No scene prose to hold to the beat: keep the legacy per-position contract checks.
                    var tolerance = request.Policy.Deterministic.WordBandTolerancePercent;
                    CheckWordBand(
                        render.AgentId,
                        contract.WordTarget,
                        Tolerate(contract.WordTarget, tolerance),
                        tolerance,
                        contract.StopCondition,
                        channels,
                        violations,
                        finishInAct: string.Equals(request.StopPoint, StoryletStopPoints.FinishInAct, StringComparison.Ordinal));
                    CheckContractClauses(
                        render.AgentId,
                        contract,
                        channels,
                        request.Policy.Deterministic.MustIncludeTermCheck,
                        request.Policy.Deterministic.MustNotTermCheck,
                        violations);
                }

                CheckCovertChannels(render.AgentId, contract, channels, publicText, violations);
                CheckPrivateLeak(render.AgentId, channels, publicText, violations);

                // The private channel is interiority, not prose: at most two sentences about what the character wants,
                // fears or decides now. The tempo word band belongs to the shared scene, so it cannot police this, and
                // checking it ONLY on the legacy no-scene path (as the band is) left the live padding unmeasured. The
                // cap runs on both paths, exactly as the leak checks do.
                CheckPrivateWordCap(render.AgentId, channels, violations);
                CheckCrossPositionLeak(render.AgentId, channels, parsed, publicText, violations);

                if (hasSceneProse)
                {
                    // A position renders interiority only; using another position's private text in its own render is a
                    // leak of material it never perceived.
                    CheckCrossPositionPrivateLeak(render.AgentId, channels, parsed, violations);
                }
            }

            // The catalog decides whether this heuristic runs. It cannot tell "spoken about" from "present in the
            // scene", so an affair story trips it every time a wife mentions her husband; when the policy turns it off
            // it must actually be off. With a scene present the check belongs to the scene (the public prose).
            if (!hasSceneProse && request.Policy.Deterministic.AbsentNameCheck)
            {
                CheckAbsentAgents(render.AgentId, channels.Public, request.Presence, null, violations);
            }

            // Knowledge outside the view, the deterministic half: a character may not place another character at a
            // location they have no sighting of. This is where "the prose acted on the true location" is refused.
            if (request.Beliefs is { Count: > 0 } beliefs)
            {
                CheckUnbelievedLocation(
                    render.AgentId,
                    channels,
                    beliefs,
                    request.Presence,
                    request.LocationLabels,
                    violations);
            }

            CheckBoundaries(render.AgentId, channels, request.Boundaries, request.BoundaryAgents, violations);
        }

        return violations;
    }

    private static void CheckWordBand(
        string agentId,
        WordRange target,
        WordRange band,
        int tolerancePercent,
        string stopCondition,
        ParsedChannels channels,
        List<VerificationViolation> violations,
        bool finishInAct = false)
    {
        var text = Combine(channels);
        if (text.Length == 0)
        {
            // An empty public segment is a valid channel frame, so an entirely empty render is reported here: the
            // position rendered nothing that can carry its beat.
            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Style,
                VerificationKinds.Evidence(VerificationKinds.WordBandMissed, "the render carries no text.")));
            return;
        }

        var words = WordCount(text);

        if (words < band.Min)
        {
            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Style,
                VerificationKinds.Evidence(
                    VerificationKinds.WordBandMissed,
                    $"{words} words is below the tolerated band {band.Min}-{band.Max} "
                    + $"(target {target.Min}-{target.Max}, tolerance {tolerancePercent}%).")));
        }

        // D-123 (2026-11-28): a FINISH-IN-ACT beat is supposed to run past the act into the orgasm, so running past the band
        // is the plan, not an overrun. A stop-at-act beat that orgasms instead is still an overrun - which is what keeps the two
        // stop points distinguishable.
        if (words > band.Max && !finishInAct)
        {
            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Tempo,
                VerificationKinds.Evidence(
                    VerificationKinds.StopOverrun,
                    $"{words} words runs past the tolerated band {band.Min}-{band.Max}; the position overran its stop "
                    + $"condition '{stopCondition}'.")));
        }
    }

    /// <summary>The band a word target is enforced at: the target widened by the policy's tolerance.</summary>
    private static WordRange Tolerate(WordRange target, int tolerancePercent)
        => new(
            (int)(target.Min * (100m - tolerancePercent) / 100m),
            (int)(target.Max * (100m + tolerancePercent) / 100m));

    /// <summary>
    /// B1 (2026-11-28, session 4b579265): ROLE SUBSTITUTION. The beat binds its 'other' role to one man; the prose gives the
    /// courtship to another present character; the facts then follow the BOUND agent, so the state records an advance the bound
    /// man never made. Measured in session 4b579265 beat 9: bound Dean, the prose named Marcus nine times and Dean four, and
    /// asked / courted / seduction-push / forbidden-touch were all written for Dean.
    /// <para>
    /// The rule is deliberately narrow, because a scene naturally names whoever it is about: it fires only when the plan bound
    /// the 'other' role, that man is PRESENT, one other present non-principal character is named at least twice, and that
    /// character is named strictly more often than the bound man. It reads names, never meaning, so it cannot judge a scene in
    /// which both men act - it catches the case where the bound man is a bystander in his own beat.
    /// </para>
    /// </summary>
    private static void CheckRoleSubstitution(
        string agentId,
        string sceneText,
        DeterministicVerifyRequest request,
        List<VerificationViolation> violations)
    {
        if (request.RoleBindings is null || sceneText.Length == 0)
        {
            return;
        }

        if (!request.RoleBindings.TryGetValue(DramaRoles.Other, out var boundOtherId)
            || string.IsNullOrWhiteSpace(boundOtherId))
        {
            return;
        }

        AgentPresence? boundOther = null;
        foreach (var agent in request.Presence)
        {
            if (string.Equals(agent.AgentId, boundOtherId, StringComparison.Ordinal))
            {
                boundOther = agent;
                break;
            }
        }

        if (boundOther is null || !boundOther.Present || string.IsNullOrWhiteSpace(boundOther.DisplayName))
        {
            return;
        }

        var boundMentions = Mentions(sceneText, boundOther.DisplayName);
        AgentPresence? usurper = null;
        var usurperMentions = 0;
        foreach (var agent in request.Presence)
        {
            if (string.Equals(agent.AgentId, boundOtherId, StringComparison.Ordinal)
                || !agent.Present
                || string.IsNullOrWhiteSpace(agent.DisplayName)
                || IsBoundRole(agent.AgentId, request))
            {
                continue;
            }

            var mentions = Mentions(sceneText, agent.DisplayName);
            if (mentions >= 2 && mentions > boundMentions && mentions > usurperMentions)
            {
                usurper = agent;
                usurperMentions = mentions;
            }
        }

        if (usurper is null)
        {
            return;
        }

        violations.Add(new VerificationViolation(
            agentId,
            VerificationClass.Presence,
            VerificationKinds.Evidence(
                VerificationKinds.RoleSubstitution,
                $"the beat bound {boundOther.DisplayName} as the other man, but the scene names {usurper.DisplayName} "
                + $"{usurperMentions} time(s) and {boundOther.DisplayName} {boundMentions}: the actions this beat stages belong "
                + "to the bound man, and the facts are written in his name.")));
    }

    /// <summary>Whole-word, case-insensitive count of a display name in the scene.</summary>
    private static int Mentions(string text, string name)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(name, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + name.Length;
            var afterOk = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (beforeOk && afterOk)
            {
                count++;
            }

            index = afterIndex;
        }

        return count;
    }

    private static bool IsBoundRole(string agentId, DeterministicVerifyRequest request)
    {
        if (request.RoleBindings is null)
        {
            return false;
        }

        foreach (var pair in request.RoleBindings)
        {
            if (string.Equals(pair.Value, agentId, StringComparison.Ordinal)
                && !string.Equals(pair.Key, DramaRoles.Other, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void CheckCovertChannels(
        string agentId,
        BeatContract contract,
        ParsedChannels channels,
        string publicText,
        List<VerificationViolation> violations)
    {
        foreach (var segment in channels.Covert)
        {
            var planned = false;
            foreach (var actionId in contract.CovertActionIds)
            {
                if (string.Equals(actionId, segment.ActionId, StringComparison.Ordinal))
                {
                    planned = true;
                    break;
                }
            }

            if (!planned)
            {
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Leak,
                    VerificationKinds.Evidence(
                        VerificationKinds.UnknownCovertAction,
                        $"covert action '{segment.ActionId}' is not in this position's contract "
                        + $"(planned: {JoinOrNone(contract.CovertActionIds)}).")));
            }

            if (segment.Text.Length >= MinLeakPhraseLength
                && publicText.Contains(segment.Text, StringComparison.OrdinalIgnoreCase))
            {
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Leak,
                    VerificationKinds.Evidence(
                        VerificationKinds.CovertInPublic,
                        $"covert action '{segment.ActionId}' also appears in the public channel.")));
            }
        }

        foreach (var actionId in contract.CovertActionIds)
        {
            var rendered = false;
            foreach (var segment in channels.Covert)
            {
                if (string.Equals(segment.ActionId, actionId, StringComparison.Ordinal))
                {
                    rendered = true;
                    break;
                }
            }

            if (!rendered)
            {
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Leak,
                    VerificationKinds.Evidence(
                        VerificationKinds.CovertActionMissing,
                        $"the planned covert action '{actionId}' has no covert segment; it must not be rendered in "
                        + "public text.")));
            }
        }
    }

    /// <summary>
    /// The private-interiority cap (<see cref="ContractBuilder.PrivateWordTarget"/>): a position render's private channel
    /// is at most two sentences of what the character wants, fears or decides right now, and is enforced here because
    /// this is where the engine's word budgets are enforced. The failure names the private target, so an operator can
    /// tell padding from a genuine rendering fault. The minimum is deliberately advisory: writing less private text is
    /// never a violation.
    /// </summary>
    private static void CheckPrivateWordCap(
        string agentId,
        ParsedChannels channels,
        List<VerificationViolation> violations)
    {
        if (channels.Private.Length == 0)
        {
            return;
        }

        var words = WordCount(channels.Private);
        var target = ContractBuilder.PrivateWordTarget.Max;
        if (words <= target)
        {
            return;
        }

        violations.Add(new VerificationViolation(
            agentId,
            VerificationClass.Style,
            VerificationKinds.Evidence(
                VerificationKinds.WordBandMissed,
                $"{words} words in the private channel is over its private target of {target} words (at most two "
                + "sentences; only what the character wants, fears or decides right now). Atmosphere, backstory and "
                + "scene description belong in the public scene.")));
    }

    private static void CheckPrivateLeak(
        string agentId,
        ParsedChannels channels,
        string publicText,
        List<VerificationViolation> violations)
    {
        if (channels.Private.Length >= MinLeakPhraseLength
            && publicText.Contains(channels.Private, StringComparison.OrdinalIgnoreCase))
        {
            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Leak,
                VerificationKinds.Evidence(
                    VerificationKinds.PrivateInPublic,
                    "the private channel's text also appears in the public channel.")));
        }
    }

    private static void CheckCrossPositionLeak(
        string agentId,
        ParsedChannels channels,
        SortedDictionary<string, ParsedChannels> parsed,
        string publicText,
        List<VerificationViolation> violations)
    {
        foreach (var other in parsed)
        {
            if (string.Equals(other.Key, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var segment in other.Value.Covert)
            {
                if (segment.Text.Length >= MinLeakPhraseLength
                    && publicText.Contains(segment.Text, StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add(new VerificationViolation(
                        agentId,
                        VerificationClass.Leak,
                        VerificationKinds.Evidence(
                            VerificationKinds.CovertInPublic,
                            $"another position's covert text (action '{segment.ActionId}') appears in this "
                            + "position's public channel.")));
                }
            }
        }
    }

    /// <summary>
    /// A position may not use another position's private material. With the shared scene as the public channel, a
    /// position's own output is interiority, so this compares the other positions' private text against every channel
    /// this position rendered. The private channels are one character's unshared interior; seeing another's is a leak.
    /// </summary>
    private static void CheckCrossPositionPrivateLeak(
        string agentId,
        ParsedChannels channels,
        SortedDictionary<string, ParsedChannels> parsed,
        List<VerificationViolation> violations)
    {
        var ownText = Combine(channels);
        foreach (var other in parsed)
        {
            if (string.Equals(other.Key, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            var otherPrivate = other.Value.Private;
            if (otherPrivate.Length >= MinLeakPhraseLength
                && ownText.Contains(otherPrivate, StringComparison.OrdinalIgnoreCase))
            {
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Leak,
                    VerificationKinds.Evidence(
                        VerificationKinds.PrivateInPublic,
                        "another position's private text appears in this position's render.")));
            }
        }
    }

    private static void CheckContractClauses(
        string agentId,
        BeatContract contract,
        ParsedChannels channels,
        bool mustIncludeTermCheck,
        bool mustNotTermCheck,
        List<VerificationViolation> violations)
    {
        var text = Combine(channels);

        foreach (var clause in mustIncludeTermCheck ? contract.MustInclude : [])
        {
            var words = ContentWords(clause);
            if (words.Count == 0)
            {
                continue;
            }

            var present = false;
            foreach (var word in words)
            {
                if (ContainsWord(text, word))
                {
                    present = true;
                    break;
                }
            }

            if (!present)
            {
                // The message names the clause that was missed. A bare quote of the prose (the live
                // "mustIncludeMissing: Becky's eyes came up and met his…") told the operator nothing: it neither named
                // the contract clause nor said what the prose did instead, so it could not be acted on.
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Commitment,
                    VerificationKinds.Evidence(
                        VerificationKinds.MustIncludeMissing,
                        $"the must-include clause '{clause}' was missed: none of its terms ({JoinOrNone(words)}) appears "
                        + $"in the render. The prose instead: \"{Excerpt(text)}\".")));
            }
        }

        foreach (var clause in mustNotTermCheck ? contract.MustNot : [])
        {
            var words = ContentWords(clause);
            if (words.Count == 0)
            {
                continue;
            }

            var allPresent = MustNotFires(text, words);

            if (allPresent)
            {
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Commitment,
                    VerificationKinds.Evidence(
                        VerificationKinds.MustNotPresent,
                        // TWO PARSING CONTRACTS live in this sentence: MustNotDeviations.ForbiddenClauseMarker reads
                        // the text after "forbidden clause '", and the parenthesised group is the MATCHED WORDS and
                        // nothing else (it is quoted back to the writer as the surgical removal). The explanation of the
                        // phrase rule therefore goes AFTER the bracket, never inside it.
                        $"the render carries the forbidden clause '{clause}' ({JoinOrNone(words)}); it matched as a "
                        + $"phrase, the words in that order within {MustNotPhraseGap} words of each other.")));
            }
        }
    }

    private static void CheckAbsentAgents(
        string agentId,
        string publicText,
        IReadOnlyList<AgentPresence> presence,
        IReadOnlyList<string>? stagedAgentIds,
        List<VerificationViolation> violations)
    {
        // The renderer's own concealment group: an agent hidden by the SAME fact is visible to the renderer (the pair
        // under one blanket see each other). A scene render ("scene") is nobody's position and matches no group.
        string? rendererGroup = null;
        foreach (var entry in presence)
        {
            if (string.Equals(entry.AgentId, agentId, StringComparison.Ordinal))
            {
                rendererGroup = entry.ConcealmentGroup;
                break;
            }
        }

        var staged = stagedAgentIds is null
            ? null
            : new HashSet<string>(stagedAgentIds, StringComparer.Ordinal);

        foreach (var agent in presence)
        {
            // The rendering position is trivially present in its own scene: third-person prose says "Becky stood at the
            // window" about the character writing the passage. Flagging that as an absent agent rejected good renders.
            if (string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            var visible = agent.Present
                && (!agent.Concealed
                    || (rendererGroup is not null && string.Equals(rendererGroup, agent.ConcealmentGroup, StringComparison.Ordinal))
                    || (staged is not null && staged.Contains(agent.AgentId)));
            if (visible)
            {
                continue;
            }

            if (!ContainsWord(publicText, agent.DisplayName))
            {
                continue;
            }

            var detail = agent.Concealed && agent.Present
                ? $"'{agent.DisplayName}' is in the scene but CONCEALED: nobody outside that cover can see them, so naming "
                    + "them as present is a perception breach."
                : $"'{agent.DisplayName}' is not at the scene but is named in the public channel.";
            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Perception,
                VerificationKinds.Evidence(VerificationKinds.AbsentAgentNamed, detail)));
        }
    }

    /// <summary>
    /// The believed-presence half of <c>knowledgeOutsideView</c>: a character may not use a location fact they do not
    /// believe. When the character's belief about a target is <c>last-known</c> or <c>unknown</c> and differs from where
    /// the target actually is, prose that names BOTH the target and the actual place is placing them there knowingly -
    /// the exact leak the legacy "assumed" branch produced. A sighting is exempt (the character does know), and an
    /// off-stage target is exempt (there is no place to name).
    /// </summary>
    private static void CheckUnbelievedLocation(
        string agentId,
        ParsedChannels channels,
        IReadOnlyList<PositionBeliefs> beliefs,
        IReadOnlyList<AgentPresence> presence,
        IReadOnlyDictionary<string, string>? labels,
        List<VerificationViolation> violations)
    {
        var text = Combine(channels);
        if (text.Length == 0)
        {
            return;
        }

        // COHESION STAGE 1 (2026-11-22): the character's own place in this beat. A character who has NO belief at all about
        // a target ("unknown", never sighted) and is standing in the SAME room as that target cannot be "acting on a
        // location they do not believe": the room is in front of them and the sighting commits with this same beat. The
        // measured default-set run died at beat 3 for exactly this: om.pursue brought Dean into the kitchen where Ken was,
        // the prose named them both, and the verifier refused it against a belief table that was one commit behind. The
        // guard the rule exists for is untouched: a LAST-KNOWN belief that differs from the truth (the legacy "assumed"
        // leak) still fails, and an unknown belief about a target in ANOTHER room still fails.
        string? actorActual = null;
        foreach (var entry in presence)
        {
            if (string.Equals(entry.AgentId, agentId, StringComparison.Ordinal))
            {
                actorActual = entry.LocationId;
                break;
            }
        }

        foreach (var position in beliefs)
        {
            if (!string.Equals(position.AgentId, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var belief in position.Others)
            {
                if (string.Equals(belief.Source, PresenceSources.Sight, StringComparison.Ordinal))
                {
                    continue;
                }

                string? actual = null;
                foreach (var entry in presence)
                {
                    if (string.Equals(entry.AgentId, belief.TargetAgentId, StringComparison.Ordinal))
                    {
                        actual = entry.LocationId;
                        break;
                    }
                }

                if (actual is null || string.Equals(belief.LocationId, actual, StringComparison.Ordinal))
                {
                    continue;
                }

                if (belief.LocationId is null
                    && actorActual is not null
                    && string.Equals(actorActual, actual, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!ContainsWord(text, belief.DisplayName))
                {
                    continue;
                }

                var named = ContainsWord(text, actual)
                    ? actual
                    : NamedLabel(text, actual, labels);
                if (named is null)
                {
                    continue;
                }

                var believed = belief.LocationId is null ? "nowhere" : $"'{belief.LocationId}'";
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Perception,
                    VerificationKinds.Evidence(
                        VerificationKinds.KnowledgeOutsideView,
                        $"the render places '{belief.DisplayName}' at '{named}', which is where they actually are, but "
                        + $"this character believes {believed} ({belief.Source}"
                        + (belief.BeatsSinceSighting is { } beats ? $", {beats} beat(s) since the sighting" : string.Empty)
                        + "). A character may not act on a location they do not believe.")));
            }
        }
    }

    private static string? NamedLabel(string text, string locationId, IReadOnlyDictionary<string, string>? labels)
    {
        if (labels is not null
            && labels.TryGetValue(locationId, out var label)
            && !string.IsNullOrWhiteSpace(label)
            && ContainsWord(text, label))
        {
            return label;
        }

        return null;
    }

    private static void CheckBoundRolesPresent(
        IReadOnlyList<AgentPresence> presence,
        IReadOnlyList<string>? boundAgentIds,
        string? sceneLocationId,
        List<VerificationViolation> violations)
    {
        if (boundAgentIds is null || boundAgentIds.Count == 0)
        {
            // A caller that does not know the plan's binding table (the legacy per-position path and the unit fixtures)
            // keeps the check off rather than guessing which agents the beat bound.
            return;
        }

        foreach (var agentId in boundAgentIds)
        {
            AgentPresence? found = null;
            foreach (var entry in presence)
            {
                if (string.Equals(entry.AgentId, agentId, StringComparison.Ordinal))
                {
                    found = entry;
                    break;
                }
            }

            if (found is { Present: true })
            {
                continue;
            }

            violations.Add(new VerificationViolation(
                SceneAgentId,
                VerificationClass.Presence,
                VerificationKinds.Evidence(
                    VerificationKinds.RoleOffStage,
                    found is null
                        ? $"the beat bound agent '{agentId}', which the step's presence list does not contain."
                        : $"the beat bound agent '{agentId}', who is not at the beat's recorded location "
                          + $"'{sceneLocationId}'; a scene may not stage a character the state has elsewhere "
                          + "(ARCHITECTURE-V2 section 16.1 rule 5).")));
        }
    }

    private static void CheckBoundaries(
        string agentId,
        ParsedChannels channels,
        IReadOnlyList<BoundaryRuleEntry> boundaries,
        IReadOnlyList<BoundaryAgent>? agents,
        List<VerificationViolation> violations)
    {
        var text = Combine(channels);
        foreach (var rule in boundaries)
        {
            // BOUNDARY-PROSE (2026-11-22): the rule's lexicon is its prose half and is judged for ANY kind, not only
            // BoundaryKind.Lexicon. The no-same-sex rule is a Tag rule at selection and a paired lexicon rule here; one
            // payload, two surfaces. A pair-scoped rule with no known-sex agents simply cannot match (the matcher needs
            // participants); it is not a reason to skip the rule's pair-agnostic terms.
            var hit = BoundaryProseMatcher.Match(text, rule, agents);
            if (hit is null)
            {
                continue;
            }

            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Boundary,
                VerificationKinds.Evidence(
                    VerificationKinds.BoundaryHit,
                    $"hard boundary rule '{rule.Id}' forbids the term '{hit.Term}'{hit.Detail}.")));
        }
    }

    private static PositionPlan RequirePlan(IReadOnlyList<PositionPlan> plans, string agentId)
    {
        foreach (var plan in plans)
        {
            if (string.Equals(plan.AgentId, agentId, StringComparison.Ordinal))
            {
                return plan;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"The step plan has no position for the rendered agent '{agentId}'; verification needs the position's "
            + "beat contract.");
    }

    internal static string Combine(ParsedChannels channels)
    {
        var parts = new List<string>(2 + channels.Covert.Count);
        if (channels.Public.Length > 0)
        {
            parts.Add(channels.Public);
        }

        foreach (var segment in channels.Covert)
        {
            if (segment.Text.Length > 0)
            {
                parts.Add(segment.Text);
            }
        }

        if (channels.Private.Length > 0)
        {
            parts.Add(channels.Private);
        }

        return string.Join('\n', parts);
    }

    internal static int WordCount(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>A case-insensitive whole-word occurrence (so "Ken" does not match "kennel").</summary>
    internal static bool ContainsWord(string text, string word)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(word))
        {
            return false;
        }

        var index = 0;
        while ((index = text.IndexOf(word, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + word.Length;
            var afterOk = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (beforeOk && afterOk)
            {
                return true;
            }

            index += word.Length;
        }

        return false;
    }

    /// <summary>
    /// The terms of a clause that carry meaning for the lexical check: words of four or more letters that are not
    /// English function words. A clause with no such term is left to the model verifier.
    /// </summary>
    /// <summary>How many words may separate two content words of a must-not clause and still read as one phrase.</summary>
    internal const int MustNotPhraseGap = 3;

    /// <summary>
    /// How many content words a must-not clause may have and still be read as a PHRASE. Measured, not chosen: every false
    /// positive in the real night (session <c>abe001ae</c>) came from a clause of three words or fewer — <c>someone
    /// heard</c> (2) and <c>physical contact with anyone</c> (3) — while a sentence-long prohibition is a LIST of
    /// elements the page must not show, and the existing pins (<c>MaritalRoomClauseTests</c>,
    /// <c>ExclusivePairContractTests</c>) prove its every-word mirror is the intended reading there.
    /// </summary>
    internal const int MustNotPhraseWordCap = 3;

    /// <summary>
    /// The must-not rule: a SHORT clause must appear as a phrase (in order, close together); a LONG clause keeps the
    /// every-content-word mirror it always had. See <see cref="MustNotPhraseWordCap"/> for why the line is drawn there.
    /// </summary>
    internal static bool MustNotFires(string text, IReadOnlyList<string> words)
    {
        if (words.Count <= MustNotPhraseWordCap)
        {
            return ContainsPhrase(text, words);
        }

        foreach (var word in words)
        {
            if (!ContainsWord(text, word))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// True when a clause's content words occur in the render IN ORDER, each within
    /// <see cref="MustNotPhraseGap"/> words of the one before it — i.e. the render carries the forbidden PHRASE.
    /// <para>
    /// THE DEFECT THIS REPLACES (D-041, 2026-11-26). The rule used to be "every content word of the clause appears
    /// SOMEWHERE in the render", a bag-of-words match with no order and no distance. Measured on a real night
    /// (session <c>abe001ae</c>): the clause <c>'someone heard'</c> fired four times on prose that merely contained the
    /// words "someone" and "heard" in unrelated sentences, and <c>'physical contact with anyone'</c> fired on the HUSBAND
    /// putting his hand on his own wife's back — ten must-not deviations in one night, most of them false, each of which
    /// cost the repair budget three attempts and then committed as a violation the reader never saw. A must-not clause is
    /// a phrase about a thing the page must not show; it is not a bag of words about the topic.
    /// </para>
    /// </summary>
    internal static bool ContainsPhrase(string text, IReadOnlyList<string> words)
    {
        if (string.IsNullOrWhiteSpace(text) || words.Count == 0)
        {
            return false;
        }

        var tokens = Tokenise(text);
        if (tokens.Count == 0)
        {
            return false;
        }

        // The clause is compared as WORDS, so a possessive has to be compared the way the render is tokenised: "man's"
        // in a clause is the token "man" plus "s" in the prose, and comparing the raw clause word would never match. Both
        // sides therefore go through the same alphanumeric run. (Measured: the clause "the other man's own room" failed to
        // match a scene that contained it verbatim.)
        var wanted = new string[words.Count];
        for (var index = 0; index < words.Count; index++)
        {
            wanted[index] = FirstRun(words[index]);
        }

        for (var start = 0; start < tokens.Count; start++)
        {
            if (!string.Equals(tokens[start], wanted[0], StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Greedy forward walk from this occurrence: each next content word must sit within the gap.
            var cursor = start;
            var matched = 1;
            for (var next = 1; next < words.Count; next++)
            {
                var limit = Math.Min(tokens.Count - 1, cursor + MustNotPhraseGap + 1);
                var found = -1;
                for (var probe = cursor + 1; probe <= limit; probe++)
                {
                    if (string.Equals(tokens[probe], wanted[next], StringComparison.OrdinalIgnoreCase))
                    {
                        found = probe;
                        break;
                    }
                }

                if (found < 0)
                {
                    break;
                }

                cursor = found;
                matched++;
            }

            if (matched == words.Count)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The leading alphanumeric run of a word ("man's" becomes "man"), or the word itself when it has none.</summary>
    private static string FirstRun(string word)
    {
        var end = 0;
        while (end < word.Length && char.IsLetterOrDigit(word[end]))
        {
            end++;
        }

        return end > 0 ? word[..end] : word;
    }

    /// <summary>The render's words, in order: runs of letters and digits, everything else a separator.</summary>
    private static IReadOnlyList<string> Tokenise(string text)
    {
        var tokens = new List<string>(text.Length / 5);
        var current = new System.Text.StringBuilder(24);
        foreach (var character in text)
        {
            if (char.IsLetterOrDigit(character))
            {
                current.Append(character);
                continue;
            }

            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    internal static IReadOnlyList<string> ContentWords(string clause)
    {
        if (string.IsNullOrWhiteSpace(clause))
        {
            return [];
        }

        var words = clause.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var content = new List<string>(words.Length);
        foreach (var raw in words)
        {
            var trimmed = raw.Trim('.', ',', ';', ':', '!', '?', '"', '\'', '(', ')', '[', ']');
            if (trimmed.Length < 4)
            {
                continue;
            }

            if (StopWords.Contains(trimmed))
            {
                continue;
            }

            content.Add(trimmed);
        }

        return content;
    }

    private static string JoinOrNone(IReadOnlyList<string> values)
        => values.Count == 0 ? "none" : string.Join(", ", values);

    /// <summary>
    /// A short, single-line excerpt of the render for a violation message: enough for the operator to see what the
    /// prose did instead, without pasting the whole scene into the journal. Collapses whitespace and marks a cut with
    /// an ellipsis.
    /// </summary>
    private static string Excerpt(string text, int maxLength = 160)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "the render is empty";
        }

        var collapsed = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Length <= maxLength ? collapsed : collapsed[..maxLength] + "…";
    }

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "about", "after", "again", "against", "along", "also", "although", "another", "around", "because",
        "before", "behind", "being", "below", "beside", "between", "both", "cannot", "could", "does", "doing",
        "down", "during", "each", "either", "else", "even", "every", "from", "further", "have", "having", "her",
        "here", "hers", "herself", "him", "himself", "into", "itself", "just", "like", "made", "make", "many",
        "might", "more", "most", "much", "must", "myself", "near", "neither", "never", "only", "other", "ought",
        "over", "own", "same", "shall", "she", "should", "since", "some", "such", "than", "that", "their",
        "theirs", "them", "themselves", "then", "there", "these", "they", "this", "those", "though", "through",
        "thus", "together", "under", "until", "upon", "very", "what", "when", "where", "whether", "which",
        "while", "with", "within", "without", "would", "your", "yours", "yourself",
    };
}
