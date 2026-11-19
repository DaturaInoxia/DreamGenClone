using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 8.2 / 8.4: re-derives an agent's preset-drawn stat values when the operator changes that agent's preset
/// selection on a draft. The draft starts with values sampled from the OLD preset draw; the new selection declares new
/// ranges, so the stale values can fall outside them and the blocking validator (<c>GEN-007</c>) rejects a value the
/// operator never edited. This class is the repair the draft edit runs before validation.
/// <para>
/// Rule: every dimension the NEW selection declares is re-sampled from that selection, and every dimension it does not
/// declare is kept. The rest of the preset-drawn profile follows the same selection: the tag sets come from the new
/// presets, and the desire/fantasy pools and the soft limits are re-drawn on the same stream after the dimensions. The
/// sample is deterministic in the draft seed, the agent, the dimension, and the selected preset
/// ids: the values come from a per-agent counter-based stream
/// (<c>genesis.rederive.&lt;agent&gt;.&lt;personality&gt;.&lt;sexualSelf&gt;.&lt;circumstance&gt;</c>), not from the
/// main draft stream. That matters twice: only the changed agent moves (the other agents and the dyads keep their
/// values), and the whole re-derived profile is a pure function of seed + selection, so saving twice is idempotent and
/// the same seed + same selection reproduces the same stats.
/// </para>
/// <para>
/// A value the new selection does not declare cannot be re-derived. It is kept (it may be a seed rule's value, or a
/// dimension only the previous preset declared) and a genuinely invalid one fails <c>GEN-007</c> naming it as a previous
/// preset draw or a manual override and naming the two operator actions. Hard limits are out of scope: <c>GEN-010</c>
/// already forbids changing them.
/// </para>
/// </summary>
public static class GenesisProfileRederivation
{
    /// <summary>The prefix of the per-agent re-derivation streams (DATA-MODEL 6.1 named streams).</summary>
    public const string StreamPrefix = "genesis.rederive.";

    /// <summary>The stream name one agent's re-derivation draws from, for one preset selection.</summary>
    public static string StreamName(GenesisPresetRefs refs, string agentId)
        => StreamPrefix
            + agentId + "."
            + refs.Personality + "."
            + refs.SexualSelf + "."
            + (refs.Circumstance is null ? "-" : refs.Circumstance);

    /// <summary>
    /// Re-derives every agent whose <see cref="AgentSeed.PresetRefs"/> differs from <paramref name="previous"/>. A null
    /// previous seed means there is no earlier draw to repair, so the seed is returned unchanged. The input must be the
    /// same pinned catalog the draft was built against; a preset the catalog does not carry is left for the validator's
    /// own <c>GEN-003</c>.
    /// </summary>
    public static GenesisSeed Apply(GenesisInput input, GenesisSeed edited, GenesisSeed? previous)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(edited);

        if (previous is null)
        {
            return edited;
        }

        var previousAgents = new SortedDictionary<string, AgentSeed>(StringComparer.Ordinal);
        foreach (var agent in previous.Agents)
        {
            previousAgents[agent.AgentId] = agent;
        }

        var agents = new List<AgentSeed>(edited.Agents.Count);
        var provenance = new SortedDictionary<string, GenesisProvenance>(edited.Provenance, StringComparer.Ordinal);
        var draws = new List<RngDraw>(edited.Draws);
        var redrew = false;

        foreach (var agent in edited.Agents)
        {
            if (!previousAgents.TryGetValue(agent.AgentId, out var old)
                || old.PresetRefs == agent.PresetRefs)
            {
                agents.Add(agent);
                continue;
            }

            agents.Add(RederiveAgent(input, edited.SeedValue, agent, provenance, draws));
            redrew = true;
        }

        if (!redrew)
        {
            return edited;
        }

        var rederived = edited with { Agents = agents, Provenance = provenance, Draws = draws };

        // Attraction is derived from the people (ARCHITECTURE-V2 10.1), so a changed profile moves every direction the
        // agent takes part in. The seeded spread and the compatibility chemistry are recomputed with the same functions
        // and the same seed, so a direction the changed agent is not part of keeps its value.
        return RederiveAttractions(input, rederived);
    }

    private static GenesisSeed RederiveAttractions(GenesisInput input, GenesisSeed seed)
    {
        var agents = new SortedDictionary<string, AgentSeed>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            agents[agent.AgentId] = agent;
        }

        var marriages = new SortedDictionary<string, CoupleSeed>(StringComparer.Ordinal);
        foreach (var couple in seed.Couples)
        {
            marriages[GenesisCollections.OrderedKey(couple.A, couple.B)] = couple;
        }

        var celState = new GenesisCelState(input.Setup, input.Session);
        foreach (var pair in agents)
        {
            celState.Agents[pair.Key] = pair.Value;
        }

        foreach (var couple in seed.Couples)
        {
            celState.Couples[GenesisCollections.OrderedKey(couple.A, couple.B)] = couple;
        }

        var dyads = new List<DyadSeed>(seed.Dyads.Count);
        foreach (var dyad in seed.Dyads)
        {
            celState.Dyads[GenesisCollections.DirectedKey(dyad.A, dyad.B)] = dyad;
        }

        var provenance = new SortedDictionary<string, GenesisProvenance>(seed.Provenance, StringComparer.Ordinal);
        // Restore the recorder from the seed's journal: re-asking for a pair's counter-addressed
        // genesis.attraction draw returns its recorded value and appends nothing, so an unchanged direction keeps its
        // value and the journal never records the same pair twice. A legacy seed without the draw gets it added here.
        var rng = new GenesisRng(seed.SeedValue, seed.Draws);
        foreach (var dyad in seed.Dyads)
        {
            var vector = new SortedDictionary<string, decimal>(dyad.Vector, StringComparer.Ordinal);
            var chemistry = GenesisAttraction.Chemistry(input, celState, dyad.A, dyad.B, vector);
            marriages.TryGetValue(GenesisCollections.OrderedKey(dyad.A, dyad.B), out var marriage);
            vector["attraction"] = GenesisAttraction.Derive(
                agents[dyad.A],
                agents[dyad.B],
                chemistry,
                input.Engine.GenesisClickSpread,
                rng,
                marriage,
                vector);

            var updated = dyad with { Vector = vector };
            dyads.Add(updated);
            celState.Dyads[GenesisCollections.DirectedKey(dyad.A, dyad.B)] = updated;
            provenance["dyad." + GenesisCollections.DirectedKey(dyad.A, dyad.B) + ".dimensions.attraction"] =
                new GenesisProvenance(GenesisSource.Genesis, "attraction:" + dyad.A + "|" + dyad.B, null, null);
        }

        return seed with { Dyads = dyads, Provenance = provenance, Draws = rng.Draws.ToList() };
    }

    private static AgentSeed RederiveAgent(
        GenesisInput input,
        long seedValue,
        AgentSeed agent,
        SortedDictionary<string, GenesisProvenance> provenance,
        List<RngDraw> draws)
    {
        if (!input.Characters.TryGetValue(agent.CharacterDefinitionId, out var definition))
        {
            // The validator's GEN-003 names the missing character definition with its own message.
            return agent;
        }

        var personality = FindPreset(input, agent.PresetRefs.Personality, PresetLayer.Personality);
        var sexualSelf = FindPreset(input, agent.PresetRefs.SexualSelf, PresetLayer.SexualSelf);
        if (personality is null || sexualSelf is null)
        {
            return agent;
        }

        CharacterPreset? circumstance = null;
        if (agent.PresetRefs.Circumstance is not null)
        {
            circumstance = FindPreset(input, agent.PresetRefs.Circumstance, PresetLayer.Circumstance);
            if (circumstance is null)
            {
                return agent;
            }
        }

        // The new selection's declared ranges, one source per value (the builder's own rule).
        var declared = new SortedDictionary<string, (DimensionRange Range, string PresetId)>(StringComparer.Ordinal);
        AddRanges(declared, personality.Ranges, agent.PresetRefs.Personality, agent.AgentId);
        AddRanges(declared, sexualSelf.Ranges, agent.PresetRefs.SexualSelf, agent.AgentId);
        if (circumstance is not null && agent.PresetRefs.Circumstance is not null)
        {
            AddRanges(declared, circumstance.Ranges, agent.PresetRefs.Circumstance, agent.AgentId);
        }

        var narrow = new SortedDictionary<string, DimensionRange>(StringComparer.Ordinal);
        if (definition.Narrow is not null)
        {
            foreach (var range in definition.Narrow)
            {
                if (!narrow.TryAdd(range.Path, range))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{agent.AgentId}' narrows '{range.Path}' more than once.");
                }
            }

            foreach (var pair in narrow)
            {
                if (!declared.TryGetValue(pair.Key, out var declaredRange))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{agent.AgentId}' narrows '{pair.Key}', which no selected preset declares.");
                }

                if (pair.Value.Min < declaredRange.Range.Min || pair.Value.Max > declaredRange.Range.Max)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{agent.AgentId}' narrow range [{pair.Value.Min}, {pair.Value.Max}] for '{pair.Key}' is outside preset range [{declaredRange.Range.Min}, {declaredRange.Range.Max}].");
                }
            }
        }

        var stream = StreamName(agent.PresetRefs, agent.AgentId);

        // Drop this selection's earlier draws before replaying the stream, so a switch away and back re-derives the same
        // values and the seed never records the same stream index twice.
        draws.RemoveAll(draw => string.Equals(draw.StreamName, stream, StringComparison.Ordinal));
        var rng = new GenesisRng(seedValue);

        var dimensions = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in declared)
        {
            var effective = narrow.TryGetValue(pair.Key, out var narrowed) ? narrowed : pair.Value.Range;
            var spec = DimensionRegistry.ResolveNumericSpec("agent", pair.Key.Split('.'))
                ?? throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{agent.AgentId}' preset range: '{pair.Key}' is not a writable agent dimension in the registry.");

            if (effective.Min < spec.Min || effective.Max > spec.Max)
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{agent.AgentId}' range [{effective.Min}, {effective.Max}] for '{pair.Key}' is outside the registry bounds [{spec.Min}, {spec.Max}].");
            }

            dimensions[pair.Key] = rng.Range(
                effective.Min,
                effective.Max,
                stream,
                "dimension:" + agent.AgentId + ":" + pair.Key);
            provenance["agent." + agent.AgentId + ".dimensions." + pair.Key] = new GenesisProvenance(
                narrowed is not null ? GenesisSource.Scenario : GenesisSource.Preset,
                narrowed is not null ? "narrow:" + agent.CharacterDefinitionId : pair.Value.PresetId,
                rng.LastIndex(stream),
                null);
        }

        // Everything the new selection does not declare keeps its value. Rule-seeded dimensions are the normal case; a
        // dimension only the previous preset declared is the case this rule cannot re-derive.
        foreach (var pair in agent.Dimensions)
        {
            if (declared.ContainsKey(pair.Key))
            {
                continue;
            }

            var spec = DimensionRegistry.ResolveNumericSpec("agent", pair.Key.Split('.'))
                ?? throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{agent.AgentId}' has a value for '{pair.Key}', which is not a writable agent dimension.");

            if (pair.Value < spec.Min || pair.Value > spec.Max)
            {
                var sourceKey = "agent." + agent.AgentId + ".dimensions." + pair.Key;
                var recorded = provenance.TryGetValue(sourceKey, out var previousSource)
                    ? $" The seed records its source as {previousSource.Source} '{previousSource.Ref}'."
                    : string.Empty;
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{agent.AgentId}' value {pair.Value} for '{pair.Key}' is outside the registry bounds "
                    + $"[{spec.Min}, {spec.Max}] and the newly selected presets do not declare '{pair.Key}'. The value "
                    + "is a manual override or a draw from the previous preset selection, so it cannot be re-derived."
                    + recorded
                    + $" Re-roll the Cast section or edit the value into [{spec.Min}, {spec.Max}].");
            }

            dimensions[pair.Key] = pair.Value;
        }

        foreach (var dimension in GenesisDimensions.RequiredAgentDimensions)
        {
            if (!dimensions.ContainsKey(dimension))
            {
                throw new DramaConfigurationException(
                    "GEN-003",
                    $"Agent '{agent.AgentId}' has no source for required dimension '{dimension}' after the preset "
                    + "change (a preset range or a seed rule is required).");
            }
        }

        // The rest of the preset-drawn profile follows the same selection: the tag sets come straight from the new
        // presets, and the desire/fantasy pools and the soft limits are drawn on the same re-derivation stream after
        // the dimensions, so they are deterministic with it.
        var traitTags = personality.TraitTags is null
            ? new List<string>()
            : personality.TraitTags.ToList();
        var attractions = UnionAttractions(personality.Attractions, sexualSelf.Attractions);
        provenance.Remove("agent." + agent.AgentId + ".desires");
        provenance.Remove("agent." + agent.AgentId + ".fantasies");
        var desires = SamplePool(sexualSelf.Desires, agent, "desires", stream, rng, agent.PresetRefs.SexualSelf, provenance);
        var fantasies = SamplePool(sexualSelf.Fantasies, agent, "fantasies", stream, rng, agent.PresetRefs.SexualSelf, provenance);
        var limits = BuildLimits(definition, sexualSelf, agent);

        provenance["agent." + agent.AgentId + ".traitTags"] = new GenesisProvenance(
            GenesisSource.Preset,
            agent.PresetRefs.Personality,
            null,
            null);
        provenance["agent." + agent.AgentId + ".attractions"] = new GenesisProvenance(
            GenesisSource.Preset,
            agent.PresetRefs.Personality,
            null,
            null);
        provenance["agent." + agent.AgentId + ".limits"] = new GenesisProvenance(
            GenesisSource.Scenario,
            agent.CharacterDefinitionId,
            null,
            null);

        draws.AddRange(rng.Draws);
        return agent with
        {
            Dimensions = dimensions,
            Desires = desires,
            Fantasies = fantasies,
            Limits = limits,
            Attractions = attractions,
            TraitTags = traitTags,
        };
    }

    private static IReadOnlyList<string> SamplePool(
        PoolAndCount? poolAndCount,
        AgentSeed agent,
        string field,
        string stream,
        GenesisRng rng,
        string sexualSelfRef,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        if (poolAndCount is null)
        {
            return [];
        }

        if (poolAndCount.Pool.Count == 0)
        {
            if (poolAndCount.Count.Max > 0)
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{agent.AgentId}' has an empty {field} pool but a count range of [{poolAndCount.Count.Min}, {poolAndCount.Count.Max}].");
            }

            return [];
        }

        if (poolAndCount.Count.Min > poolAndCount.Pool.Count || poolAndCount.Count.Max < poolAndCount.Count.Min)
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"Agent '{agent.AgentId}' {field} count range [{poolAndCount.Count.Min}, {poolAndCount.Count.Max}] cannot be drawn from a pool of {poolAndCount.Pool.Count}.");
        }

        var count = rng.Count(
            poolAndCount.Count.Min,
            poolAndCount.Count.Max,
            stream,
            "count:" + agent.AgentId + ":" + field);
        var indexes = rng.WeightedDistinct(
            poolAndCount.Pool,
            count,
            stream,
            "tags:" + agent.AgentId + ":" + field);
        var tags = new List<string>(indexes.Count);
        foreach (var index in indexes)
        {
            tags.Add(poolAndCount.Pool[index].Tag);
        }

        provenance["agent." + agent.AgentId + "." + field] = new GenesisProvenance(
            GenesisSource.Preset,
            sexualSelfRef,
            rng.LastIndex(stream),
            null);
        return tags;
    }

    private static IReadOnlyList<Limit> BuildLimits(
        CharacterDefinition definition,
        CharacterPreset sexualSelf,
        AgentSeed agent)
    {
        if (definition.HardLimits is null)
        {
            throw new DramaConfigurationException(
                "GEN-006",
                $"Agent '{agent.AgentId}' does not declare its hard limits (an explicit empty list is valid).");
        }

        var limits = new List<Limit>(definition.HardLimits.Count);
        var hard = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tag in definition.HardLimits)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new DramaConfigurationException(
                    "GEN-006",
                    $"Agent '{agent.AgentId}' declares a blank hard limit tag.");
            }

            if (!hard.Add(tag))
            {
                throw new DramaConfigurationException(
                    "GEN-006",
                    $"Agent '{agent.AgentId}' declares hard limit '{tag}' more than once.");
            }

            limits.Add(new Limit(tag, true));
        }

        if (sexualSelf.SoftLimits is not null)
        {
            foreach (var tag in sexualSelf.SoftLimits)
            {
                if (hard.Contains(tag))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{agent.AgentId}' preset '{agent.PresetRefs.SexualSelf}' lists hard limit '{tag}' as a soft limit.");
                }

                limits.Add(new Limit(tag, false));
            }
        }

        return limits;
    }

    private static IReadOnlyList<string> UnionAttractions(
        IReadOnlyList<string>? first,
        IReadOnlyList<string>? second)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (first is not null)
        {
            foreach (var tag in first)
            {
                if (seen.Add(tag))
                {
                    result.Add(tag);
                }
            }
        }

        if (second is not null)
        {
            foreach (var tag in second)
            {
                if (seen.Add(tag))
                {
                    result.Add(tag);
                }
            }
        }

        return result;
    }

    private static CharacterPreset? FindPreset(GenesisInput input, string presetId, PresetLayer layer)
    {
        if (!input.Presets.TryGetValue(presetId, out var preset) || preset.Layer != layer)
        {
            return null;
        }

        return preset;
    }

    private static void AddRanges(
        SortedDictionary<string, (DimensionRange Range, string PresetId)> ranges,
        IReadOnlyList<DimensionRange> presetRanges,
        string presetId,
        string agentId)
    {
        foreach (var range in presetRanges)
        {
            if (!ranges.TryAdd(range.Path, (range, presetId)))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{agentId}' presets declare dimension '{range.Path}' more than once; one source per value. "
                    + "Choose a different preset combination or re-roll the Cast section.");
            }
        }
    }
}
