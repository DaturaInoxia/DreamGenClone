using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-592 (2026-12-27): deterministic husband awareness gain pass.
/// <para>
/// Qualifying newly committed husband→wife signs (<c>noticed</c> and <c>near-discovery</c>) raise the husband's
/// <c>disposition.attentiveness</c> and <c>disposition.perceptiveness</c> using the authored
/// <see cref="AwarenessSettings"/> policy and its per-step caps. Private, backstory, genesis, and non-couple facts
/// never qualify, and repeated extractions of the same sign in a single step are deduplicated before applying caps.
/// </para>
/// </summary>
public static class AwarenessPass
{
    public const string AttentivenessDimension = "disposition.attentiveness";
    public const string PerceptivenessDimension = "disposition.perceptiveness";

    public static bool HasQualifyingTrigger(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        StepPlan plan)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(plan);

        if (newFacts.Count == 0 || !TryResolveCouple(state, plan, out var husbandId, out var wifeId))
        {
            return false;
        }

        foreach (var fact in newFacts)
        {
            if (IsQualifyingFact(fact, husbandId, wifeId))
            {
                return true;
            }
        }

        return false;
    }

    public static AwarenessReading? Apply(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        StepPlan plan,
        AwarenessSettings settings)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(plan);
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.awareness is required; husband awareness gain policy has no code defaults.");
        }

        if (newFacts.Count == 0 || !TryResolveCouple(state, plan, out var husbandId, out var wifeId))
        {
            return null;
        }

        if (!state.Agents.TryGetValue(husbandId, out var husband))
        {
            return null;
        }

        var noticedKeys = new HashSet<string>(StringComparer.Ordinal);
        var nearDiscoveryKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var fact in newFacts)
        {
            if (!IsQualifyingFact(fact, husbandId, wifeId))
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, "noticed", StringComparison.Ordinal))
            {
                var key = plan.DiscoveryGround is not null
                    ? "noticed:discovery-beat"
                    : "noticed:" + NormalizeKey(fact.EvidenceSpan, "no-span");
                noticedKeys.Add(key);
            }
            else if (string.Equals(fact.FactTypeId, SceneBoundary.NearDiscoveryFactType, StringComparison.Ordinal))
            {
                var how = fact.Args.TryGetValue("how", out var rawHow) ? rawHow as string : null;
                var what = fact.Args.TryGetValue("what", out var rawWhat) ? rawWhat as string : null;
                var detail = !string.IsNullOrWhiteSpace(what) ? what : fact.EvidenceSpan;
                var key = "near-discovery:"
                    + NormalizeKey(how, "none")
                    + ":"
                    + NormalizeKey(detail, "no-detail");
                nearDiscoveryKeys.Add(key);
            }
        }

        var noticedCount = noticedKeys.Count;
        var nearDiscoveryCount = nearDiscoveryKeys.Count;
        if (noticedCount == 0 && nearDiscoveryCount == 0)
        {
            return null;
        }

        var beforeAtt = ReadDimension(husband, AttentivenessDimension);
        var beforePerc = ReadDimension(husband, PerceptivenessDimension);

        var rawAtt = noticedCount * settings.AttentivenessPerNoticed
            + nearDiscoveryCount * settings.AttentivenessPerNearDiscovery;
        var rawPerc = noticedCount * settings.PerceptivenessPerNoticed
            + nearDiscoveryCount * settings.PerceptivenessPerNearDiscovery;

        var gainAtt = Math.Min(rawAtt, settings.MaxAttentivenessGainPerStep);
        var gainPerc = Math.Min(rawPerc, settings.MaxPerceptivenessGainPerStep);

        var afterAtt = BoundDimension(beforeAtt + gainAtt);
        var afterPerc = BoundDimension(beforePerc + gainPerc);

        var updates = new List<DimensionUpdate>(2);
        if (afterAtt != beforeAtt)
        {
            updates.Add(new DimensionUpdate(
                "agent." + husbandId + "." + AttentivenessDimension,
                beforeAtt,
                afterAtt));
        }

        if (afterPerc != beforePerc)
        {
            updates.Add(new DimensionUpdate(
                "agent." + husbandId + "." + PerceptivenessDimension,
                beforePerc,
                afterPerc));
        }

        return new AwarenessReading(
            husbandId,
            wifeId,
            noticedCount,
            nearDiscoveryCount,
            afterAtt - beforeAtt,
            afterPerc - beforePerc,
            updates);
    }

    private static bool IsQualifyingFact(Fact fact, string husbandId, string wifeId)
    {
        if (!fact.Truth
            || string.Equals(fact.Provenance, FactProvenance.Genesis, StringComparison.Ordinal))
        {
            return false;
        }

        if (!string.Equals(fact.Channel, FactChannels.Public, StringComparison.Ordinal)
            && !string.Equals(fact.Channel, FactChannels.Covert, StringComparison.Ordinal))
        {
            return false;
        }

        if (!string.Equals(fact.FactTypeId, "noticed", StringComparison.Ordinal)
            && !string.Equals(fact.FactTypeId, SceneBoundary.NearDiscoveryFactType, StringComparison.Ordinal))
        {
            return false;
        }

        return fact.Args.TryGetValue("a", out var rawA)
            && rawA is string a
            && string.Equals(a, husbandId, StringComparison.Ordinal)
            && fact.Args.TryGetValue("b", out var rawB)
            && rawB is string b
            && string.Equals(b, wifeId, StringComparison.Ordinal);
    }

    private static decimal BoundDimension(decimal value)
    {
        if (value > 100m)
        {
            return 100m;
        }

        if (value < 0m)
        {
            return 0m;
        }

        return value;
    }

    private static string NormalizeKey(string? value, string emptyToken)
        => string.IsNullOrWhiteSpace(value)
            ? emptyToken
            : value.Trim().ToLowerInvariant();

    private static decimal ReadDimension(AgentRuntime agent, string dimension)
    {
        if (agent.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"agent '{agent.AgentId}' has no dimension '{dimension}', which the awareness pass reads.");
    }

    private static bool TryResolveCouple(
        DramaState state,
        StepPlan plan,
        out string husbandId,
        out string wifeId)
    {
        if (plan.RoleBindings.TryGetValue(DramaRoles.Husband, out var boundH)
            && !string.IsNullOrWhiteSpace(boundH)
            && plan.RoleBindings.TryGetValue(DramaRoles.Wife, out var boundW)
            && !string.IsNullOrWhiteSpace(boundW)
            && state.Agents.ContainsKey(boundH)
            && state.Agents.ContainsKey(boundW))
        {
            husbandId = boundH;
            wifeId = boundW;
            return true;
        }

        foreach (var couple in state.Couples.Values)
        {
            if (!state.Agents.TryGetValue(couple.A, out var a) || !state.Agents.TryGetValue(couple.B, out var b))
            {
                continue;
            }

            if (string.Equals(a.Role, DramaRoles.Husband, StringComparison.Ordinal)
                && string.Equals(b.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                husbandId = a.AgentId;
                wifeId = b.AgentId;
                return true;
            }

            if (string.Equals(b.Role, DramaRoles.Husband, StringComparison.Ordinal)
                && string.Equals(a.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                husbandId = b.AgentId;
                wifeId = a.AgentId;
                return true;
            }
        }

        husbandId = string.Empty;
        wifeId = string.Empty;
        return false;
    }
}

public sealed record AwarenessReading(
    string HusbandId,
    string WifeId,
    int NoticedCount,
    int NearDiscoveryCount,
    decimal AttentivenessDelta,
    decimal PerceptivenessDelta,
    IReadOnlyList<DimensionUpdate> Updates)
{
    public string Detail
        => "awareness: noticed=" + NoticedCount.ToString(CultureInfo.InvariantCulture)
            + " near=" + NearDiscoveryCount.ToString(CultureInfo.InvariantCulture)
            + " att=+" + AttentivenessDelta.ToString(CultureInfo.InvariantCulture)
            + " perc=+" + PerceptivenessDelta.ToString(CultureInfo.InvariantCulture);
}
