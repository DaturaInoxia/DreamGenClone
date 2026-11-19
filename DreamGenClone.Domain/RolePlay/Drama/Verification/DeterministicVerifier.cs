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
/// not be named in a public channel.
/// </summary>
public sealed record AgentPresence(string AgentId, string DisplayName, bool Present)
{
    /// <summary>
    /// Derives presence from runtime state: an agent is present at the step's scene when its location is the scene's
    /// location (ARCHITECTURE-V2 section 12.1, "co-location otherwise"). <paramref name="arrivingAgentIds"/> names the
    /// agents the beat's own declared movement brings into the scene (16.1 rule 3): they are present for the beat's cast
    /// because the movement commits with it.
    /// </summary>
    public static IReadOnlyList<AgentPresence> ForState(
        DramaState state,
        string sceneLocationId,
        IReadOnlyCollection<string>? arrivingAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        var arriving = arrivingAgentIds is null
            ? null
            : new HashSet<string>(arrivingAgentIds, StringComparer.Ordinal);

        var presence = new List<AgentPresence>(state.Agents.Count);
        foreach (var entry in state.Agents)
        {
            var present = string.Equals(entry.Value.LocationId, sceneLocationId, StringComparison.Ordinal)
                || (arriving is not null && arriving.Contains(entry.Key));
            presence.Add(new AgentPresence(entry.Key, entry.Value.DisplayName, present));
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
    string? SceneLocationId = null);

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
/// cannot be judged lexically and is left to the <c>DramaVerifier</c> model. Boundary rules are checked in their
/// lexicon form here; tag and CEL-predicate rules are filtered where the CEL state view exists (selection and steer
/// intake) and by the model for the rendered prose.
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
                CheckAbsentAgents(SceneAgentId, sceneChannels.Public, request.Presence, violations);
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

            CheckBoundaries(SceneAgentId, sceneChannels, request.Boundaries, violations);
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
                        violations);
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
                CheckAbsentAgents(render.AgentId, channels.Public, request.Presence, violations);
            }

            CheckBoundaries(render.AgentId, channels, request.Boundaries, violations);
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
        List<VerificationViolation> violations)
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

        if (words > band.Max)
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

            var allPresent = true;
            foreach (var word in words)
            {
                if (!ContainsWord(text, word))
                {
                    allPresent = false;
                    break;
                }
            }

            if (allPresent)
            {
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Commitment,
                    VerificationKinds.Evidence(
                        VerificationKinds.MustNotPresent,
                        $"the render carries every term of the forbidden clause '{clause}' "
                        + $"({JoinOrNone(words)}).")));
            }
        }
    }

    private static void CheckAbsentAgents(
        string agentId,
        string publicText,
        IReadOnlyList<AgentPresence> presence,
        List<VerificationViolation> violations)
    {
        foreach (var agent in presence)
        {
            // The rendering position is trivially present in its own scene: third-person prose says "Becky stood at the
            // window" about the character writing the passage. Flagging that as an absent agent rejected good renders.
            if (agent.Present || string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            if (ContainsWord(publicText, agent.DisplayName))
            {
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Perception,
                    VerificationKinds.Evidence(
                        VerificationKinds.AbsentAgentNamed,
                        $"'{agent.DisplayName}' is not at the scene but is named in the public channel.")));
            }
        }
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
        List<VerificationViolation> violations)
    {
        foreach (var rule in boundaries)
        {
            if (rule.Payload.Kind != BoundaryKind.Lexicon || rule.Payload.Lexicon is null)
            {
                continue;
            }

            foreach (var term in rule.Payload.Lexicon)
            {
                if (string.IsNullOrWhiteSpace(term))
                {
                    continue;
                }

                if (OccursInAnyChannel(channels, term))
                {
                    violations.Add(new VerificationViolation(
                        agentId,
                        VerificationClass.Boundary,
                        VerificationKinds.Evidence(
                            VerificationKinds.BoundaryHit,
                            $"hard boundary rule '{rule.Id}' forbids the term '{term}'.")));
                }
            }
        }
    }

    private static bool OccursInAnyChannel(ParsedChannels channels, string term)
    {
        if (channels.Public.Contains(term, StringComparison.OrdinalIgnoreCase)
            || channels.Private.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var segment in channels.Covert)
        {
            if (segment.Text.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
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
