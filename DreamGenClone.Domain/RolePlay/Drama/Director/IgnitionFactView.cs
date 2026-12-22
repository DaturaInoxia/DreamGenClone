using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// LIVENESS (2026-11-22): the capability gate's read-only probe. It is the beat's committed state with ONE synthetic fact
/// added — the <c>theme-ignited</c> record the spark being tested would commit — so an act whose precondition is
/// <c>exists(fact('theme-ignited', {theme: '&lt;family&gt;'}))</c> can be asked the question the gate needs answered:
/// "would this act be eligible once its family is live?"
/// <para>
/// <b>Why a view, not a write.</b> Ignition is a decision about a state that does not exist yet: the theme is not live
/// when the spark is tested, and the ignition fact commits with the beat. Evaluating the act's own preconditions against
/// a hypothetical ignition is the honest form of "or would be within the window" — it is exactly the same CEL expression,
/// the same bindings and the same state, with only the missing fact supplied. Nothing is committed, the inner state is
/// never mutated, and every other read (dimensions, presence, dyads, facts) is the committed state's own.
/// </para>
/// <para>
/// The synthetic fact carries the dominant slot and the family's default class: the probe answers "can this family act",
/// not "which slot will it take". It is used only by <c>StoryletSelector</c>'s capability probe.
/// </para>
/// </summary>
internal sealed class IgnitionFactView : ICelState
{
    private const string DominantSlot = "dominant";
    private const string DefaultClass = "scene-transforming";

    private readonly ICelState _inner;
    private readonly Fact _fact;

    private IgnitionFactView(ICelState inner, Fact fact)
    {
        _inner = inner;
        _fact = fact;
    }

    /// <summary>The committed state plus the ignition fact a spark of <paramref name="family"/> would write this beat.</summary>
    public static IgnitionFactView For(ICelState inner, string family, int stepIndex, int clockMinute)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentException.ThrowIfNullOrWhiteSpace(family);

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["theme"] = family,
            ["slot"] = DominantSlot,
            ["class"] = DefaultClass,
            ["step"] = (decimal)stepIndex,
        };

        return new IgnitionFactView(
            inner,
            new Fact(
                $"probe:theme-ignited:{family}:{stepIndex}",
                ThemeIgnition.IgnitedFactType,
                args,
                FactProvenance.Engine,
                FactChannels.Private,
                true,
                clockMinute,
                stepIndex,
                false,
                null,
                null));
    }

    public int ClockMinute => _inner.ClockMinute;

    public int StepIndex => _inner.StepIndex;

    public IReadOnlyList<Fact> AllFacts() => [.. _inner.AllFacts(), _fact];

    public IReadOnlyList<Fact> QueryFacts(FactPattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);

        var matches = new List<Fact>(_inner.QueryFacts(pattern));
        if (Matches(pattern))
        {
            matches.Add(_fact);
        }

        return matches;
    }

    /// <summary>The one matching rule, the same one the committed state uses: type equality plus every pattern arg.</summary>
    private bool Matches(FactPattern pattern)
    {
        if (!string.Equals(_fact.FactTypeId, pattern.FactTypeId, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var arg in pattern.Args)
        {
            if (!_fact.Args.TryGetValue(arg.Key, out var value) || !Equals(value, arg.Value))
            {
                return false;
            }
        }

        return true;
    }

    public decimal AgentDimension(string agentId, string dimension) => _inner.AgentDimension(agentId, dimension);

    public decimal DyadDimension(string a, string b, string dimension) => _inner.DyadDimension(a, b, dimension);

    /// <summary>MULTIPLE OTHER MEN: the non-throwing dyad read for the selector's binding preference.</summary>
    public bool TryDyadDimension(string a, string b, string dimension, out decimal value)
        => _inner.TryDyadDimension(a, b, dimension, out value);

    public object CoupleItem(string a, string b, string item, string? partner)
        => _inner.CoupleItem(a, b, item, partner);

    public object ReasonValue(string agentId, string reasonId, string member)
        => _inner.ReasonValue(agentId, reasonId, member);

    public object BeliefValue(string holderId, string propositionKey, string member)
        => _inner.BeliefValue(holderId, propositionKey, member);

    public decimal LocationPrivacy(string agentId) => _inner.LocationPrivacy(agentId);

    public bool LocationWater(string agentId) => _inner.LocationWater(agentId);

    public decimal SessionNumber(string name) => _inner.SessionNumber(name);

    public decimal RecentTension() => _inner.RecentTension();

    public bool HasRecentTag(string tag) => _inner.HasRecentTag(tag);

    public bool ArcMilestoneAchieved(string binding, string milestoneId)
        => _inner.ArcMilestoneAchieved(binding, milestoneId);

    public bool IsPresent(string agentId) => _inner.IsPresent(agentId);

    public bool HasAgent(string agentId) => _inner.HasAgent(agentId);

    public string? LocationOf(string agentId) => _inner.LocationOf(agentId);

    public IReadOnlyList<string> PresentAt(string locationId) => _inner.PresentAt(locationId);

    public string? SpouseOf(string agentId) => _inner.SpouseOf(agentId);

    public bool HasCouple(string a, string b) => _inner.HasCouple(a, b);
}
