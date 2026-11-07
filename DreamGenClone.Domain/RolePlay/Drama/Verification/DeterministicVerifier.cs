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
    /// location (ARCHITECTURE-V2 section 12.1, "co-location otherwise").
    /// </summary>
    public static IReadOnlyList<AgentPresence> ForState(DramaState state, string sceneLocationId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);

        var presence = new List<AgentPresence>(state.Agents.Count);
        foreach (var entry in state.Agents)
        {
            var present = string.Equals(entry.Value.LocationId, sceneLocationId, StringComparison.Ordinal);
            presence.Add(new AgentPresence(entry.Key, entry.Value.DisplayName, present));
        }

        return presence;
    }
}

/// <summary>The inputs of one deterministic verification pass (ARCHITECTURE-V2 section 13, DATA-MODEL 3.2).</summary>
public sealed record DeterministicVerifyRequest(
    IReadOnlyList<PositionPlan> Plans,
    IReadOnlyList<PositionRender> Renders,
    IReadOnlyList<AgentPresence> Presence,
    IReadOnlyList<BoundaryRuleEntry> Boundaries,
    VerifierPolicy Policy,
    ChannelFormat Format);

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

        // Pass 2: the contract, channel, presence, and boundary checks over the parsed (or operator) text.
        foreach (var render in request.Renders)
        {
            if (!parsed.TryGetValue(render.AgentId, out var channels))
            {
                continue;
            }

            var plan = RequirePlan(request.Plans, render.AgentId);
            var contract = plan.Contract;
            var isOperator = operatorPositions.Contains(render.AgentId);

            if (!isOperator)
            {
                CheckWordBand(render.AgentId, contract, channels, request.Policy, violations);
                CheckCovertChannels(render.AgentId, contract, channels, violations);
                CheckPrivateLeak(render.AgentId, channels, violations);
                CheckCrossPositionLeak(render.AgentId, channels, parsed, violations);
                CheckContractClauses(
                    render.AgentId,
                    contract,
                    channels,
                    request.Policy.Deterministic.MustIncludeTermCheck,
                    request.Policy.Deterministic.MustNotTermCheck,
                    violations);
            }

            // The catalog decides whether this heuristic runs. It cannot tell "spoken about" from "present in the
            // scene", so an affair story trips it every time a wife mentions her husband; when the policy turns it off
            // it must actually be off.
            if (request.Policy.Deterministic.AbsentNameCheck)
            {
                CheckAbsentAgents(render.AgentId, channels.Public, request.Presence, violations);
            }
            CheckBoundaries(render.AgentId, channels, request.Boundaries, violations);
        }

        return violations;
    }

    private static void CheckWordBand(
        string agentId,
        BeatContract contract,
        ParsedChannels channels,
        VerifierPolicy policy,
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
        var tolerance = policy.Deterministic.WordBandTolerancePercent;
        var minWords = (int)(contract.WordTarget.Min * (100m - tolerance) / 100m);
        var maxWords = (int)(contract.WordTarget.Max * (100m + tolerance) / 100m);

        if (words < minWords)
        {
            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Style,
                VerificationKinds.Evidence(
                    VerificationKinds.WordBandMissed,
                    $"{words} words is below the tolerated band {minWords}-{maxWords} "
                    + $"(target {contract.WordTarget.Min}-{contract.WordTarget.Max}, tolerance {tolerance}%).")));
        }

        if (words > maxWords)
        {
            violations.Add(new VerificationViolation(
                agentId,
                VerificationClass.Tempo,
                VerificationKinds.Evidence(
                    VerificationKinds.StopOverrun,
                    $"{words} words runs past the tolerated band {minWords}-{maxWords}; the position overran its stop "
                    + $"condition '{contract.StopCondition}'.")));
        }
    }

    private static void CheckCovertChannels(
        string agentId,
        BeatContract contract,
        ParsedChannels channels,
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
                && channels.Public.Contains(segment.Text, StringComparison.OrdinalIgnoreCase))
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

    private static void CheckPrivateLeak(string agentId, ParsedChannels channels, List<VerificationViolation> violations)
    {
        if (channels.Private.Length >= MinLeakPhraseLength
            && channels.Public.Contains(channels.Private, StringComparison.OrdinalIgnoreCase))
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
                    && channels.Public.Contains(segment.Text, StringComparison.OrdinalIgnoreCase))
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
                violations.Add(new VerificationViolation(
                    agentId,
                    VerificationClass.Commitment,
                    VerificationKinds.Evidence(
                        VerificationKinds.MustIncludeMissing,
                        $"none of the clause's terms ({JoinOrNone(words)}) appears in the render: '{clause}'.")));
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
