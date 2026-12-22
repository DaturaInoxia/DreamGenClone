using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Social;

/// <summary>
/// One rule applied to one owner: an agent (<c>self</c>), a dyad (<c>a</c>, <c>b</c>), or a couple (<c>a</c>, <c>b</c>).
/// <see cref="TargetId"/> is the agent id or the <c>a|b</c> key, for the delta journal.
/// </summary>
public sealed record DriftBinding(string RuleId, string TargetId, IReadOnlyDictionary<string, object> Bindings);

/// <summary>The dimension updates one rule produced for one owner (DATA-MODEL 13 <c>DramaIntentionsComputed</c> context).</summary>
public sealed record DriftApplication(string RuleId, string TargetId, IReadOnlyList<DimensionUpdate> Updates);

/// <summary>The whole drift pass: per-rule detail plus the merged updates the committer applies.</summary>
public sealed record DriftResult(IReadOnlyList<DriftApplication> Applications, IReadOnlyList<DimensionUpdate> DimensionUpdates);

/// <summary>
/// B-170 T-S2-30 / DATA-MODEL 3.2 <c>DriftRule</c>: the time-based part of stage 3 (ARCHITECTURE-V2 section 7).
/// A drift rule's <c>perHour</c> effects are rates, so the pass scales each <c>add(path, amount)</c> into
/// <c>add(path, amount * elapsedHours)</c> and lets <see cref="CelEffects"/> round and clamp against the dimension
/// registry — the same executor every other effect uses. Anything other than an <c>add</c> effect in a per-hour list is
/// a configuration error: an absolute <c>set</c> is not a rate. The rule's own <c>applies</c> predicate decides whether
/// it runs for one owner; it is never a default. Pure: no clock, no randomness.
/// </summary>
public static class DriftApplier
{
    /// <summary>The provenance recorded on anything a drift rule commits (drift rules are add-only, so in practice none).</summary>
    public const string Provenance = "Drift";

    /// <summary>The cast role the <c>other</c> binding resolves to (D-293).</summary>
    private const string OtherRole = "other";

    /// <summary>
    /// Builds the rule/owner pairs for a state: agent rules for every agent (binding <c>self</c>, and <c>other</c> = the
    /// primary other man's id, or <c>self</c> when the cast has none), dyad rules for every dyad, couple rules for every
    /// couple (bindings <c>a</c>, <c>b</c>). Ordering is deterministic: catalog rule order, then owner id ordinal, so two
    /// runs over the same state produce the same delta list.
    /// <para>
    /// D-293 (2026-12-09): <c>other</c> exists because a fact has two slots and the extraction writes the actor first — a
    /// forbidden touch on the wife is <c>{a: other, b: wife}</c>, so an agent rule keyed only on <c>{a: self}</c> could
    /// never see her exposure to him. Binding the primary other man (the lowest-id <c>role: other</c> agent, or
    /// <c>self</c> when none is cast) lets a rule name the pair without knowing which slot the producer used. The
    /// predicate still has to read both orders; the binding does not choose one.
    /// </para>
    /// </summary>
    public static IReadOnlyList<DriftBinding> BindingsFor(
        IReadOnlyList<DriftRuleEntry> rules,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<DyadRuntime> dyads,
        IReadOnlyList<CoupleRuntime> couples)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(dyads);
        ArgumentNullException.ThrowIfNull(couples);

        var sortedAgents = new List<AgentRuntime>(agents);
        sortedAgents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));

        var sortedDyads = new List<DyadRuntime>(dyads);
        sortedDyads.Sort((left, right) => string.CompareOrdinal($"{left.A}|{left.B}", $"{right.A}|{right.B}"));

        var sortedCouples = new List<CoupleRuntime>(couples);
        sortedCouples.Sort((left, right) =>
            string.CompareOrdinal(StateCelView.CoupleKey(left.A, left.B), StateCelView.CoupleKey(right.A, right.B)));

        var bindings = new List<DriftBinding>();
        foreach (var rule in rules)
        {
            foreach (var pair in OwnerPairs(rule, sortedAgents, sortedDyads, sortedCouples))
            {
                bindings.Add(pair);
            }
        }

        return bindings;
    }

    /// <summary>
    /// Applies every applicable drift rule for the elapsed clock hours and returns the merged dimension updates. A
    /// negative elapsed time, an unknown rule id, a non-<c>add</c> effect, or a non-bool <c>applies</c> predicate fails
    /// fast with the diagnostic that names the entry and field.
    /// </summary>
    public static DriftResult Apply(
        decimal elapsedHours,
        IReadOnlyList<DriftRuleEntry> rules,
        IReadOnlyList<DriftBinding> bindings,
        ICelState state,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(nextFactId);

        if (elapsedHours < 0m)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"drift elapsed hours {elapsedHours} is negative.");
        }

        var byId = new SortedDictionary<string, DriftRuleEntry>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            if (!byId.TryAdd(rule.Id, rule))
            {
                throw new DramaConfigurationException("DRAMA-CFG-002", $"Kind='DriftRule', EntryId='{rule.Id}': duplicate entry.");
            }
        }

        var applications = new List<DriftApplication>();
        var all = new List<DimensionUpdate>();

        if (elapsedHours == 0m)
        {
            return new DriftResult(applications, all);
        }

        foreach (var binding in bindings)
        {
            if (!byId.TryGetValue(binding.RuleId, out var rule))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='DriftRule', EntryId='{binding.RuleId}': no resolved drift rule for target '{binding.TargetId}'.");
            }

            if (!Applies(rule, binding, state))
            {
                continue;
            }

            var scaled = ScaleToHours(rule, elapsedHours);
            var context = new EffectContext(stepIndex, clockMinute, Provenance, nextFactId);
            var delta = CelEffects.Apply(scaled, state, binding.Bindings, context, DimensionRegistry.ResolveNumericSpec);
            var merged = DeltaPaths.Merge(delta.DimensionUpdates);
            applications.Add(new DriftApplication(rule.Id, binding.TargetId, merged));
            all.AddRange(merged);
        }

        return new DriftResult(applications, DeltaPaths.Merge(all));
    }

    private static IEnumerable<DriftBinding> OwnerPairs(
        DriftRuleEntry rule,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<DyadRuntime> dyads,
        IReadOnlyList<CoupleRuntime> couples)
    {
        switch (rule.Payload.Owner)
        {
            case DriftOwner.Agent:
                var otherMan = PrimaryOtherManId(agents);
                if (otherMan is null && ReferencesOtherAgent(rule))
                {
                    yield break;
                }
                foreach (var agent in agents)
                {
                    var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["self"] = agent.AgentId,
                    };
                    if (otherMan is not null)
                    {
                        bindings["other"] = otherMan;
                    }
                    yield return new DriftBinding(
                        rule.Id,
                        agent.AgentId,
                        bindings);
                }

                break;

            case DriftOwner.Dyad:
                foreach (var dyad in dyads)
                {
                    yield return new DriftBinding(rule.Id, $"{dyad.A}|{dyad.B}", PairBindings(dyad.A, dyad.B));
                }

                break;

            case DriftOwner.Couple:
                foreach (var couple in couples)
                {
                    yield return new DriftBinding(
                        rule.Id,
                        StateCelView.CoupleKey(couple.A, couple.B),
                        PairBindings(couple.A, couple.B));
                }

                break;

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='DriftRule', EntryId='{rule.Id}' field 'owner': unknown owner '{rule.Payload.Owner}'.");
        }
    }

    private static SortedDictionary<string, object> PairBindings(string a, string b)
        => new(StringComparer.Ordinal) { ["a"] = a, ["b"] = b };

    /// <summary>
    /// The primary other man's id, or null when no agent carries the <c>other</c> role. <paramref name="agents"/> is
    /// already ordinal-sorted by the caller, so two other men resolve deterministically to the lower id: D-293 covers the
    /// primary suitor only; a second suitor's facts are a named follow-up.
    /// </summary>
    private static string? PrimaryOtherManId(IReadOnlyList<AgentRuntime> agents)
    {
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, OtherRole, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    private static bool ReferencesOtherAgent(DriftRuleEntry rule)
    {
        if (ContainsOtherReference(CelParser.Parse(rule.Payload.Applies)))
        {
            return true;
        }

        foreach (var expression in rule.Payload.PerHour)
        {
            if (ContainsOtherReference(CelParser.Parse(expression)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsOtherReference(CelExpression expression)
    {
        return expression switch
        {
            CelCall call => ContainsOtherReference(call.Target)
                || call.Arguments.Any(argument => ContainsOtherReference(argument.Value)),
            CelMember member => string.Equals(member.Name, "other", StringComparison.Ordinal)
                || ContainsOtherReference(member.Target),
            CelUnary unary => ContainsOtherReference(unary.Operand),
            CelBinary binary => ContainsOtherReference(binary.Left)
                || ContainsOtherReference(binary.Right),
            CelConditional conditional => ContainsOtherReference(conditional.Condition)
                || ContainsOtherReference(conditional.WhenTrue)
                || ContainsOtherReference(conditional.WhenFalse),
            CelList list => list.Items.Any(ContainsOtherReference),
            CelObject obj => obj.Fields.Any(field => ContainsOtherReference(field.Value)),
            CelIdentifier identifier => string.Equals(identifier.Name, "other", StringComparison.Ordinal),
            _ => false,
        };
    }

    private static bool Applies(DriftRuleEntry rule, DriftBinding binding, ICelState state)
    {
        var value = CelEvaluator.Evaluate(CelParser.Parse(rule.Payload.Applies), state, binding.Bindings);
        if (value is bool applies)
        {
            return applies;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"Kind='DriftRule', EntryId='{rule.Id}' field 'applies': expected Bool for target '{binding.TargetId}', got {value.GetType().Name}.");
    }

    /// <summary>
    /// Turns a per-hour effect list into the effect list for the elapsed time: every <c>add(path, amount)</c> becomes
    /// <c>add(path, amount * hours)</c>. A per-hour list may not contain any other effect.
    /// </summary>
    private static IReadOnlyList<CelExpression> ScaleToHours(DriftRuleEntry rule, decimal hours)
    {
        var scaled = new List<CelExpression>(rule.Payload.PerHour.Count);
        for (var i = 0; i < rule.Payload.PerHour.Count; i++)
        {
            var effect = CelParser.Parse(rule.Payload.PerHour[i]);
            if (effect is not CelCall call
                || call.Target is not CelIdentifier identifier
                || identifier.Name != "add"
                || call.Arguments.Count != 2)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='DriftRule', EntryId='{rule.Id}' field 'perHour[{i}]': a per-hour drift effect must be add(path, amount).");
            }

            var amount = new CelBinary(call.Arguments[1].Value, "*", new CelNumber(hours));
            var arguments = new[] { call.Arguments[0], new CelArgument(call.Arguments[1].Name, amount) };
            scaled.Add(new CelCall(call.Target, arguments));
        }

        return scaled;
    }
}
