using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>
/// B-170 DATA-MODEL 5.4: the CEL function library. Each function is pure and deterministic; numbers stay
/// <c>decimal</c>. Division by zero and <c>spouse()</c> of an unmarried agent are runtime errors (DRAMA-CEL-003) raised
/// by the callers (<see cref="CelEvaluator"/>) and helpers here.
/// </summary>
public static class CelFunctions
{
    public static decimal Min(IReadOnlyList<decimal> values)
    {
        if (values.Count == 0)
        {
            throw RuntimeError("min requires at least one argument.");
        }

        var result = values[0];
        for (var i = 1; i < values.Count; i++)
        {
            if (values[i] < result)
            {
                result = values[i];
            }
        }

        return result;
    }

    public static decimal Max(IReadOnlyList<decimal> values)
    {
        if (values.Count == 0)
        {
            throw RuntimeError("max requires at least one argument.");
        }

        var result = values[0];
        for (var i = 1; i < values.Count; i++)
        {
            if (values[i] > result)
            {
                result = values[i];
            }
        }

        return result;
    }

    public static decimal Clamp(decimal x, decimal lo, decimal hi)
    {
        if (x < lo)
        {
            return lo;
        }

        if (x > hi)
        {
            return hi;
        }

        return x;
    }

    public static decimal Abs(decimal x) => Math.Abs(x);

    public static bool Exists(ICelState state, FactPattern pattern)
        => state.QueryFacts(pattern).Count > 0;

    public static decimal Count(ICelState state, FactPattern pattern)
        => state.QueryFacts(pattern).Count;

    public static decimal Since(ICelState state, FactPattern pattern, decimal none)
    {
        var facts = state.QueryFacts(pattern);
        if (facts.Count == 0)
        {
            return none;
        }

        var latest = facts[0].ClockMinute;
        for (var i = 1; i < facts.Count; i++)
        {
            if (facts[i].ClockMinute > latest)
            {
                latest = facts[i].ClockMinute;
            }
        }

        return state.ClockMinute - latest;
    }

    /// <summary>
    /// <c>beats_since(pattern, none:)</c> — the number of COMMITTED STEPS since the most recent match, or
    /// <paramref name="none"/> when there is none (2026-11-21, the refractory). It is the non-temporal twin of
    /// <see cref="Since"/>: a beat is one committed step, not a duration, so "a high-recovery man can go again after
    /// 1-2 beats" is expressible without reading the clock (the operator rejected the design's minutes formula:
    /// "a 30-minute encounter is 30 minutes however many beats it takes"). It reads committed facts only — the newest
    /// match's <see cref="Fact.StepIndex"/> against the state's step index — so replay gives the same answer.
    /// </summary>
    public static decimal BeatsSince(ICelState state, FactPattern pattern, decimal none)
    {
        var facts = state.QueryFacts(pattern);
        if (facts.Count == 0)
        {
            return none;
        }

        var latest = facts[0].StepIndex;
        for (var i = 1; i < facts.Count; i++)
        {
            if (facts[i].StepIndex > latest)
            {
                latest = facts[i].StepIndex;
            }
        }

        var beats = state.StepIndex - latest;
        return beats < 0 ? 0 : beats;
    }

    /// <summary>
    /// True iff both named agents exist and currently share a location. An unknown id is a runtime error
    /// (<c>DRAMA-CEL-003</c>), the same style as <c>spouse()</c>; an agent that exists but is off stage (no location) makes
    /// the predicate false, because "not on stage" is a legitimate state, not a configuration error.
    /// <para>
    /// <c>present(x)</c> only means "on stage" (<c>LocationId is not null</c>), so it can never gate co-presence: this
    /// predicate is the one a two-person beat needs.
    /// </para>
    /// </summary>
    public static bool Together(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        if (!state.HasAgent(a))
        {
            throw RuntimeError($"together: agent '{a}' does not exist.");
        }

        if (!state.HasAgent(b))
        {
            throw RuntimeError($"together: agent '{b}' does not exist.");
        }

        var locationA = state.LocationOf(a);
        if (locationA is null)
        {
            return false;
        }

        var locationB = state.LocationOf(b);
        if (locationB is null)
        {
            return false;
        }

        return string.Equals(locationA, locationB, StringComparison.Ordinal);
    }

    public static bool Alone(ICelState state, string a, string b)
    {
        var locationA = state.LocationOf(a);
        if (locationA is null)
        {
            return false;
        }

        var locationB = state.LocationOf(b);
        if (locationB is null)
        {
            return false;
        }

        if (!string.Equals(locationA, locationB, StringComparison.Ordinal))
        {
            return false;
        }

        var present = state.PresentAt(locationA);
        return present.Count == 2 && present.Contains(a, StringComparer.Ordinal) && present.Contains(b, StringComparer.Ordinal);
    }

    /// <summary>
    /// <c>unobservable(a, b)</c> - the pair are at the same place and NO third party there can perceive either of them.
    /// This is the predicate the escalation and temptation beats read (AWARENESS-PROFILES-FIT section 2), and it is
    /// deliberately NOT the physical <see cref="Alone"/>: a pair under a table in a crowded room is not "alone" but the
    /// act is unobservable, while a pair alone in a room with a concealed watcher IS "alone" and is observed. The
    /// concealment is read from the committed facts (<c>concealed</c> for a lone watcher, <c>cover</c> for a dyad), so a
    /// concealed watcher makes the pair observable and a covered pair makes itself unobservable.
    /// <para>
    /// The judgment is made from the THIRD PARTY'S side: a third party counts only if it can actually perceive
    /// <c>a</c> or <c>b</c> (<see cref="ConcealmentState.Perceives"/>). Two agents who are themselves concealed do not
    /// make the pair observable - unless they share the pair's cover, in which case all four are in the same hiding place.
    /// </para>
    /// </summary>
    public static bool Unobservable(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        if (!Together(state, a, b))
        {
            return false;
        }

        var location = state.LocationOf(a);
        if (location is null)
        {
            return false;
        }

        var concealment = ConcealmentState.InForce(state.AllFacts());
        foreach (var third in state.PresentAt(location))
        {
            if (string.Equals(third, a, StringComparison.Ordinal) || string.Equals(third, b, StringComparison.Ordinal))
            {
                continue;
            }

            if (concealment.Perceives(third, a) || concealment.Perceives(third, b))
            {
                return false;
            }
        }

        return true;
    }

    public static bool Sees(ICelState state, string observer, string subject)
        => Together(state, observer, subject);

    /// <summary>
    /// <c>hidden(agent)</c> - the agent's IN-FORCE concealment (S4b, 2026-11-20), read from the same
    /// <see cref="ConcealmentState"/> the sighting writer and the watcher pass read. It is the fact-true predicate for
    /// "he is still hidden", which <c>exists(fact('concealed', {agent, cover: 'dark'}))</c> cannot answer: the existence
    /// query stays true after a later <c>cover: 'none'</c> release, because the fact store is append-only and only the
    /// newest fact wins. A concealed watcher's follow beat gates on this, so a man who has stepped out of the dark cannot
    /// silently keep following unseen.
    /// </summary>
    public static bool Hidden(ICelState state, string agentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!state.HasAgent(agentId))
        {
            throw RuntimeError($"hidden: agent '{agentId}' does not exist.");
        }

        return ConcealmentState.InForce(state.AllFacts()).IsConcealed(agentId);
    }

    public static bool Present(ICelState state, string agentId)
        => state.IsPresent(agentId);

    public static string Spouse(ICelState state, string agentId)
    {
        var spouse = state.SpouseOf(agentId);
        if (spouse is null)
        {
            throw RuntimeError($"agent '{agentId}' has no spouse.");
        }

        return spouse;
    }

    public static bool Married(ICelState state, string agentId)
        => state.SpouseOf(agentId) is not null;

    public static decimal Overlap(IReadOnlyList<object> first, IReadOnlyList<object> second)
    {
        var count = 0;
        foreach (var item in first)
        {
            if (second.Contains(item))
            {
                count++;
            }
        }

        return count;
    }

    public static bool Has(IReadOnlyList<object> list, string tag)
    {
        foreach (var item in list)
        {
            if (item is string text && string.Equals(text, tag, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>DATA-MODEL 5.6: builds a proposition key <c>&lt;factTypeId&gt;(&lt;arg&gt;=&lt;value&gt;,...)</c> with args in ordinal name order.</summary>
    public static string PropositionKey(string factTypeId, SortedDictionary<string, object> args)
    {
        var parts = new List<string>(args.Count);
        foreach (var pair in args)
        {
            parts.Add($"{pair.Key}={FormatArg(pair.Value)}");
        }

        return $"{factTypeId}({string.Join(',', parts)})";
    }

    private static string FormatArg(object value)
    {
        switch (value)
        {
            case string text:
                return text;
            case decimal number:
                return number.ToString(CultureInfo.InvariantCulture);
            case bool boolean:
                return boolean ? "true" : "false";
            default:
                throw RuntimeError($"fact pattern args must be string, number, or bool; found {value.GetType().Name}.");
        }
    }

    private static DramaConfigurationException RuntimeError(string message)
        => new("DRAMA-CEL-003", message);
}
