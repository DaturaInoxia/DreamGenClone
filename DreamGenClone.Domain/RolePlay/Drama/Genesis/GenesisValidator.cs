using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 8.3: the genesis validator. <see cref="Validate"/> enforces the blocking diagnostics (GEN-001, GEN-002,
/// GEN-003, GEN-004, GEN-005, GEN-006, GEN-007, GEN-008, GEN-010, GEN-011) against a draft or accepted seed;
/// <see cref="Warnings"/> computes the two non-blocking diagnostics (GEN-W01, GEN-W02). GEN-009 belongs to the
/// proposal validator because only a proposal can be outside its allowed set.
/// </summary>
public static class GenesisValidator
{
    public static void Validate(GenesisInput input, GenesisSeed seed, bool allowOpenPairs)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(seed);

        ValidateAgentSubset(input, seed);
        ValidatePresetRefs(input, seed);
        ValidateDeclaredHardLimits(input, seed);
        ValidateHardLimits(input, seed);
        ValidateBackstory(input, seed);
        ValidateDimensions(input, seed);
        ValidateDyads(input, seed, allowOpenPairs);
        ValidateCouples(input, seed);
        ValidateGenesisRules(input, seed);
    }

    private static void ValidateBackstory(GenesisInput input, GenesisSeed seed)
    {
        for (var i = 0; i < seed.Backstory.Count; i++)
        {
            var fact = seed.Backstory[i];
            if (!input.FactTypes.ContainsKey(fact.FactTypeId))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Backstory fact {i} references unknown fact type '{fact.FactTypeId}'.");
            }

            // Validate the argument values at the genesis boundary, before the seed is accepted: an edited or stored
            // seed must not smuggle a boolean/null JsonElement into step 0, where the next step's prompt would fail
            // with a message about a JSON node instead of this fact and argument.
            GenesisValues.NormalizeArgs(
                fact.Args,
                $"Backstory fact {i} of type '{fact.FactTypeId}'");
        }
    }

    // --- GEN-011: genesis output agents are a subset of the scenario cast. ---

    private static void ValidateAgentSubset(GenesisInput input, GenesisSeed seed)
    {
        var cast = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in input.Setup.Cast)
        {
            cast.Add(member.AgentId);
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            if (!cast.Contains(agent.AgentId))
            {
                throw new DramaConfigurationException(
                    "GEN-011",
                    $"Genesis agent '{agent.AgentId}' is not in the scenario cast; genesis never invents a cast (O-14).");
            }

            if (!seen.Add(agent.AgentId))
            {
                throw new DramaConfigurationException("GEN-011", $"Genesis lists agent '{agent.AgentId}' more than once.");
            }
        }

        foreach (var member in input.Setup.Cast)
        {
            if (member.Principal && !seen.Contains(member.AgentId))
            {
                throw new DramaConfigurationException(
                    "GEN-003",
                    $"Principal cast agent '{member.AgentId}' is missing from the genesis seed.");
            }

            foreach (var agent in seed.Agents)
            {
                if (!string.Equals(agent.AgentId, member.AgentId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(agent.CharacterDefinitionId, member.CharacterDefinitionId, StringComparison.Ordinal))
                {
                    throw new DramaConfigurationException(
                        "GEN-003",
                        $"Agent '{agent.AgentId}' uses character definition '{agent.CharacterDefinitionId}' but the cast binds '{member.CharacterDefinitionId}'.");
                }
            }
        }
    }

    // --- GEN-003: presets exist and have the right layer. ---

    private static void ValidatePresetRefs(GenesisInput input, GenesisSeed seed)
    {
        foreach (var agent in seed.Agents)
        {
            if (!input.Characters.ContainsKey(agent.CharacterDefinitionId))
            {
                throw new DramaConfigurationException(
                    "GEN-003",
                    $"Agent '{agent.AgentId}' references unknown character definition '{agent.CharacterDefinitionId}'.");
            }

            RequirePreset(input, agent, agent.PresetRefs.Personality, PresetLayer.Personality);
            RequirePreset(input, agent, agent.PresetRefs.SexualSelf, PresetLayer.SexualSelf);
            if (agent.PresetRefs.Circumstance is not null)
            {
                RequirePreset(input, agent, agent.PresetRefs.Circumstance, PresetLayer.Circumstance);
            }
        }
    }

    private static void RequirePreset(GenesisInput input, AgentSeed agent, string presetId, PresetLayer layer)
    {
        if (!input.Presets.TryGetValue(presetId, out var preset))
        {
            throw new DramaConfigurationException(
                "GEN-003",
                $"Agent '{agent.AgentId}' references unknown character preset '{presetId}'.");
        }

        if (preset.Layer != layer)
        {
            throw new DramaConfigurationException(
                "GEN-003",
                $"Agent '{agent.AgentId}' preset '{presetId}' has layer {preset.Layer}, expected {layer}.");
        }
    }

    // --- GEN-006 / GEN-010: hard limits are declared and copied unchanged. ---

    private static void ValidateDeclaredHardLimits(GenesisInput input, GenesisSeed seed)
    {
        foreach (var agent in seed.Agents)
        {
            var definition = input.Characters[agent.CharacterDefinitionId];
            if (definition.HardLimits is null)
            {
                throw new DramaConfigurationException(
                    "GEN-006",
                    $"Agent '{agent.AgentId}' does not declare its hard limits (an explicit empty list is valid).");
            }
        }
    }

    private static void ValidateHardLimits(GenesisInput input, GenesisSeed seed)
    {
        foreach (var agent in seed.Agents)
        {
            var definition = input.Characters[agent.CharacterDefinitionId];
            var seeded = new List<string>();
            foreach (var limit in agent.Limits)
            {
                if (limit.Hard)
                {
                    seeded.Add(limit.Tag);
                }
            }

            if (seeded.Count != definition.HardLimits.Count)
            {
                throw new DramaConfigurationException(
                    "GEN-010",
                    $"Agent '{agent.AgentId}' hard limits in the seed do not equal the character's hard limits (O-16).");
            }

            for (var i = 0; i < seeded.Count; i++)
            {
                if (!string.Equals(seeded[i], definition.HardLimits[i], StringComparison.Ordinal))
                {
                    throw new DramaConfigurationException(
                        "GEN-010",
                        $"Agent '{agent.AgentId}' hard limit '{seeded[i]}' does not equal the character's hard limit '{definition.HardLimits[i]}' (O-16).");
                }
            }
        }
    }

    // --- GEN-007: every value is inside its registry range and its preset range. ---

    private static void ValidateDimensions(GenesisInput input, GenesisSeed seed)
    {
        foreach (var agent in seed.Agents)
        {
            var definition = input.Characters[agent.CharacterDefinitionId];
            var selected = new List<CharacterPreset>();
            AddPreset(input, agent.PresetRefs.Personality, selected);
            AddPreset(input, agent.PresetRefs.SexualSelf, selected);
            if (agent.PresetRefs.Circumstance is not null)
            {
                AddPreset(input, agent.PresetRefs.Circumstance, selected);
            }

            var narrow = new SortedDictionary<string, DimensionRange>(StringComparer.Ordinal);
            if (definition.Narrow is not null)
            {
                foreach (var range in definition.Narrow)
                {
                    narrow[range.Path] = range;
                }
            }

            foreach (var pair in agent.Dimensions)
            {
                var spec = DimensionRegistry.ResolveNumericSpec("agent", pair.Key.Split('.'));
                if (spec is null)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{agent.AgentId}' has a value for '{pair.Key}', which is not a writable agent dimension.");
                }

                if (pair.Value < spec.Min || pair.Value > spec.Max)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{agent.AgentId}' value {pair.Value} for '{pair.Key}' is outside the registry bounds "
                        + $"[{spec.Min}, {spec.Max}]. {ValueSourceClause(seed, agent.AgentId, pair.Key)} "
                        + $"Edit the value into [{spec.Min}, {spec.Max}].");
                }

                DimensionRange? declared = null;
                foreach (var preset in selected)
                {
                    foreach (var range in preset.Ranges)
                    {
                        if (string.Equals(range.Path, pair.Key, StringComparison.Ordinal))
                        {
                            declared = range;
                        }
                    }
                }

                if (declared is not null)
                {
                    var effective = declared;
                    if (narrow.TryGetValue(pair.Key, out var narrowedRange))
                    {
                        if (narrowedRange.Min < declared.Min || narrowedRange.Max > declared.Max)
                        {
                            throw new DramaConfigurationException(
                                "GEN-007",
                                $"Agent '{agent.AgentId}' narrow range for '{pair.Key}' is outside the selected preset range.");
                        }

                        effective = narrowedRange;
                    }

                    if (pair.Value < effective.Min || pair.Value > effective.Max)
                    {
                        throw new DramaConfigurationException(
                            "GEN-007",
                            $"Agent '{agent.AgentId}' value {pair.Value} for '{pair.Key}' is outside the preset range "
                            + $"[{effective.Min}, {effective.Max}]. {ValueSourceClause(seed, agent.AgentId, pair.Key)} "
                            + $"Re-roll the Cast section or edit the value into [{effective.Min}, {effective.Max}].");
                    }
                }
            }
        }

        foreach (var dyad in seed.Dyads)
        {
            foreach (var pair in dyad.Vector)
            {
                if (!GenesisDimensions.IsDirectedDyadDimension(pair.Key) && !GenesisDimensions.IsSymmetricDyadDimension(pair.Key))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Dyad '{dyad.A}' -> '{dyad.B}' has a value for '{pair.Key}', which is not a dyad dimension.");
                }

                if (pair.Value < 0m || pair.Value > 100m)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Dyad '{dyad.A}' -> '{dyad.B}' value {pair.Value} for '{pair.Key}' is outside 0-100.");
                }
            }

            foreach (var dimension in GenesisDimensions.SymmetricDyadDimensions)
            {
                if (!dyad.Vector.ContainsKey(dimension))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Dyad '{dyad.A}' -> '{dyad.B}' has no value for symmetric dimension '{dimension}'.");
                }
            }

            foreach (var dimension in GenesisDimensions.DirectedDyadDimensions)
            {
                if (string.Equals(dimension, "power", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!dyad.Vector.ContainsKey(dimension))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Dyad '{dyad.A}' -> '{dyad.B}' has no value for directed dimension '{dimension}'.");
                }
            }
        }

        foreach (var couple in seed.Couples)
        {
            if (couple.Frequency < 0m || couple.Frequency > 100m
                || couple.Variety < 0m || couple.Variety > 100m
                || couple.InitiativeBalance < 0m || couple.InitiativeBalance > 100m)
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Couple '{couple.A}' + '{couple.B}' has a value outside 0-100.");
            }

            foreach (var pair in couple.Satisfaction)
            {
                if (pair.Value < 0m || pair.Value > 100m)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Couple '{couple.A}' + '{couple.B}' satisfaction for '{pair.Key}' is outside 0-100.");
                }
            }
        }
    }

    private static void AddPreset(GenesisInput input, string presetId, List<CharacterPreset> presets)
    {
        if (input.Presets.TryGetValue(presetId, out var preset))
        {
            presets.Add(preset);
        }
    }

    /// <summary>
    /// The operator-facing source of a dimension value (FIX-1 item 2): the seed's provenance names the preset the
    /// value was drawn from, so a stale value from the previous selection is distinguishable from a fresh draw instead
    /// of reading as a bare range violation. The action is on the caller's line because the two ranges differ.
    /// </summary>
    private static string ValueSourceClause(GenesisSeed seed, string agentId, string path)
    {
        var key = "agent." + agentId + ".dimensions." + path;
        if (!seed.Provenance.TryGetValue(key, out var provenance))
        {
            return "The seed records no source for this value, so it is a manual override.";
        }

        return $"The seed records its source as {provenance.Source} '{provenance.Ref}'; a value left over from a previous "
            + "preset selection or a manual override does not satisfy the selected preset's range.";
    }

    // --- GEN-004: every principal pair has an origin type. ---

    private static void ValidateDyads(GenesisInput input, GenesisSeed seed, bool allowOpenPairs)
    {
        var directed = new SortedDictionary<string, DyadSeed>(StringComparer.Ordinal);
        foreach (var dyad in seed.Dyads)
        {
            var key = GenesisCollections.DirectedKey(dyad.A, dyad.B);
            if (!directed.TryAdd(key, dyad))
            {
                throw new DramaConfigurationException("GEN-007", $"Genesis lists dyad '{key}' more than once.");
            }
        }

        foreach (var pair in input.Setup.Pairs)
        {
            var key = GenesisCollections.DirectedKey(pair.A, pair.B);
            if (!directed.TryGetValue(key, out var dyad))
            {
                if (pair.OriginTypeId is null && allowOpenPairs)
                {
                    continue;
                }

                throw new DramaConfigurationException(
                    "GEN-004",
                    $"Pair '{pair.A}' + '{pair.B}' has no origin type; the start is blocked until an origin type is chosen.");
            }

            if (dyad.OriginTypeId is null)
            {
                if (allowOpenPairs && pair.OriginTypeId is null)
                {
                    continue;
                }

                throw new DramaConfigurationException(
                    "GEN-004",
                    $"Pair '{pair.A}' + '{pair.B}' has no origin type in the seed.");
            }

            if (!input.OriginTypes.ContainsKey(dyad.OriginTypeId))
            {
                throw new DramaConfigurationException(
                    "GEN-004",
                    $"Pair '{pair.A}' + '{pair.B}' references unknown origin type '{dyad.OriginTypeId}'.");
            }

            if (pair.OriginTypeId is not null && !string.Equals(pair.OriginTypeId, dyad.OriginTypeId, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "GEN-004",
                    $"Pair '{pair.A}' + '{pair.B}' states origin '{pair.OriginTypeId}' but the seed records '{dyad.OriginTypeId}'.");
            }
        }
    }

    // --- GEN-005: every married couple has a marriage preset and its values. ---

    private static void ValidateCouples(GenesisInput input, GenesisSeed seed)
    {
        var byKey = new SortedDictionary<string, CoupleSeed>(StringComparer.Ordinal);
        foreach (var couple in seed.Couples)
        {
            var key = GenesisCollections.OrderedKey(couple.A, couple.B);
            if (!byKey.TryAdd(key, couple))
            {
                throw new DramaConfigurationException("GEN-005", $"Genesis lists couple '{key}' more than once.");
            }
        }

        foreach (var definition in input.Setup.Couples)
        {
            var key = GenesisCollections.OrderedKey(definition.A, definition.B);
            if (!byKey.ContainsKey(key))
            {
                throw new DramaConfigurationException(
                    "GEN-005",
                    $"Couple '{definition.A}' + '{definition.B}' has no marriage preset values in the seed.");
            }
        }

        foreach (var couple in seed.Couples)
        {
            if (!input.Presets.TryGetValue(couple.MarriagePresetRef, out var preset) || preset.Layer != PresetLayer.Marriage || preset.Couple is null)
            {
                throw new DramaConfigurationException(
                    "GEN-005",
                    $"Couple '{couple.A}' + '{couple.B}' references invalid marriage preset '{couple.MarriagePresetRef}'.");
            }

            if (!GenesisIntimacyTypes.IsValid(couple.Type))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Couple '{couple.A}' + '{couple.B}' has unknown sex-life type '{couple.Type}'.");
            }

            if (preset.Couple.Types.Count > 0 && !preset.Couple.Types.Contains(couple.Type, StringComparer.Ordinal))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Couple '{couple.A}' + '{couple.B}' has sex-life type '{couple.Type}', which the marriage preset does not allow.");
            }

            if (!couple.Satisfaction.ContainsKey(couple.A) || !couple.Satisfaction.ContainsKey(couple.B))
            {
                throw new DramaConfigurationException(
                    "GEN-005",
                    $"Couple '{couple.A}' + '{couple.B}' has no satisfaction value for both partners.");
            }
        }
    }

    // --- GEN-008: contradiction and requirement rules. ---

    private static void ValidateGenesisRules(GenesisInput input, GenesisSeed seed)
    {
        var state = GenesisCelStateFactory.FromSeed(input, seed);
        foreach (var rulePair in input.GenesisRules)
        {
            var rule = rulePair.Value;
            switch (rule.RuleKind)
            {
                case GenesisRuleKind.Contradiction:
                {
                    if (rule.Predicate is null)
                    {
                        throw new DramaConfigurationException("GEN-008", $"Contradiction rule '{rulePair.Key}' has no predicate.");
                    }

                    if (!GenesisCelPredicate.EvaluateCastPredicate(rule.Predicate, "genesisRule." + rulePair.Key + ".predicate", state))
                    {
                        continue;
                    }

                    if (IsResolved(rule, seed))
                    {
                        continue;
                    }

                    throw RuleError(rule, rulePair.Key, "Contradiction rule");
                }

                case GenesisRuleKind.Requirement:
                {
                    if (rule.Predicate is null)
                    {
                        throw new DramaConfigurationException("GEN-008", $"Requirement rule '{rulePair.Key}' has no predicate.");
                    }

                    if (GenesisCelPredicate.EvaluateCastPredicate(rule.Predicate, "genesisRule." + rulePair.Key + ".predicate", state))
                    {
                        continue;
                    }

                    throw RuleError(rule, rulePair.Key, "Requirement rule");
                }
            }
        }
    }

    private static bool IsResolved(GenesisRule rule, GenesisSeed seed)
    {
        if (rule.Resolutions is null)
        {
            return false;
        }

        foreach (var resolution in rule.Resolutions)
        {
            foreach (var fact in seed.Backstory)
            {
                if (string.Equals(fact.FactTypeId, resolution, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            foreach (var couple in seed.Couples)
            {
                if (string.Equals(couple.MarriagePresetRef, resolution, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            foreach (var agent in seed.Agents)
            {
                if (string.Equals(agent.PresetRefs.Personality, resolution, StringComparison.Ordinal)
                    || string.Equals(agent.PresetRefs.SexualSelf, resolution, StringComparison.Ordinal)
                    || string.Equals(agent.PresetRefs.Circumstance, resolution, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static DramaConfigurationException RuleError(GenesisRule rule, string ruleId, string what)
    {
        var code = rule.Code;
        if (code is null)
        {
            code = "GEN-008";
        }

        var message = rule.Message;
        if (message is null)
        {
            message = "no explanation is present in the seed.";
        }

        return new DramaConfigurationException(
            code,
            $"{what} '{ruleId}' fired: {message} Add one of the rule's resolutions to the backstory or change the seed.");
    }

    // --- warnings (GEN-W01, GEN-W02). ---

    public static IReadOnlyList<GenesisDiagnostic> Warnings(GenesisInput input, GenesisSeed seed)
    {
        var diagnostics = new List<GenesisDiagnostic>();
        var anyActive = false;
        foreach (var reason in seed.Reasons)
        {
            if (reason.Active)
            {
                anyActive = true;
                break;
            }
        }

        if (!anyActive)
        {
            diagnostics.Add(new GenesisDiagnostic(
                "GEN-W01",
                "Warning",
                "No reason track is active at the seed; the likely ending is that nothing happens (a valid basin).",
                "reasons",
                false));
        }

        var anyClick = false;
        foreach (var pair in input.Setup.Pairs)
        {
            foreach (var dyad in seed.Dyads)
            {
                if (!string.Equals(dyad.A, pair.A, StringComparison.Ordinal) || !string.Equals(dyad.B, pair.B, StringComparison.Ordinal))
                {
                    continue;
                }

                if (dyad.Vector.TryGetValue("attraction", out var attraction) && attraction >= GenesisClickBands.MidFloor)
                {
                    anyClick = true;
                    break;
                }
            }

            if (anyClick)
            {
                break;
            }
        }

        if (!anyClick)
        {
            diagnostics.Add(new GenesisDiagnostic(
                "GEN-W02",
                "Warning",
                "Nobody present is attractive to anyone: every checked pair's attraction is in the lowest band; a story where nothing happens is a valid basin.",
                "dyads",
                false));
        }

        return diagnostics;
    }
}

/// <summary>Rebuilds the read-only genesis CEL state from a draft or accepted seed.</summary>
public static class GenesisCelStateFactory
{
    public static GenesisCelState FromSeed(GenesisInput input, GenesisSeed seed)
    {
        var state = new GenesisCelState(input.Setup, input.Session);
        foreach (var agent in seed.Agents)
        {
            state.Agents[agent.AgentId] = agent;
        }

        foreach (var dyad in seed.Dyads)
        {
            state.Dyads[GenesisCollections.DirectedKey(dyad.A, dyad.B)] = dyad;
            var reverse = GenesisCollections.DirectedKey(dyad.B, dyad.A);
            if (!state.Dyads.ContainsKey(reverse))
            {
                state.Dyads[reverse] = dyad with { A = dyad.B, B = dyad.A };
            }
        }

        foreach (var couple in seed.Couples)
        {
            state.Couples[GenesisCollections.OrderedKey(couple.A, couple.B)] = couple;
        }

        state.SetReasons(seed.Reasons);

        var facts = new List<Fact>(seed.Backstory.Count);
        for (var i = 0; i < seed.Backstory.Count; i++)
        {
            var key = GenesisDraftBuilder.BackstoryProvenanceKey(i);
            if (!seed.Provenance.TryGetValue(key, out var provenance))
            {
                throw new DramaConfigurationException("GEN-007", $"Seed provenance is missing '{key}'.");
            }

            var definition = seed.Backstory[i];
            var owner = $"Backstory fact {i} of type '{definition.FactTypeId}'";
            facts.Add(new Fact(
                GenesisProposition.FactId(i, new PropositionSeed(
                    definition.FactTypeId,
                    GenesisValues.NormalizeArgs(definition.Args, owner),
                    definition.Truth,
                    definition.Channel)),
                definition.FactTypeId,
                GenesisValues.NormalizeArgs(definition.Args, owner),
                provenance.Source.ToString(),
                "Backstory",
                definition.Truth,
                0,
                0,
                false,
                null,
                null));
        }

        state.SetFacts(facts);
        return state;
    }
}
