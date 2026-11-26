using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// B-170 DATA-MODEL 6-7: turns an accepted genesis seed into the initial <see cref="DramaState"/> (step 0) and the
/// step-0 backstory facts. Pure: the clock start and the accepted seed are passed in. The split of a seed's dyad vector
/// follows DATA-MODEL 4.2 - directed dimensions live under <c>a|b</c>, symmetric dimensions under the ordinal-sorted
/// key. The state's rng next indexes continue after every genesis draw, so later steps never redraw a genesis value.
/// </summary>
public static class GenesisStateBuilder
{
    public static DramaState BuildState(GenesisSeed seed, int startClockMinute, ScenarioSetup setup)
    {
        ArgumentNullException.ThrowIfNull(seed);
        ArgumentNullException.ThrowIfNull(setup);

        var presence = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var start in setup.StartPresence)
        {
            presence[start.AgentId] = start.LocationId;
        }

        var agents = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            presence.TryGetValue(agent.AgentId, out var locationId);
            agents[agent.AgentId] = new AgentRuntime(
                agent.AgentId,
                agent.Role,
                agent.Control,
                agent.Principal,
                agent.DisplayName,
                agent.CharacterDefinitionId,
                locationId,
                Copy(agent.Dimensions),
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                agent.Desires.ToList(),
                agent.Fantasies.ToList(),
                agent.Limits.ToList(),
                agent.Attractions.ToList(),
                agent.TraitTags.ToList());
        }

        var dyads = BuildDyads(seed);
        var couples = new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal);
        foreach (var couple in seed.Couples)
        {
            var key = GenesisCollections.OrderedKey(couple.A, couple.B);
            couples[key] = new CoupleRuntime(
                couple.A,
                couple.B,
                couple.Type,
                couple.Frequency,
                couple.Variety,
                couple.InitiativeBalance,
                Copy(couple.Satisfaction));
        }

        var reasons = new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal);
        foreach (var reason in seed.Reasons)
        {
            reasons[reason.AgentId + "|" + reason.ReasonId] = new ReasonTrack(
                reason.AgentId,
                reason.ReasonId,
                reason.Progress,
                reason.Active);
        }

        return new DramaState(
            seed.SessionId,
            0,
            new WorldClock(startClockMinute),
            agents,
            dyads,
            couples,
            reasons,
            new SortedDictionary<string, Belief>(StringComparer.Ordinal),
            BuildFacts(seed),
            [],
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            BuildRng(seed.Draws),
            seed.Arrangement.Id,
            null);
    }

    /// <summary>B-170 DATA-MODEL 7: step 0's committed facts are the seed's backstory propositions.</summary>
    public static IReadOnlyList<Fact> BuildFacts(GenesisSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var facts = new List<Fact>(seed.Backstory.Count);
        for (var i = 0; i < seed.Backstory.Count; i++)
        {
            var proposition = seed.Backstory[i];
            var key = GenesisDraftBuilder.BackstoryProvenanceKey(i);
            if (!seed.Provenance.TryGetValue(key, out var provenance))
            {
                throw new DramaConfigurationException("GEN-007", $"Seed provenance is missing '{key}'.");
            }

            var args = GenesisValues.NormalizeArgs(
                proposition.Args,
                $"Backstory fact {i} of type '{proposition.FactTypeId}'");
            var normalized = new PropositionSeed(proposition.FactTypeId, args, proposition.Truth, proposition.Channel);
            facts.Add(new Fact(
                GenesisProposition.FactId(i, normalized),
                normalized.FactTypeId,
                args,
                provenance.Source.ToString(),
                "Backstory",
                normalized.Truth,
                0,
                0,
                false,
                null,
                null));
        }

        // THE AFFAIR AND THE FLING (2026-11-23): the other-man profile supplies history (THEME-MODEL §1 principle 5).
        // A cast whose other man is the old flame — or whose dyad origin is her ex — starts the night as a dyad with a
        // past, which is the one state the Affair's acts need and the Fling's acts refuse. It is derived from the accepted
        // seed (so a `--other-personality` pin is honoured) and written here, after every backstory proposition, because
        // it belongs to the same step-0 record.
        facts.AddRange(DyadHistory.GenesisFacts(seed));

        return facts;
    }

    private static SortedDictionary<string, DyadRuntime> BuildDyads(GenesisSeed seed)
    {
        var result = new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal);
        foreach (var dyad in seed.Dyads)
        {
            var key = GenesisCollections.DirectedKey(dyad.A, dyad.B);
            result[key] = new DyadRuntime(
                dyad.A,
                dyad.B,
                dyad.OriginTypeId,
                DirectedDims(dyad.Vector));
        }

        // DATA-MODEL 4.2: symmetric dimensions live under the ordinal-sorted key. Prefer the lower-id direction's
        // values; a dyad that only exists in the higher-id direction still supplies them once.
        var symmetric = new SortedDictionary<string, (string A, string B, SortedDictionary<string, decimal> Dims, string? Origin)>(StringComparer.Ordinal);
        foreach (var dyad in seed.Dyads)
        {
            var ordered = GenesisCollections.OrderedKey(dyad.A, dyad.B);
            var isLower = string.Equals(dyad.A, Lower(dyad.A, dyad.B), StringComparison.Ordinal);
            if (symmetric.ContainsKey(ordered) && !isLower)
            {
                continue;
            }

            symmetric[ordered] = (dyad.A, dyad.B, SymmetricDims(dyad.Vector), dyad.OriginTypeId);
        }

        foreach (var pair in symmetric)
        {
            if (result.TryGetValue(pair.Key, out var directed))
            {
                var merged = Copy(directed.Dims);
                foreach (var dim in pair.Value.Dims)
                {
                    merged[dim.Key] = dim.Value;
                }

                result[pair.Key] = directed with { Dims = merged };
                continue;
            }

            result[pair.Key] = new DyadRuntime(
                pair.Value.A,
                pair.Value.B,
                pair.Value.Origin,
                pair.Value.Dims);
        }

        return result;
    }

    private static SortedDictionary<string, decimal> DirectedDims(SortedDictionary<string, decimal> vector)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in vector)
        {
            if (GenesisDimensions.IsDirectedDyadDimension(pair.Key))
            {
                dims[pair.Key] = pair.Value;
            }
        }

        return dims;
    }

    private static SortedDictionary<string, decimal> SymmetricDims(SortedDictionary<string, decimal> vector)
    {
        var dims = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in vector)
        {
            if (GenesisDimensions.IsSymmetricDyadDimension(pair.Key))
            {
                dims[pair.Key] = pair.Value;
            }
        }

        return dims;
    }

    private static SortedDictionary<string, long> BuildRng(IReadOnlyList<RngDraw> draws)
    {
        var rng = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var draw in draws)
        {
            if (!rng.TryGetValue(draw.StreamName, out var next) || draw.Index >= next)
            {
                rng[draw.StreamName] = draw.Index + 1;
            }
        }

        return rng;
    }

    private static string Lower(string a, string b)
        => GenesisCollections.CompareIds(a, b) <= 0 ? a : b;

    private static SortedDictionary<string, decimal> Copy(SortedDictionary<string, decimal> source)
    {
        var result = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in source)
        {
            result[pair.Key] = pair.Value;
        }

        return result;
    }
}
