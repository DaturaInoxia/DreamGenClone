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

    public static bool Sees(ICelState state, string observer, string subject)
        => Together(state, observer, subject);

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
