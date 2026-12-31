using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Social;

/// <summary>The reason updates one evaluation pass produced (D-618).</summary>
public sealed record ReasonEvaluationResult(IReadOnlyList<ReasonTrackUpdate> Updates);

/// <summary>
/// D-618 (A2-02, 2026-12-30): the runtime evaluation of a <see cref="ReasonDefinition"/> after genesis. Before this pass
/// existed nothing evaluated a reason's <c>entry</c>/<c>exit</c>/<c>progress</c>/<c>driftPerHour</c> after creation, so the
/// wife's motives were labels fixed at session start.
/// <para>
/// The pass is pure and deterministic. For every reason track: (1) the entry/exit hysteresis flips <c>active</c> with the
/// full role bindings (<c>self</c> plus the cast roles, so <c>agent(husband)</c>/<c>dyad(wife, other)</c> resolve);
/// (2) a committed fact pays every progress row whose <c>factTypeId</c> matches, on ACTIVE tracks — a row with a
/// <c>condition</c> is filtered by it, a row without one only fires when the fact names the subject (its agent id or its
/// role token); (3) <c>driftPerHour</c> accrues by the elapsed hours. Progress is inside the reason registry's bounds.
/// The committer applies the returned updates and journals them, so replay reproduces them without re-evaluating.
/// </para>
/// </summary>
public static class ReasonEvaluation
{
    public static ReasonEvaluationResult Apply(
        DramaState state,
        IReadOnlyList<Fact> committedFacts,
        IReadOnlyList<ReasonDefinitionEntry> definitions,
        ICelState celState,
        decimal elapsedHours)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(committedFacts);
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(celState);
        if (elapsedHours < 0m)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ReasonEvaluation: elapsedHours {elapsedHours} is negative; the reason pass needs non-negative time.");
        }

        var spec = DimensionRegistry.ResolveNumericSpec("reason", ["progress"])
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "ReasonEvaluation: reason progress has no numeric spec in the dimension registry.");

        var roles = RoleBindings(state);
        var byId = new Dictionary<string, ReasonDefinition>(StringComparer.Ordinal);
        foreach (var entry in definitions)
        {
            ArgumentNullException.ThrowIfNull(entry);
            if (!byId.TryAdd(entry.Id, entry.Payload))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"ReasonEvaluation: duplicate reason definition '{entry.Id}'.");
            }
        }

        var tracks = new List<ReasonTrack>(state.Reasons.Values);
        tracks.Sort(static (left, right) =>
        {
            var byAgent = string.CompareOrdinal(left.AgentId, right.AgentId);
            return byAgent != 0 ? byAgent : string.CompareOrdinal(left.ReasonId, right.ReasonId);
        });

        var progress = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var active = new SortedDictionary<string, bool>(StringComparer.Ordinal);
        foreach (var track in tracks)
        {
            var key = KeyOf(track.AgentId, track.ReasonId);
            progress[key] = track.Progress;
            active[key] = track.Active;
        }

        // 1. Entry/exit hysteresis with the full role bindings.
        foreach (var track in tracks)
        {
            if (!byId.TryGetValue(track.ReasonId, out var definition))
            {
                continue;
            }

            var key = KeyOf(track.AgentId, track.ReasonId);
            var bindings = BindingFor(roles, track.AgentId);
            if (!active[key])
            {
                if (EvaluateBool(definition.Entry, celState, bindings, definition, "entry"))
                {
                    active[key] = true;
                }
            }
            else if (EvaluateBool(definition.Exit, celState, bindings, definition, "exit"))
            {
                active[key] = false;
            }
        }

        // 2. Progress rules: a committed fact pays every matching row on an ACTIVE track.
        foreach (var fact in committedFacts)
        {
            foreach (var entry in definitions)
            {
                foreach (var row in entry.Payload.Progress)
                {
                    if (!string.Equals(row.FactTypeId, fact.FactTypeId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    foreach (var track in tracks)
                    {
                        if (!string.Equals(track.ReasonId, entry.Id, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var key = KeyOf(track.AgentId, track.ReasonId);
                        if (!active[key])
                        {
                            continue;
                        }

                        var bindings = BindingWithFact(roles, track.AgentId, fact);
                        if (!string.IsNullOrWhiteSpace(row.Condition))
                        {
                            if (!EvaluateBool(row.Condition, celState, bindings, entry.Payload, "progress.condition"))
                            {
                                continue;
                            }
                        }
                        else if (!SubjectNamed(fact, track.AgentId, RoleOf(state, track.AgentId)))
                        {
                            continue;
                        }

                        var amount = EvaluateDecimal(row.Amount, celState, bindings, entry.Payload, "progress.amount");
                        progress[key] += amount;
                    }
                }
            }
        }

        // 3. Drift per elapsed hour on ACTIVE tracks.
        if (elapsedHours > 0m)
        {
            foreach (var track in tracks)
            {
                if (!byId.TryGetValue(track.ReasonId, out var definition)
                    || string.IsNullOrWhiteSpace(definition.DriftPerHour))
                {
                    continue;
                }

                var key = KeyOf(track.AgentId, track.ReasonId);
                if (!active[key])
                {
                    continue;
                }

                var bindings = BindingFor(roles, track.AgentId);
                var perHour = EvaluateDecimal(definition.DriftPerHour, celState, bindings, definition, "driftPerHour");
                progress[key] += perHour * elapsedHours;
            }
        }

        var updates = new List<ReasonTrackUpdate>();
        foreach (var track in tracks)
        {
            var key = KeyOf(track.AgentId, track.ReasonId);
            var value = Clamp(progress[key], spec);
            if (value == track.Progress && active[key] == track.Active)
            {
                continue;
            }

            updates.Add(new ReasonTrackUpdate(track.AgentId, track.ReasonId, value, active[key]));
        }

        return new ReasonEvaluationResult(updates);
    }

    private static string KeyOf(string agentId, string reasonId) => agentId + "|" + reasonId;

    private static SortedDictionary<string, object> RoleBindings(DramaState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in state.Agents)
        {
            var role = pair.Value.Role;
            if (!string.IsNullOrWhiteSpace(role) && !bindings.ContainsKey(role))
            {
                bindings[role] = pair.Key;
            }
        }

        return bindings;
    }

    private static SortedDictionary<string, object> BindingFor(
        SortedDictionary<string, object> roles,
        string subjectId)
    {
        var bindings = new SortedDictionary<string, object>(roles, StringComparer.Ordinal)
        {
            ["self"] = subjectId,
        };
        return bindings;
    }

    private static SortedDictionary<string, object> BindingWithFact(
        SortedDictionary<string, object> roles,
        string subjectId,
        Fact fact)
    {
        var bindings = BindingFor(roles, subjectId);
        foreach (var pair in fact.Args)
        {
            bindings[pair.Key] = pair.Value;
        }

        return bindings;
    }

    private static bool SubjectNamed(Fact fact, string agentId, string? role)
    {
        foreach (var value in fact.Args.Values)
        {
            if (value is string text
                && (string.Equals(text, agentId, StringComparison.Ordinal)
                    || (role is { Length: > 0 } && string.Equals(text, role, StringComparison.Ordinal))))
            {
                return true;
            }
        }

        return false;
    }

    private static string? RoleOf(DramaState state, string agentId)
        => state.Agents.TryGetValue(agentId, out var agent) ? agent.Role : null;

    private static bool EvaluateBool(
        string expression,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        ReasonDefinition definition,
        string field)
    {
        var value = CelEvaluator.Evaluate(CelParser.Parse(expression), state, bindings);
        if (value is bool result)
        {
            return result;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"ReasonEvaluation: reason '{definition.SubjectRole}' field '{field}' did not evaluate to a Bool.");
    }

    private static decimal EvaluateDecimal(
        string expression,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        ReasonDefinition definition,
        string field)
    {
        var value = CelEvaluator.Evaluate(CelParser.Parse(expression), state, bindings);
        return value switch
        {
            decimal number => number,
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"ReasonEvaluation: reason '{definition.SubjectRole}' field '{field}' did not evaluate to a number."),
        };
    }

    private static decimal Clamp(decimal value, NumericSpec spec)
    {
        var rounded = decimal.Round(value, spec.Precision, MidpointRounding.AwayFromZero);
        if (rounded < spec.Min)
        {
            rounded = spec.Min;
        }

        if (rounded > spec.Max)
        {
            rounded = spec.Max;
        }

        return rounded;
    }
}
