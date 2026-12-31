using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.Templates;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

public static class ScenarioCastValidator
{
    public const int MaximumConfiguredOtherMen = 9;

    public static void Validate(ScenarioSetup setup, string scenarioId)
    {
        ArgumentNullException.ThrowIfNull(setup);

        if (setup.MaxOtherMen is not int maxOtherMen
            || maxOtherMen < 1
            || maxOtherMen > MaximumConfiguredOtherMen)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ScenarioSetup', EntryId='{scenarioId}', Field='maxOtherMen': is required and must be "
                + $"between 1 and {MaximumConfiguredOtherMen}; no capacity default is used.");
        }

        if (setup.Cast is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ScenarioSetup', EntryId='{scenarioId}', Field='cast': is required to validate maxOtherMen.");
        }

        var otherMen = setup.Cast
            .Where(member => DramaRoles.IsOtherMan(member.Role))
            .ToArray();

        if (otherMen.Length > maxOtherMen)
        {
            var agentIds = string.Join(", ", otherMen.Select(member => member.AgentId));
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ScenarioSetup', EntryId='{scenarioId}', Field='maxOtherMen': configured capacity "
                + $"{maxOtherMen} is below the {otherMen.Length} other men in cast [{agentIds}]; the cast is not truncated.");
        }
    }
}

/// <summary>
/// B-193 8.1 step 10 / DATA-MODEL 7: the deterministic identity of a genesis backstory fact. The id is derived from
/// the fact's canonical proposition key (DATA-MODEL 5.6) and its position in the seed's backstory list, so a replay
/// reproduces the same ids without a clock or a GUID in Domain code.
/// </summary>
public static class GenesisProposition
{
    public static string FactId(int index, PropositionSeed seed)
        => "genesis:" + index.ToString("D4", System.Globalization.CultureInfo.InvariantCulture) + ":" + Key(seed.FactTypeId, seed.Args);

    public static string Key(string factTypeId, SortedDictionary<string, object> args)
    {
        var pairs = new List<string>(args.Count);
        foreach (var pair in args)
        {
            pairs.Add(pair.Key + "=" + Value(pair.Value));
        }

        return factTypeId + "(" + string.Join(',', pairs) + ")";
    }

    private static string Value(object value)
    {
        return value switch
        {
            string text => text,
            decimal number => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            int number => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            long number => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
            bool flag => flag ? "true" : "false",
            _ => throw new DramaConfigurationException("GEN-007", $"Unsupported proposition argument value type '{value.GetType().Name}'."),
        };
    }
}

/// <summary>
/// B-193 8.1 steps 1-5: the pure, seeded genesis draft builder. It validates the setup (GEN-001, GEN-002, GEN-003,
/// GEN-005, GEN-006, GEN-007), lists the values no source declares (step 3), draws one preset per layer and samples
/// every numeric value, desire set, fantasy set, click vector, and need/affect start value (steps 4-5), and seeds the
/// backstory. The only gap it can leave open is an origin type the scenario does not state (GEN-004), which the step-6
/// proposal fills; every other required value is validated here. Hard limits are copied unchanged (O-16) and no agent
/// is created beyond the scenario cast (O-14).
/// </summary>
public static class GenesisDraftBuilder
{
    public static GenesisDraft Build(GenesisInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        ValidateSetup(input);

        var rng = new GenesisRng(input.SeedValue);
        var provenance = new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal);

        var agents = BuildAgents(input, rng, provenance);
        var celState = new GenesisCelState(input.Setup, input.Session);
        foreach (var pair in agents)
        {
            celState.Agents[pair.Key] = pair.Value;
        }

        ApplySeedRules(input, agents, celState, provenance, GenesisRuleKind.NeedSeed);
        ApplySeedRules(input, agents, celState, provenance, GenesisRuleKind.AffectSeed);
        RequireEveryRequiredDimension(agents);

        var couples = BuildCouples(input, rng, agents, provenance);
        foreach (var couple in couples)
        {
            celState.Couples[GenesisCollections.OrderedKey(couple.Seed.A, couple.Seed.B)] = couple.Seed;
        }

        var backstory = new List<BackstoryEntry>();
        var dyads = BuildDyads(input, rng, celState, agents, couples, provenance, backstory);

        celState.SetFacts(ToFacts(backstory));
        var reasons = BuildReasons(input, agents, celState, provenance);

        var backstoryPropositions = new List<PropositionSeed>(backstory.Count);
        for (var i = 0; i < backstory.Count; i++)
        {
            backstoryPropositions.Add(backstory[i].Seed);
            provenance[BackstoryProvenanceKey(i)] = new GenesisProvenance(
                backstory[i].Source,
                backstory[i].Ref,
                backstory[i].StreamDraw,
                backstory[i].LlmCallId);
        }

        var dyadSeeds = new List<DyadSeed>(dyads.Count);
        foreach (var pair in dyads)
        {
            dyadSeeds.Add(new DyadSeed(
                pair.Value.A,
                pair.Value.B,
                pair.Value.OriginTypeId,
                new SortedDictionary<string, decimal>(pair.Value.Vector, StringComparer.Ordinal),
                GenesisHistory.ForPair(backstoryPropositions, provenance, pair.Value.A, pair.Value.B)));
        }

        var gaps = BuildGaps(input);
        var diagnostics = new List<GenesisDiagnostic>();
        diagnostics.AddRange(gaps.Select(g => new GenesisDiagnostic("GEN-004", "Error", g.Message, g.Field, true)));

        var seed = new GenesisSeed(
            input.SessionId,
            input.ScenarioId,
            input.SetupVersion,
            CopyVersions(input.PinnedCatalog),
            input.SeedValue,
            input.Mode,
            null,
            null,
            agents.Values.ToList(),
            dyadSeeds,
            couples.Select(c => c.Seed).ToList(),
            BuildArrangement(input, provenance),
            backstoryPropositions,
            reasons,
            diagnostics,
            provenance,
            [],
            null,
            rng.Draws.ToList(),
            null);

        seed = seed with { Diagnostics = SeedDiagnostics(input, seed) };
        GenesisValidator.Validate(input, seed, allowOpenPairs: true);
        return new GenesisDraft(seed, gaps);
    }

    public static IReadOnlyList<GenesisDiagnostic> SeedDiagnostics(
        GenesisInput input,
        GenesisSeed seed,
        IReadOnlyList<GenesisDiagnostic>? extraWarnings = null)
    {
        var diagnostics = new List<GenesisDiagnostic>();
        diagnostics.AddRange(BuildGaps(input, seed).Select(g => new GenesisDiagnostic("GEN-004", "Error", g.Message, g.Field, true)));
        diagnostics.AddRange(GenesisValidator.Warnings(input, seed));

        // GENESIS-TOLERANT (2026-11-22): a warning computed OUTSIDE the seed (a dropped proposed backstory fact) cannot be
        // re-derived from the seed, so the caller carries it. The two derived warnings are recomputed above and never
        // duplicated.
        if (extraWarnings is not null)
        {
            diagnostics.AddRange(extraWarnings);
        }

        return diagnostics;
    }

    private static IReadOnlyList<GenesisGap> BuildGaps(GenesisInput input)
        => BuildGaps(input, null);

    private static IReadOnlyList<GenesisGap> BuildGaps(GenesisInput input, GenesisSeed? seed)
    {
        var gaps = new List<GenesisGap>();
        foreach (var pair in input.Setup.Pairs)
        {
            if (pair.OriginTypeId is not null)
            {
                continue;
            }

            if (seed is not null)
            {
                var filled = false;
                foreach (var dyad in seed.Dyads)
                {
                    if (string.Equals(dyad.A, pair.A, StringComparison.Ordinal)
                        && string.Equals(dyad.B, pair.B, StringComparison.Ordinal)
                        && dyad.OriginTypeId is not null)
                    {
                        filled = true;
                        break;
                    }
                }

                if (filled)
                {
                    continue;
                }
            }

            gaps.Add(new GenesisGap(
                "GEN-004",
                "pairs[" + pair.A + "|" + pair.B + "].originTypeId",
                $"Pair '{pair.A}' + '{pair.B}' has no origin type yet. The genesis proposal fills it; the start is blocked until then."));
        }

        return gaps;
    }

    private static IReadOnlyList<Fact> ToFacts(IReadOnlyList<BackstoryEntry> backstory)
    {
        var facts = new List<Fact>(backstory.Count);
        for (var i = 0; i < backstory.Count; i++)
        {
            var entry = backstory[i];
            var args = GenesisValues.NormalizeArgs(
                entry.Seed.Args,
                $"Backstory fact {i} of type '{entry.Seed.FactTypeId}'");
            var normalized = new PropositionSeed(entry.Seed.FactTypeId, args, entry.Seed.Truth, entry.Seed.Channel);
            facts.Add(new Fact(
                GenesisProposition.FactId(i, normalized),
                normalized.FactTypeId,
                args,
                entry.Source.ToString(),
                "Backstory",
                normalized.Truth,
                0,
                0,
                false,
                null,
                null));
        }

        return facts;
    }

    // --- steps 1-2: setup validation (GEN-001, GEN-002). ---

    private static void ValidateSetup(GenesisInput input)
    {
        ScenarioCastValidator.Validate(input.Setup, input.ScenarioId);

        if (input.Setup.Cast.Count == 0)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"ScenarioSetup '{input.ScenarioId}' has no starting cast; genesis never invents a cast (O-14).");
        }

        var castRoles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in input.Setup.Cast)
        {
            castRoles.Add(member.Role);
        }

        foreach (var role in input.BoundRoleIds)
        {
            // MULTIPLE OTHER MEN (2026-11-23): the other slots are one pool; a bound `other2` is filled by the cast's
            // `other` member and vice versa.
            if (!castRoles.Any(castRole => DramaRoles.CastFills(castRole, role)))
            {
                throw new DramaConfigurationException(
                    "GEN-002",
                    $"Bound role '{role}' is not filled by any cast member of scenario '{input.ScenarioId}'.");
            }
        }
    }

    // --- step 3/4: preset selection, sampling, and desire/fantasy sets. ---

    private static SortedDictionary<string, AgentSeed> BuildAgents(
        GenesisInput input,
        GenesisRng rng,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        var agents = new SortedDictionary<string, AgentSeed>(StringComparer.Ordinal);

        foreach (var member in input.Setup.Cast)
        {
            if (agents.ContainsKey(member.AgentId))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"ScenarioSetup cast lists agent '{member.AgentId}' more than once.");
            }

            if (!input.Characters.TryGetValue(member.CharacterDefinitionId, out var definition))
            {
                throw new DramaConfigurationException(
                    "GEN-003",
                    $"Agent '{member.AgentId}' has no character definition '{member.CharacterDefinitionId}'.");
            }

            if (definition.HardLimits is null)
            {
                throw new DramaConfigurationException(
                    "GEN-006",
                    $"Agent '{member.AgentId}' does not declare its hard limits (an explicit empty list is valid).");
            }

            var selected = SelectPresets(input, member, definition, rng);
            var speechProfile = SelectSpeechProfile(member, definition, rng, provenance);

            var dimensions = SampleDimensions(input, member, definition, selected, rng, provenance);
            var desires = SamplePool(selected.SexualSelf.Desires, selected.SexualSelfId, member.AgentId, "desires", rng, provenance);
            var fantasies = SamplePool(selected.SexualSelf.Fantasies, selected.SexualSelfId, member.AgentId, "fantasies", rng, provenance);
            var limits = BuildLimits(member, definition, selected);
            var traitTags = selected.Personality.TraitTags;
            var attractions = UnionAttractions(selected.Personality.Attractions, selected.SexualSelf.Attractions);

            provenance["agent." + member.AgentId + ".limits"] =
                new GenesisProvenance(GenesisSource.Scenario, member.CharacterDefinitionId, null, null);
            provenance["agent." + member.AgentId + ".traitTags"] =
                new GenesisProvenance(GenesisSource.Preset, selected.PersonalityId, null, null);
            provenance["agent." + member.AgentId + ".attractions"] =
                new GenesisProvenance(GenesisSource.Preset, selected.PersonalityId, null, null);

            agents[member.AgentId] = new AgentSeed(
                member.AgentId,
                member.Role,
                member.Control == CastControl.OperatorChoice ? AgentControl.Operator : AgentControl.Engine,
                member.Principal,
                member.DisplayName,
                member.CharacterDefinitionId,
                new GenesisPresetRefs(selected.PersonalityId, selected.SexualSelfId, selected.CircumstanceId),
                dimensions,
                desires,
                fantasies,
                limits,
                attractions,
                traitTags is null ? [] : traitTags.ToList(),
                definition.Voice,
                speechProfile);
        }

        return agents;
    }

    private static SelectedPresets SelectPresets(
        GenesisInput input,
        CastMember member,
        CharacterDefinition definition,
        GenesisRng rng)
    {
        var personality = SelectPreset(input, definition.Presets.Personality, PresetLayer.Personality, member.AgentId, "personality", "GEN-003", rng);
        var sexualSelf = SelectPreset(input, definition.Presets.SexualSelf, PresetLayer.SexualSelf, member.AgentId, "sexualSelf", "GEN-003", rng);

        CharacterPreset? circumstance = null;
        var circumstanceId = (string?)null;
        if (definition.Presets.Circumstance is not null)
        {
            var selectedCircumstance = SelectPreset(input, definition.Presets.Circumstance, PresetLayer.Circumstance, member.AgentId, "circumstance", "GEN-003", rng);
            circumstance = selectedCircumstance.Preset;
            circumstanceId = selectedCircumstance.Id;
        }

        return new SelectedPresets(
            personality.Id,
            sexualSelf.Id,
            circumstanceId,
            personality.Preset,
            sexualSelf.Preset,
            circumstance);
    }

    private static SelectedPresetOption SelectPreset(
        GenesisInput input,
        PresetOptions? options,
        PresetLayer layer,
        string ownerId,
        string field,
        string code,
        GenesisRng rng)
    {
        if (options is null || options.Options is null || options.Options.Count == 0)
        {
            throw new DramaConfigurationException(code, $"'{ownerId}' has no '{field}' preset options.");
        }

        if (options.Options.Count == 1)
        {
            var single = options.Options[0].PresetId;
            return new SelectedPresetOption(single, RequirePreset(input, single, layer, ownerId, field, code));
        }

        var weights = new List<decimal>(options.Options.Count);
        foreach (var option in options.Options)
        {
            weights.Add(option.Weight);
        }

        var index = rng.WeightedIndex(weights, GenesisRng.SampleStream, "preset:" + ownerId + ":" + field);
        var presetId = options.Options[index].PresetId;
        return new SelectedPresetOption(presetId, RequirePreset(input, presetId, layer, ownerId, field, code));
    }

    private static CharacterPreset RequirePreset(
        GenesisInput input,
        string presetId,
        PresetLayer layer,
        string ownerId,
        string field,
        string code)
    {
        if (!input.Presets.TryGetValue(presetId, out var preset))
        {
            throw new DramaConfigurationException(
                code,
                $"'{ownerId}' field '{field}' references unknown character preset '{presetId}'.");
        }

        if (preset.Layer != layer)
        {
            throw new DramaConfigurationException(
                code,
                $"'{ownerId}' field '{field}' references preset '{presetId}' whose layer is {preset.Layer}, not {layer}.");
        }

        return preset;
    }

    /// <summary>
    /// D-437 (§0 ruling 11): the per-session speech draw. When the character's definition authors weighted
    /// <c>speechOptions</c>, one is drawn on the genesis sample stream (the personality-preset rail) and pinned on the
    /// agent seed; the review shows it and the accepted seed carries it. A definition without options draws nothing —
    /// its standing profile governs, and the seed carries null.
    /// </summary>
    private static SpeechProfile? SelectSpeechProfile(
        CastMember member,
        CharacterDefinition definition,
        GenesisRng rng,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        // D-512 / D-525: the definition is role-agnostic; the cast binding decides the ladders. A standing or drawn band
        // above the role's ceiling fails by name here (and again at the prompt build), never silently lowered.
        if (definition.SpeechProfile is { } standing)
        {
            SpeechAdorationRules.Validate(member.Role, standing.Adoration, member.AgentId);
            SpeechHusbandReferenceRules.Validate(member.Role, standing.HusbandReference, member.AgentId);
        }

        if (definition.SpeechOptions is not { Count: > 0 } options)
        {
            return null;
        }

        var weights = new List<decimal>(options.Count);
        foreach (var option in options)
        {
            weights.Add(option.Weight);
        }

        var index = rng.WeightedIndex(weights, GenesisRng.SampleStream, "speech:" + member.AgentId);
        var profile = options[index].Profile;
        SpeechAdorationRules.Validate(member.Role, profile.Adoration, member.AgentId);
        SpeechHusbandReferenceRules.Validate(member.Role, profile.HusbandReference, member.AgentId);
        provenance["agent." + member.AgentId + ".speechProfile"] =
            new GenesisProvenance(GenesisSource.Scenario, member.CharacterDefinitionId, rng.LastIndex(GenesisRng.SampleStream), null);
        return profile;
    }

    private static SortedDictionary<string, decimal> SampleDimensions(
        GenesisInput input,
        CastMember member,
        CharacterDefinition definition,
        SelectedPresets selected,
        GenesisRng rng,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        // B-193 section 2: one effective range per value. The selected layers are merged by precedence (Circumstance >
        // SexualSelf > Personality); GenesisPresetRanges is the one place that rule lives, shared with the preset-change
        // repair, so a dimension's winning preset is the same in a fresh draft and after an operator edit.
        var selections = new List<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)>
        {
            (selected.PersonalityId, PresetLayer.Personality, selected.Personality.Ranges),
            (selected.SexualSelfId, PresetLayer.SexualSelf, selected.SexualSelf.Ranges),
        };
        if (selected.Circumstance is not null && selected.CircumstanceId is not null)
        {
            selections.Add((selected.CircumstanceId, PresetLayer.Circumstance, selected.Circumstance.Ranges));
        }

        var ranges = GenesisPresetRanges.Merge(selections);

        var narrow = new SortedDictionary<string, DimensionRange>(StringComparer.Ordinal);
        if (definition.Narrow is not null)
        {
            foreach (var range in definition.Narrow)
            {
                if (!narrow.TryAdd(range.Path, range))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{member.AgentId}' narrows '{range.Path}' more than once.");
                }
            }
        }

        var dimensions = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var pair in ranges)
        {
            var range = pair.Value.Range;
            var effective = range;
            var narrowed = narrow.ContainsKey(pair.Key);
            if (narrowed)
            {
                var narrowRange = narrow[pair.Key];
                if (narrowRange.Min < range.Min || narrowRange.Max > range.Max)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{member.AgentId}' narrow range [{narrowRange.Min}, {narrowRange.Max}] for '{pair.Key}' is outside preset range [{range.Min}, {range.Max}].");
                }

                effective = narrowRange;
            }

            var spec = ResolveAgentSpec(pair.Key, "Agent '" + member.AgentId + "' preset range");
            if (effective.Min < spec.Min || effective.Max > spec.Max)
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{member.AgentId}' range [{effective.Min}, {effective.Max}] for '{pair.Key}' is outside the registry bounds [{spec.Min}, {spec.Max}].");
            }

            dimensions[pair.Key] = rng.Range(effective.Min, effective.Max, GenesisRng.SampleStream, "dimension:" + member.AgentId + ":" + pair.Key);
            var sourceRef = narrowed ? "narrow:" + member.CharacterDefinitionId : pair.Value.PresetId;
            var provenanceSource = narrowed ? GenesisSource.Scenario : GenesisSource.Preset;
            provenance["agent." + member.AgentId + ".dimensions." + pair.Key] =
                new GenesisProvenance(provenanceSource, sourceRef, rng.LastIndex(GenesisRng.SampleStream), null);
        }

        foreach (var pair in narrow)
        {
            if (!ranges.ContainsKey(pair.Key))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Agent '{member.AgentId}' narrows '{pair.Key}', which no selected preset declares.");
            }
        }

        // FINISH-SYSTEM-DESIGN B.5.7 / B.1 (S1): project the eleven body/technique attributes and the two zero-seeded
        // finish numbers for EVERY cast member. A preset range wins where one exists (vaginocervicalResponsiveness is a
        // preset-range dimension, H.2.2); otherwise the descriptive attribute is the source, and a BLANK attribute is
        // written as its documented default WITH the 'attribute-default' provenance - "blank is not average" is
        // respected by recording that it was defaulted, not by hiding it. Every one of them must be written: a CEL read
        // of a missing agent dimension throws DRAMA-CEL-003 inside a precondition and the selector does not catch it.
        foreach (var scale in PhysicalAttributesMapping.All)
        {
            if (dimensions.ContainsKey(scale.Dimension))
            {
                continue;
            }

            var (value, provenanceRef) = PhysicalAttributesMapping.Project(scale.Dimension, definition.PhysicalAttributes);
            dimensions[scale.Dimension] = value;
            provenance["agent." + member.AgentId + ".dimensions." + scale.Dimension] =
                new GenesisProvenance(GenesisSource.Genesis, provenanceRef, null, null);
        }

        WriteSeedDefault("affect.oversensitivity", 0m, "finish:oversensitivity", dimensions, provenance, member.AgentId);
        WriteSeedDefault("memory.lastFinishIntensity", 0m, "finish:memory", dimensions, provenance, member.AgentId);
        // D-583: venturesome is preset-supplied for the wives (cover reads it); every other agent gets the neutral 50 so
        // the CEL read in cover's interest is total and never throws DRAMA-CEL-003. WriteSeedDefault skips an existing
        // value, so a wife's preset range wins over this default.
        WriteSeedDefault("affect.venturesome", 50m, "dimension-default:venturesome", dimensions, provenance, member.AgentId);
        // NEGLECT-CRACK / REFUSAL-WEAR (2026-11-22): the two bookkeeping accumulators start at 0 for every cast member.
        // They are state the NIGHT builds (the husband's inattention, her refusals), not character traits, so no preset
        // ranges them and no seed rule samples them; the zero start is written here with its own provenance so a CEL
        // precondition that reads either cannot throw DRAMA-CEL-003 on beat 1.
        WriteSeedDefault("need.attentionDeficit", 0m, "dimension-default:attentionDeficit", dimensions, provenance, member.AgentId);
        WriteSeedDefault("refusalBump", 0m, "dimension-default:refusalBump", dimensions, provenance, member.AgentId);
        // THE CHEATING GRADIENT (2026-11-23): the highest betrayal weight she has committed starts at 0 for every cast
        // member. It is state the NIGHT builds (the commit-stage BetrayalPass), not a trait, so no preset ranges it and no
        // seed rule samples it; the zero start is written here so the confession's read of it cannot throw on beat 1.
        WriteSeedDefault("betrayalGravity", 0m, "dimension-default:betrayalGravity", dimensions, provenance, member.AgentId);
        // HUSBAND-KNOWLEDGE (2026-11-23): the acceptance ladder starts at unaware for every cast member. It is state the
        // NIGHT builds from evidence (the commit-stage acceptance pass), not a sampled disposition, so no preset ranges it
        // and the zero start is written here with its own provenance.
        WriteSeedDefault("disposition.acceptance", 0m, "dimension-default:acceptance", dimensions, provenance, member.AgentId);
        // Self-regard is a core disposition the finish tier reads (the comply gate) and every principal preset supplies;
        // a background guest's presets may not. A prose-originated fact naming a guest reaches that fact type's effects,
        // and a missing dimension there throws DRAMA-CEL-003 at the COMMIT stage and kills the step (session
        // 4c4cf8b1-follow-up seed 103, beat 10, exclusion-felt(a=Marcus)). Seed the neutral 50 with an explicit
        // provenance so genesis really does write every dimension a fact effect can read; content can still tune it.
        WriteSeedDefault("disposition.selfRegard", 50m, "dimension-default:selfRegard", dimensions, provenance, member.AgentId);

        // EMERGENT-SELECTION / HUSBAND-KNOWLEDGE (2026-11-23): the spark formulas and the acceptance ladder read a whole
        // husband/wife disposition set, and the preset ranges are sparse — a character preset that does not author one of
        // these would make a CEL read throw DRAMA-CEL-003 inside selection and kill the step (the same defect that made
        // selfRegard a seed default above). Each missing dimension is therefore written with a neutral value and its own
        // provenance; a preset range or a seed rule still wins, so this changes nothing a character preset authored.
        // The neutral value is the one that switches the matching placeholder OFF (0 compersion / encouragement /
        // humiliation / voyeurism / exhibitionism / jealousy), never a state the night was not given.
        WriteSeedDefault("disposition.attentiveness", 50m, "dimension-default:attentiveness", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.perceptiveness", 50m, "dimension-default:perceptiveness", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.jealousy", 0m, "dimension-default:jealousy", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.compersion", 0m, "dimension-default:compersion", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.voyeurism", 0m, "dimension-default:voyeurism", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.encouragement", 0m, "dimension-default:encouragement", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.humiliation", 0m, "dimension-default:humiliation", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.exhibitionism", 0m, "dimension-default:exhibitionism", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.warmth", 50m, "dimension-default:warmth", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.riskTolerance", 50m, "dimension-default:riskTolerance", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.manipulativeness", 50m, "dimension-default:manipulativeness", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.receptivity", 50m, "dimension-default:receptivity", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.discretion", 50m, "dimension-default:discretion", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.assertiveness", 50m, "dimension-default:assertiveness", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.boundaryFirmness", 50m, "dimension-default:boundaryFirmness", dimensions, provenance, member.AgentId);
        WriteSeedDefault("disposition.conscience", 50m, "dimension-default:conscience", dimensions, provenance, member.AgentId);

        // AWAKENING COMPLETE (2026-11-23): theme 5's three readings. Every WIFE preset ranges them (so the value the
        // transformation moves is sampled from the character the operator chose), but every other cast member needs a
        // value too: a drift or an act that reads the dimension on an agent whose preset did not author it must read a
        // number, not throw DRAMA-CEL-003. The neutral 50 is the middle of each band — never a state the night was not
        // given — and a preset range always wins because WriteSeedDefault does not overwrite.
        WriteSeedDefault("disposition.standards", 50m, "dimension-default:standards", dimensions, provenance, member.AgentId);
        WriteSeedDefault("need.climax", 50m, "dimension-default:climax", dimensions, provenance, member.AgentId);
        WriteSeedDefault("need.toGive", 50m, "dimension-default:toGive", dimensions, provenance, member.AgentId);

        return dimensions;
    }

    /// <summary>
    /// Writes one of the S1 number seeds that are not descriptive attributes (oversensitivity and the finish memory start
    /// at 0). It does not overwrite a preset range or a seed rule for the same path, so content can still tune it.
    /// </summary>
    private static void WriteSeedDefault(
        string dimension,
        decimal value,
        string provenanceRef,
        SortedDictionary<string, decimal> dimensions,
        SortedDictionary<string, GenesisProvenance> provenance,
        string agentId)
    {
        if (dimensions.ContainsKey(dimension))
        {
            return;
        }

        dimensions[dimension] = value;
        provenance["agent." + agentId + ".dimensions." + dimension] =
            new GenesisProvenance(GenesisSource.Genesis, provenanceRef, null, null);
    }

    private static NumericSpec ResolveAgentSpec(string path, string what)
    {
        var spec = DimensionRegistry.ResolveNumericSpec("agent", path.Split('.'));
        if (spec is null)
        {
            throw new DramaConfigurationException("GEN-007", $"{what}: '{path}' is not a writable agent dimension in the registry.");
        }

        return spec;
    }

    private static IReadOnlyList<string> SamplePool(
        PoolAndCount? poolAndCount,
        string presetId,
        string agentId,
        string field,
        GenesisRng rng,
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
                    $"Agent '{agentId}' has an empty {field} pool but a count range of [{poolAndCount.Count.Min}, {poolAndCount.Count.Max}].");
            }

            return [];
        }

        if (poolAndCount.Count.Min > poolAndCount.Pool.Count || poolAndCount.Count.Max < poolAndCount.Count.Min)
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"Agent '{agentId}' {field} count range [{poolAndCount.Count.Min}, {poolAndCount.Count.Max}] cannot be drawn from a pool of {poolAndCount.Pool.Count}.");
        }

        var count = rng.Count(poolAndCount.Count.Min, poolAndCount.Count.Max, GenesisRng.SampleStream, "count:" + agentId + ":" + field);
        var indexes = rng.WeightedDistinct(poolAndCount.Pool, count, GenesisRng.SampleStream, "tags:" + agentId + ":" + field);
        var tags = new List<string>(indexes.Count);
        foreach (var index in indexes)
        {
            tags.Add(poolAndCount.Pool[index].Tag);
        }

        provenance["agent." + agentId + "." + field] =
            new GenesisProvenance(GenesisSource.Preset, presetId, rng.LastIndex(GenesisRng.SampleStream), null);
        return tags;
    }

    private static IReadOnlyList<Limit> BuildLimits(CastMember member, CharacterDefinition definition, SelectedPresets selected)
    {
        var limits = new List<Limit>(definition.HardLimits.Count);
        var hard = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tag in definition.HardLimits)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new DramaConfigurationException("GEN-006", $"Agent '{member.AgentId}' declares a blank hard limit tag.");
            }

            if (!hard.Add(tag))
            {
                throw new DramaConfigurationException("GEN-006", $"Agent '{member.AgentId}' declares hard limit '{tag}' more than once.");
            }

            limits.Add(new Limit(tag, true));
        }

        if (selected.SexualSelf.SoftLimits is not null)
        {
            foreach (var tag in selected.SexualSelf.SoftLimits)
            {
                if (hard.Contains(tag))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Agent '{member.AgentId}' preset '{selected.SexualSelfId}' lists hard limit '{tag}' as a soft limit.");
                }

                limits.Add(new Limit(tag, false));
            }
        }

        return limits;
    }

    private static IReadOnlyList<string> UnionAttractions(IReadOnlyList<string>? first, IReadOnlyList<string>? second)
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

    // --- step 5: need / affect start values. ---

    /// <summary>
    /// D-064 (2026-11-26): SEED AFFECT FROM THE FINAL DIMENSIONS, NOT THE PRE-PRESET ONES. Measured: the arousal rule read
    /// libido 47.67 at seed time and the session ran with 81.34, because a preset override re-samples the preset-drawn
    /// dimensions AFTER the seed rules have run - so an affect value derived from disposition was derived from a cast that no
    /// longer exists. This re-applies the affect seeds to the seed's own agents, and the caller runs it once the preset
    /// re-derivation is finished.
    /// </summary>
    public static GenesisSeed ReapplyAffectSeeds(GenesisInput input, GenesisSeed seed)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(seed);

        var agents = new SortedDictionary<string, AgentSeed>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            agents[agent.AgentId] = agent;
        }

        var celState = new GenesisCelState(input.Setup, input.Session);
        foreach (var pair in agents)
        {
            celState.Agents[pair.Key] = pair.Value;
        }

        var provenance = new SortedDictionary<string, GenesisProvenance>(seed.Provenance, StringComparer.Ordinal);
        ApplySeedRules(input, agents, celState, provenance, GenesisRuleKind.AffectSeed);

        var ordered = new List<AgentSeed>(seed.Agents.Count);
        foreach (var agent in seed.Agents)
        {
            ordered.Add(agents[agent.AgentId]);
        }

        return seed with { Agents = ordered, Provenance = provenance };
    }

    private static void ApplySeedRules(
        GenesisInput input,
        SortedDictionary<string, AgentSeed> agents,
        GenesisCelState celState,
        SortedDictionary<string, GenesisProvenance> provenance,
        GenesisRuleKind kind)
    {
        foreach (var pair in input.GenesisRules)
        {
            var rule = pair.Value;
            if (rule.RuleKind != kind)
            {
                continue;
            }

            if (rule.Target is null)
            {
                throw new DramaConfigurationException("GEN-007", $"Genesis rule '{pair.Key}' has no target.");
            }

            var target = rule.Target;
            if (!GenesisDimensions.IsAgentDimension(target))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Genesis rule '{pair.Key}' targets '{target}', which is not a seeded agent dimension.");
            }

            if (rule.Value is null)
            {
                throw new DramaConfigurationException("GEN-007", $"Genesis rule '{pair.Key}' has no value expression.");
            }

            var spec = ResolveAgentSpec(target, "Genesis rule '" + pair.Key + "'");
            foreach (var agentId in agents.Keys)
            {
                var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal) { ["self"] = agentId };
                var value = GenesisCelPredicate.EvaluateValue(rule.Value, "genesisRule." + pair.Key + ".value", celState, bindings);
                if (value is not decimal number)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Genesis rule '{pair.Key}' evaluated to a non-number for agent '{agentId}'.");
                }

                if (number < spec.Min || number > spec.Max)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Genesis rule '{pair.Key}' produced {number} for agent '{agentId}' '{target}', outside the registry bounds [{spec.Min}, {spec.Max}].");
                }

                agents[agentId].Dimensions[target] = number;
                provenance["agent." + agentId + ".dimensions." + target] =
                    new GenesisProvenance(GenesisSource.Rule, pair.Key, null, null);
            }
        }
    }

    private static void RequireEveryRequiredDimension(SortedDictionary<string, AgentSeed> agents)
    {
        foreach (var pair in agents)
        {
            foreach (var dimension in GenesisDimensions.RequiredAgentDimensions)
            {
                if (!pair.Value.Dimensions.ContainsKey(dimension))
                {
                    throw new DramaConfigurationException(
                        "GEN-003",
                        $"Agent '{pair.Key}' has no source for required dimension '{dimension}' (a preset range or a seed rule is required).");
                }
            }
        }
    }

    // --- step 4/5: couples (GEN-005, GEN-007). ---

    private static List<CoupleBuild> BuildCouples(
        GenesisInput input,
        GenesisRng rng,
        SortedDictionary<string, AgentSeed> agents,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        var couples = new List<CoupleBuild>();
        var keys = new HashSet<string>(StringComparer.Ordinal);

        for (var coupleIndex = 0; coupleIndex < input.Setup.Couples.Count; coupleIndex++)
        {
            var definition = input.Setup.Couples[coupleIndex];
            if (!agents.ContainsKey(definition.A) || !agents.ContainsKey(definition.B))
            {
                throw new DramaConfigurationException(
                    "GEN-011",
                    $"Field='couples[{coupleIndex}]': couple '{definition.A}' + '{definition.B}' names an agent that is "
                    + $"not in the scenario cast ({agents.Count} cast member(s)); the setup cannot start.");
            }

            if (string.Equals(definition.A, definition.B, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException("GEN-005", $"Couple '{definition.A}' names the same agent twice.");
            }

            var key = GenesisCollections.OrderedKey(definition.A, definition.B);
            if (!keys.Add(key))
            {
                throw new DramaConfigurationException("GEN-005", $"ScenarioSetup lists couple '{key}' more than once.");
            }

            var presetOption = SelectPreset(input, definition.Marriage, PresetLayer.Marriage, key, "marriage", "GEN-005", rng);
            var preset = presetOption.Preset;
            var presetId = presetOption.Id;
            var couplePreset = preset.Couple;
            if (couplePreset is null)
            {
                throw new DramaConfigurationException("GEN-005", $"Marriage preset '{presetId}' declares no couple values.");
            }

            var type = SelectIntimacyType(definition, couplePreset, rng, out var typeProvenance);
            var frequency = SampleStatedOrRange(definition.Stated?.Frequency, couplePreset.Frequency, rng, "couple:" + key + ":frequency");
            var variety = SampleRange(couplePreset.Variety, rng, "couple:" + key + ":variety");
            var initiative = SampleRange(couplePreset.InitiativeBalance, rng, "couple:" + key + ":initiativeBalance");

            var satisfaction = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            var love = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            var commitment = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
            var resentment = new SortedDictionary<string, decimal>(StringComparer.Ordinal);

            SampleRoleRange(couplePreset.Satisfaction, definition.A, agents[definition.A].Role, "satisfaction", key, rng, satisfaction, provenance);
            SampleRoleRange(couplePreset.Satisfaction, definition.B, agents[definition.B].Role, "satisfaction", key, rng, satisfaction, provenance);
            SampleRoleRange(couplePreset.Love, definition.A, agents[definition.A].Role, "love", key, rng, love, provenance);
            SampleRoleRange(couplePreset.Love, definition.B, agents[definition.B].Role, "love", key, rng, love, provenance);
            SampleRoleRange(couplePreset.Commitment, definition.A, agents[definition.A].Role, "commitment", key, rng, commitment, provenance);
            SampleRoleRange(couplePreset.Commitment, definition.B, agents[definition.B].Role, "commitment", key, rng, commitment, provenance);
            SampleRoleRange(couplePreset.Resentment, definition.A, agents[definition.A].Role, "resentment", key, rng, resentment, provenance);
            SampleRoleRange(couplePreset.Resentment, definition.B, agents[definition.B].Role, "resentment", key, rng, resentment, provenance);

            provenance["couple." + key + ".marriagePreset"] = new GenesisProvenance(GenesisSource.Preset, presetId, null, null);
            provenance["couple." + key + ".type"] = typeProvenance;
            if (definition.Stated?.Frequency is not null)
            {
                provenance["couple." + key + ".frequency"] =
                    new GenesisProvenance(GenesisSource.Scenario, "couple:" + key + ":stated", null, null);
            }
            else
            {
                provenance["couple." + key + ".frequency"] =
                    new GenesisProvenance(GenesisSource.Preset, presetId, rng.LastIndex(GenesisRng.SampleStream), null);
            }

            provenance["couple." + key + ".variety"] = new GenesisProvenance(GenesisSource.Preset, presetId, rng.LastIndex(GenesisRng.SampleStream), null);
            provenance["couple." + key + ".initiativeBalance"] = new GenesisProvenance(GenesisSource.Preset, presetId, rng.LastIndex(GenesisRng.SampleStream), null);

            couples.Add(new CoupleBuild(
                new CoupleSeed(definition.A, definition.B, type, frequency, variety, initiative, satisfaction, presetId),
                love,
                commitment,
                resentment));
        }

        return couples;
    }

    private static string SelectIntimacyType(
        CoupleDefinition definition,
        CouplePreset preset,
        GenesisRng rng,
        out GenesisProvenance provenance)
    {
        var stated = definition.Stated?.Type;
        if (stated is not null)
        {
            if (!GenesisIntimacyTypes.IsValid(stated))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Couple '{definition.A}' + '{definition.B}' states unknown sex-life type '{stated}'.");
            }

            if (preset.Types.Count > 0 && !preset.Types.Contains(stated, StringComparer.Ordinal))
            {
                throw new DramaConfigurationException(
                    "GEN-007",
                    $"Couple '{definition.A}' + '{definition.B}' states sex-life type '{stated}', which the marriage preset does not allow.");
            }

            provenance = new GenesisProvenance(
                GenesisSource.Scenario,
                "couple:" + definition.A + "|" + definition.B + ":stated",
                null,
                null);
            return stated;
        }

        if (preset.Types.Count == 0)
        {
            throw new DramaConfigurationException(
                "GEN-005",
                $"Couple '{definition.A}' + '{definition.B}' marriage preset declares no sex-life types.");
        }

        var index = rng.Index(preset.Types.Count, GenesisRng.SampleStream, "couple:" + definition.A + "|" + definition.B + ":type");
        var selectedType = preset.Types[index];
        if (!GenesisIntimacyTypes.IsValid(selectedType))
        {
            throw new DramaConfigurationException(
                "GEN-005",
                $"Couple '{definition.A}' + '{definition.B}' marriage preset declares unknown sex-life type '{selectedType}'.");
        }

        provenance = new GenesisProvenance(
            GenesisSource.Preset,
            "couple:" + definition.A + "|" + definition.B + ":type",
            rng.LastIndex(GenesisRng.SampleStream),
            null);
        return selectedType;
    }

    private static decimal SampleStatedOrRange(decimal? stated, Catalog.Payloads.Range range, GenesisRng rng, string purpose)
    {
        if (stated is not null)
        {
            var value = stated.Value;
            if (value < 0m || value > 100m)
            {
                throw new DramaConfigurationException("GEN-007", $"Stated value {value} on '{purpose}' is outside 0-100.");
            }

            return value;
        }

        return SampleRange(range, rng, purpose);
    }

    private static decimal SampleRange(Catalog.Payloads.Range range, GenesisRng rng, string purpose)
    {
        if (range.Min < 0m || range.Max > 100m || range.Min > range.Max)
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"Range [{range.Min}, {range.Max}] on '{purpose}' is outside 0-100.");
        }

        return rng.Range(range, GenesisRng.SampleStream, purpose);
    }

    private static void SampleRoleRange(
        IReadOnlyList<RoleRange> ranges,
        string agentId,
        string role,
        string item,
        string coupleKey,
        GenesisRng rng,
        SortedDictionary<string, decimal> target,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        RoleRange? match = null;
        foreach (var candidate in ranges)
        {
            if (string.Equals(candidate.Role, role, StringComparison.Ordinal))
            {
                match = candidate;
                break;
            }
        }

        if (match is null)
        {
            throw new DramaConfigurationException(
                "GEN-005",
                $"Marriage preset for couple '{coupleKey}' declares no '{item}' range for role '{role}'.");
        }

        target[agentId] = SampleRange(match.Range, rng, "couple:" + coupleKey + ":" + item + ":" + agentId);
        provenance["couple." + coupleKey + "." + item + "." + agentId] =
            new GenesisProvenance(GenesisSource.Preset, coupleKey, rng.LastIndex(GenesisRng.SampleStream), null);
    }

    // --- step 5: dyads, origins, and the click. ---

    private static SortedDictionary<string, MutableDyad> BuildDyads(
        GenesisInput input,
        GenesisRng rng,
        GenesisCelState celState,
        SortedDictionary<string, AgentSeed> agents,
        List<CoupleBuild> couples,
        SortedDictionary<string, GenesisProvenance> provenance,
        List<BackstoryEntry> backstory)
    {
        var dyads = new SortedDictionary<string, MutableDyad>(StringComparer.Ordinal);
        var pairKeys = new HashSet<string>(StringComparer.Ordinal);

        for (var pairIndex = 0; pairIndex < input.Setup.Pairs.Count; pairIndex++)
        {
            var pair = input.Setup.Pairs[pairIndex];
            if (!agents.ContainsKey(pair.A) || !agents.ContainsKey(pair.B))
            {
                throw new DramaConfigurationException(
                    "GEN-011",
                    $"Field='pairs[{pairIndex}]': pair '{pair.A}' + '{pair.B}' names an agent that is not in the "
                    + $"scenario cast ({agents.Count} cast member(s)); the setup cannot start.");
            }

            if (string.Equals(pair.A, pair.B, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException("GEN-007", $"Pair '{pair.A}' names the same agent twice.");
            }

            var directedKey = GenesisCollections.DirectedKey(pair.A, pair.B);
            if (!pairKeys.Add(directedKey))
            {
                throw new DramaConfigurationException("GEN-007", $"ScenarioSetup lists pair '{pair.A}' + '{pair.B}' more than once.");
            }

            foreach (var fact in pair.StatedFacts)
            {
                RequireKnownFactType(input, fact, "Pair '" + pair.A + "|" + pair.B + "'");
                backstory.Add(new BackstoryEntry(
                    fact,
                    GenesisSource.Scenario,
                    GenesisHistory.PairRef(pair.A, pair.B, "stated"),
                    null,
                    null,
                    directedKey));
            }

            var originId = pair.OriginTypeId;
            if (originId is null)
            {
                // The proposal fills this pair in GenesisSeedAssembler (GEN-004 until it does).
                continue;
            }

            if (!input.OriginTypes.TryGetValue(originId, out var origin))
            {
                throw new DramaConfigurationException(
                    "GEN-004",
                    $"Pair '{pair.A}' + '{pair.B}' states unknown origin type '{originId}'.");
            }

            foreach (var fact in origin.BackstoryFacts)
            {
                var proposition = new PropositionSeed(fact.FactTypeId, fact.Args, true, "Backstory");
                RequireKnownFactType(input, proposition, "OriginType '" + originId + "'");
                backstory.Add(new BackstoryEntry(
                    proposition,
                    GenesisSource.Genesis,
                    GenesisHistory.PairRef(pair.A, pair.B, "origin:" + originId),
                    null,
                    null,
                    directedKey));
            }

            dyads[directedKey] = CreateOriginDyad(input, rng, celState, provenance, pair.A, pair.B, originId, origin, GenesisSource.Scenario, null);
            dyads[GenesisCollections.DirectedKey(pair.B, pair.A)] =
                CreateOriginDyad(input, rng, celState, provenance, pair.B, pair.A, originId, origin, GenesisSource.Scenario, null);

            ApplyHusbandOriginRanges(input, rng, celState, dyads, agents, provenance, pair.A, pair.B, originId, origin);
        }

        foreach (var build in couples)
        {
            var forward = GetOrCreateDyad(dyads, input, build.Seed.A, build.Seed.B);
            var backward = GetOrCreateDyad(dyads, input, build.Seed.B, build.Seed.A);
            ApplyCoupleVector(forward, build, build.Seed.A, provenance);
            ApplyCoupleVector(backward, build, build.Seed.B, provenance);
            provenance["dyad." + GenesisCollections.DirectedKey(build.Seed.A, build.Seed.B) + ".couple"] =
                new GenesisProvenance(GenesisSource.Preset, build.Seed.MarriagePresetRef, null, null);
        }

        // Every directed dyad, including the marriage dyads the couple loop just created, gets the directional seed
        // after its origins, compatibility chemistry, and couple values are all in place (ARCHITECTURE-V2 10.1).
        DeriveAttractions(input, rng, celState, agents, couples, dyads, provenance);
        return dyads;
    }

    /// <summary>
    /// Derives every directed dyad's attraction. <paramref name="dyads"/> is a <see cref="SortedDictionary{TKey,TValue}"/>
    /// (ordinal by directed key), so the iteration order is stable; each direction records its own
    /// <c>genesis.attraction</c> draw, keyed by the pair, so the value is order-independent as well.
    /// </summary>
    private static void DeriveAttractions(
        GenesisInput input,
        GenesisRng rng,
        GenesisCelState celState,
        SortedDictionary<string, AgentSeed> agents,
        IReadOnlyList<CoupleBuild> couples,
        SortedDictionary<string, MutableDyad> dyads,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        var marriages = new SortedDictionary<string, CoupleSeed>(StringComparer.Ordinal);
        foreach (var couple in couples)
        {
            marriages[GenesisCollections.OrderedKey(couple.Seed.A, couple.Seed.B)] = couple.Seed;
        }

        foreach (var pair in dyads)
        {
            var dyad = pair.Value;
            var chemistry = GenesisAttraction.Chemistry(input, celState, dyad.A, dyad.B, dyad.Vector);
            marriages.TryGetValue(GenesisCollections.OrderedKey(dyad.A, dyad.B), out var marriage);
            dyad.Vector["attraction"] = GenesisAttraction.Derive(
                agents[dyad.A],
                agents[dyad.B],
                chemistry,
                input.Engine.GenesisClickSpread,
                rng,
                marriage,
                dyad.Vector);
            provenance["dyad." + pair.Key + ".dimensions.attraction"] =
                new GenesisProvenance(GenesisSource.Genesis, "attraction:" + dyad.A + "|" + dyad.B, null, null);
            celState.Dyads[pair.Key] = dyad.ToSeed();
        }
    }

    internal static MutableDyad CreateOriginDyad(
        GenesisInput input,
        GenesisRng rng,
        GenesisCelState celState,
        SortedDictionary<string, GenesisProvenance> provenance,
        string a,
        string b,
        string originId,
        OriginType origin,
        GenesisSource originSource,
        string? llmCallId)
    {
        var vector = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["access"] = SampleRange(origin.Ranges.Access, rng, "origin:" + originId + ":" + a + "|" + b + ":access"),
            ["familiarity"] = SampleRange(origin.Ranges.Familiarity, rng, "origin:" + originId + ":" + a + "|" + b + ":familiarity"),
            ["stakes"] = SampleRange(origin.Ranges.Stakes, rng, "origin:" + originId + ":" + a + "|" + b + ":stakes"),
            ["attraction"] = 0m,
            ["friction"] = 0m,
            ["trust"] = 0m,
            ["closeness"] = 0m,
            ["resentment"] = 0m,
            ["love"] = 0m,
            ["commitment"] = 0m,
            ["respect"] = 0m,
            ["rivalry"] = 0m,
            // FINISH-SYSTEM-DESIGN B.1.2 (decision 17): the pair's best finish, monotonic. Symmetric, so it is stored
            // under the ordinal-sorted key; seeded 0 in every dyad so the first read (the prompt line, S4's interest)
            // cannot throw.
            ["peakFinishIntensity"] = 0m,
            // SCENE-FRAMING DESIGN E.2 (S3): the frame's three state dimensions. They are seeded in EVERY dyad so a
            // first read cannot throw DRAMA-CEL-003: the window opens at the scenario's opening environment band (the
            // pair start in the world the scenario authored), and nobody is covered and nothing is being overheard.
            ["opportunity"] = OpeningOpportunity(input),
            ["concealment"] = 0m,
            ["noise"] = 0m,
            // REFUSAL-WEAR (2026-11-22): the pair's wear starts at 0 and only the beat bookkeeping pass writes it. Seeded
            // in EVERY dyad (like the frame dimensions) so the first read of the crossing gate cannot throw.
            ["refusalWear"] = 0m,
        };

        if (origin.Ranges.Power is not null)
        {
            vector["power"] = SampleRange(origin.Ranges.Power, rng, "origin:" + originId + ":" + a + "|" + b + ":power");
        }

        var dyad = new MutableDyad(a, b, originId, vector);
        var key = GenesisCollections.DirectedKey(a, b);
        provenance["dyad." + key + ".origin"] = new GenesisProvenance(originSource, originId, null, llmCallId);
        foreach (var dimension in new[] { "access", "familiarity", "stakes", "power" })
        {
            if (vector.ContainsKey(dimension))
            {
                provenance["dyad." + key + ".dimensions." + dimension] =
                    new GenesisProvenance(GenesisSource.Rule, originId, rng.LastIndex(GenesisRng.SampleStream), null);
            }
        }

        celState.Dyads[key] = dyad.ToSeed();
        ApplyCompatibility(input, celState, provenance, a, b, vector, key);
        celState.Dyads[key] = dyad.ToSeed();
        return dyad;
    }

    /// <summary>
    /// W10: the compatibility rules' effects on one dyad. The attraction effects are the "chemistry" the directional
    /// derivation reads; the other dimensions (trust, closeness, ...) are written here once. <see cref="GenesisAttraction"/>
    /// runs the same rules against a scratch vector to recompute the chemistry on a profile change.
    /// </summary>
    internal static void ApplyCompatibility(
        GenesisInput input,
        GenesisCelState celState,
        SortedDictionary<string, GenesisProvenance> provenance,
        string a,
        string b,
        SortedDictionary<string, decimal> vector,
        string key)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = a,
            ["b"] = b,
        };

        foreach (var rulePair in input.CompatibilityRules)
        {
            var rule = rulePair.Value;
            var applies = GenesisCelPredicate.Evaluate(
                rule.Applies,
                "compatibilityRule." + rulePair.Key + ".applies",
                celState,
                bindings);
            if (!applies)
            {
                continue;
            }

            foreach (var effect in rule.Effects)
            {
                var dimension = effect.Dimension;
                if (!GenesisDimensions.IsDirectedDyadDimension(dimension))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Compatibility rule '{rulePair.Key}' writes '{dimension}', which is not a directed dyad dimension.");
                }

                var amount = GenesisCelPredicate.EvaluateValue(effect.Amount, "compatibilityRule." + rulePair.Key + "." + dimension, celState, bindings);
                if (amount is not decimal number)
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Compatibility rule '{rulePair.Key}' effect '{dimension}' evaluated to a non-number.");
                }

                if (!vector.TryGetValue(dimension, out var current))
                {
                    current = 0m;
                }

                vector[dimension] = Clamp(current + number);
                provenance["dyad." + key + ".dimensions." + dimension] =
                    new GenesisProvenance(GenesisSource.Rule, rulePair.Key, null, null);
                celState.Dyads[key] = new DyadSeed(a, b, celState.Dyads[key].OriginTypeId, vector, []);
            }
        }
    }

    internal static void ApplyHusbandOriginRanges(
        GenesisInput input,
        GenesisRng rng,
        GenesisCelState celState,
        SortedDictionary<string, MutableDyad> dyads,
        SortedDictionary<string, AgentSeed> agents,
        SortedDictionary<string, GenesisProvenance> provenance,
        string a,
        string b,
        string originId,
        OriginType origin)
    {
        if (origin.Ranges.TrustWithHusband is null && origin.Ranges.ClosenessWithHusband is null)
        {
            return;
        }

        string? husbandId = null;
        foreach (var pair in agents)
        {
            if (string.Equals(pair.Value.Role, "husband", StringComparison.Ordinal))
            {
                husbandId = pair.Key;
                break;
            }
        }

        if (husbandId is null || string.Equals(husbandId, a, StringComparison.Ordinal) || string.Equals(husbandId, b, StringComparison.Ordinal))
        {
            return;
        }

        var otherId = string.Equals(agents[a].Role, DramaRoles.Wife, StringComparison.Ordinal) ? b
            : string.Equals(agents[b].Role, DramaRoles.Wife, StringComparison.Ordinal) ? a
            : string.Equals(a, husbandId, StringComparison.Ordinal) ? b
            : a;
        if (string.Equals(otherId, husbandId, StringComparison.Ordinal))
        {
            return;
        }
        var key = GenesisCollections.DirectedKey(husbandId, otherId);
        // Guard: when ScenarioSetup.Pairs declares a separate (husband, other) pair (with its own explicit or open
        // origin), or the husband->other dyad already has an authored OriginTypeId, never overwrite that pair's origin
        // or prematurely stamp an open (husband, other) pair as filled.
        if (HasSeparatePairInSetup(input.Setup.Pairs, husbandId, otherId)
            || (dyads.TryGetValue(key, out var existingDyad) && existingDyad.OriginTypeId is not null))
        {
            return;
        }

        var dyad = GetOrCreateDyad(dyads, input, husbandId, otherId);
        if (origin.Ranges.TrustWithHusband is not null)
        {
            dyad.Vector["trust"] = SampleRange(origin.Ranges.TrustWithHusband, rng, "origin:" + originId + ":husbandTrust");
            provenance["dyad." + key + ".dimensions.trust"] =
                new GenesisProvenance(GenesisSource.Rule, originId, rng.LastIndex(GenesisRng.SampleStream), null);
        }

        if (origin.Ranges.ClosenessWithHusband is not null)
        {
            dyad.Vector["closeness"] = SampleRange(origin.Ranges.ClosenessWithHusband, rng, "origin:" + originId + ":husbandCloseness");
            provenance["dyad." + key + ".dimensions.closeness"] =
                new GenesisProvenance(GenesisSource.Rule, originId, rng.LastIndex(GenesisRng.SampleStream), null);
        }

        dyad.OriginTypeId = originId;
        celState.Dyads[key] = dyad.ToSeed();
    }

    private static bool HasSeparatePairInSetup(
        IReadOnlyList<PairDefinition> pairs,
        string a,
        string b)
    {
        var targetKey = GenesisCollections.OrderedKey(a, b);
        foreach (var pair in pairs)
        {
            if (string.Equals(GenesisCollections.OrderedKey(pair.A, pair.B), targetKey, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// S3 (SCENE-FRAMING DESIGN E.2): the value every dyad's <c>dyad.opportunity</c> is seeded with. The design says "the
    /// opening environment's opportunity band, else 50"; the environment in force at genesis is the scenario's DEFAULT
    /// (the last declaration, whose <c>when</c> is <c>true</c> — S2-3 makes that a load-time guarantee), because genesis
    /// runs before any clock or scene fact exists to select another. The seed is the band's LOWER EDGE, so the reading is
    /// just inside the band the scenario authored and cannot round into the wrong band. A setup with no environment (a
    /// fixture, a legacy payload) seeds the neutral middle 50.
    /// </summary>
    private static decimal OpeningOpportunity(GenesisInput input)
    {
        var environments = input.Setup.Environments;
        if (environments is null || environments.Count == 0)
        {
            return 50m;
        }

        ScenarioEnvironment? opening = null;
        if (!string.IsNullOrWhiteSpace(input.Setup.DefaultEnvironmentId))
        {
            opening = environments.FirstOrDefault(environment =>
                string.Equals(environment.Id, input.Setup.DefaultEnvironmentId, StringComparison.Ordinal));
        }

        if (opening is null)
        {
            opening = environments.LastOrDefault(environment =>
                string.Equals(environment.When?.Trim(), "true", StringComparison.OrdinalIgnoreCase));
        }

        if (opening is null || !FrameBands.TryParseOpportunity(opening.Opportunity, out var band))
        {
            return 50m;
        }

        return FrameBands.Floor(band);
    }

    private static MutableDyad GetOrCreateDyad(SortedDictionary<string, MutableDyad> dyads, GenesisInput input, string a, string b)
    {        var key = GenesisCollections.DirectedKey(a, b);
        if (dyads.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var vector = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["access"] = 0m,
            ["familiarity"] = 0m,
            ["stakes"] = 0m,
            ["attraction"] = 0m,
            ["friction"] = 0m,
            ["trust"] = 0m,
            ["closeness"] = 0m,
            ["resentment"] = 0m,
            ["love"] = 0m,
            ["commitment"] = 0m,
            ["respect"] = 0m,
            ["rivalry"] = 0m,
            ["peakFinishIntensity"] = 0m,
            ["opportunity"] = OpeningOpportunity(input),
            ["concealment"] = 0m,
            ["noise"] = 0m,
            // REFUSAL-WEAR (2026-11-22): the pair's wear starts at 0 and only the beat bookkeeping pass writes it. Seeded
            // in EVERY dyad (like the frame dimensions) so the first read of the crossing gate cannot throw.
            ["refusalWear"] = 0m,
        };

        var created = new MutableDyad(a, b, null, vector);
        dyads[key] = created;
        return created;
    }

    private static void ApplyCoupleVector(
        MutableDyad dyad,
        CoupleBuild couple,
        string agentId,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        dyad.Vector["love"] = couple.Love[agentId];
        dyad.Vector["commitment"] = couple.Commitment[agentId];
        dyad.Vector["resentment"] = couple.Resentment[agentId];

        // A marriage is the most familiar relationship in the story, and no origin type describes it: the wife's origin
        // pair is a different dyad. Commitment is the authored couple value that says the marriage is a long-standing
        // bond independent of how warm it is today, so familiarity is derived from the couple's mean commitment rather
        // than left at the dyad default of 0 (which made the husband read as the most novel man alive: novelty =
        // 1 - familiarity/100). The 85 floor puts every marriage above the highest origin familiarity (90), so the
        // husband is more familiar than any origin man; the 0.2 slope keeps the top of the scale for the strongest
        // commitments and the clamp keeps it in 0-100.
        var meanCommitment = (couple.Commitment[couple.Seed.A] + couple.Commitment[couple.Seed.B]) / 2m;
        dyad.Vector["familiarity"] = Clamp(85m + (0.2m * meanCommitment));

        // TRUST AND CLOSENESS ARE SEEDED FOR A MARRIAGE (D-018/D-024, 2026-11-28). Every dyad seeded them at 0, the
        // marriage included, so the couple who have been together for years read as a pair who do not trust each other:
        // `GenesisAttraction` multiplies a spouse's response by their closeness and trust, and any CEL that reads the
        // marriage's trust read a zero. The marriage preset authors no trust range (its couple payload carries love,
        // commitment, resentment, satisfaction, frequency, variety and initiative only), and inventing an authored range
        // for six presets would be a content decision nobody has made. So they are DERIVED from the preset's own values,
        // exactly as familiarity above is: a marriage's trust is what its love and commitment have built minus what its
        // resentment has eaten, and its closeness is the same shape warmer and less defensive.
        // <para>
        // The two are treated as SYMMETRIC dyad dimensions (D-019 asks which ones are): both directions of the marriage
        // carry the same number, taken from the MEAN of the two spouses' values, because trust is a property of the
        // relationship rather than of one side of it. Love, commitment and resentment stay per-agent and may differ.
        // </para>
        var meanLove = (couple.Love[couple.Seed.A] + couple.Love[couple.Seed.B]) / 2m;
        var meanResentment = (couple.Resentment[couple.Seed.A] + couple.Resentment[couple.Seed.B]) / 2m;
        dyad.Vector["trust"] = Clamp((0.45m * meanLove) + (0.35m * meanCommitment) - (0.5m * meanResentment));
        dyad.Vector["closeness"] = Clamp((0.50m * meanLove) + (0.20m * meanCommitment) - (0.4m * meanResentment));

        var key = GenesisCollections.DirectedKey(dyad.A, dyad.B);
        provenance["dyad." + key + ".dimensions.love"] =
            new GenesisProvenance(GenesisSource.Preset, couple.Seed.MarriagePresetRef, null, null);
        provenance["dyad." + key + ".dimensions.commitment"] =
            new GenesisProvenance(GenesisSource.Preset, couple.Seed.MarriagePresetRef, null, null);
        provenance["dyad." + key + ".dimensions.resentment"] =
            new GenesisProvenance(GenesisSource.Preset, couple.Seed.MarriagePresetRef, null, null);
        provenance["dyad." + key + ".dimensions.familiarity"] =
            new GenesisProvenance(
                GenesisSource.Rule,
                "relationshipFamiliarity:" + couple.Seed.MarriagePresetRef,
                null,
                null);
        // D-018: derived from the preset's own values, so the provenance names the rule and the preset it read.
        foreach (var dimension in new[] { "trust", "closeness" })
        {
            provenance["dyad." + key + ".dimensions." + dimension] =
                new GenesisProvenance(
                    GenesisSource.Rule,
                    "relationship" + char.ToUpperInvariant(dimension[0]) + dimension[1..] + ":" + couple.Seed.MarriagePresetRef,
                    null,
                    null);
        }
    }

    // --- step 5: reasons (GEN-W01 is computed by GenesisValidator.Warnings). ---

    private static IReadOnlyList<ReasonSeed> BuildReasons(
        GenesisInput input,
        SortedDictionary<string, AgentSeed> agents,
        GenesisCelState celState,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        var reasons = new List<ReasonSeed>();

        // D-618: a reason entry/exit may name the cast roles (e.g. `exists(fact('facilitated', {a: husband}))`); bind every
        // cast role here with the same rule the runtime reason pass uses (first agent in id order per role), the way the
        // writer prompts already bind them. A role with no agent (a session with no other man) stays unbound.
        var roleBindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var agentPair in agents)
        {
            if (!string.IsNullOrWhiteSpace(agentPair.Value.Role) && !roleBindings.ContainsKey(agentPair.Value.Role))
            {
                roleBindings[agentPair.Value.Role] = agentPair.Key;
            }
        }

        foreach (var rulePair in input.Reasons)
        {
            var definition = rulePair.Value;
            foreach (var agentPair in agents)
            {
                // MULTIPLE OTHER MEN (2026-11-23): a reason written for the `other` role is a reason EVERY other man may
                // hold; the pool rule keeps a second suitor from silently having no reasons at all.
                if (!DramaRoles.SlotMatches(definition.SubjectRole, agentPair.Value.Role))
                {
                    continue;
                }

                var bindings = new SortedDictionary<string, object>(roleBindings, StringComparer.Ordinal)
                {
                    ["self"] = agentPair.Key,
                };
                var active = GenesisCelPredicate.Evaluate(
                    definition.Entry,
                    "reasonDefinition." + rulePair.Key + ".entry",
                    celState,
                    bindings);

                reasons.Add(new ReasonSeed(agentPair.Key, rulePair.Key, 0m, active));
                provenance["reason." + agentPair.Key + "." + rulePair.Key] =
                    new GenesisProvenance(GenesisSource.Rule, rulePair.Key, null, null);
            }
        }

        return reasons;
    }

    // --- arrangement, backstory helpers. ---

    private static ArrangementSeed BuildArrangement(GenesisInput input, SortedDictionary<string, GenesisProvenance> provenance)
    {
        if (string.IsNullOrWhiteSpace(input.Session.Arrangement))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{input.SessionId}' has no arrangement; the session creation page must set SessionSettings.arrangement.");
        }

        var source = GenesisSource.Operator;
        if (input.Setup.Arrangement is not null
            && string.Equals(input.Setup.Arrangement, input.Session.Arrangement, StringComparison.Ordinal))
        {
            source = GenesisSource.Scenario;
        }

        provenance["arrangement"] = new GenesisProvenance(source, input.SessionId, null, null);
        return new ArrangementSeed(input.Session.Arrangement, source);
    }

    private static void RequireKnownFactType(GenesisInput input, PropositionSeed seed, string owner)
    {
        if (!input.FactTypes.ContainsKey(seed.FactTypeId))
        {
            throw new DramaConfigurationException(
                "GEN-007",
                $"{owner} references unknown fact type '{seed.FactTypeId}'.");
        }
    }

    internal static string BackstoryProvenanceKey(int index)
        => "backstory." + index.ToString("D4", System.Globalization.CultureInfo.InvariantCulture);

    internal static SortedDictionary<string, SortedDictionary<string, int>> CopyVersions(
        SortedDictionary<string, SortedDictionary<string, int>> source)
    {
        var result = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal);
        foreach (var kind in source)
        {
            var inner = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in kind.Value)
            {
                inner[entry.Key] = entry.Value;
            }

            result[kind.Key] = inner;
        }

        return result;
    }

    internal static decimal Clamp(decimal value)
    {
        if (value < 0m)
        {
            return 0m;
        }

        if (value > 100m)
        {
            return 100m;
        }

        return value;
    }

    internal sealed record SelectedPresetOption(string Id, CharacterPreset Preset);

    internal sealed record SelectedPresets(
        string PersonalityId,
        string SexualSelfId,
        string? CircumstanceId,
        CharacterPreset Personality,
        CharacterPreset SexualSelf,
        CharacterPreset? Circumstance);

    internal sealed record CoupleBuild(
        CoupleSeed Seed,
        SortedDictionary<string, decimal> Love,
        SortedDictionary<string, decimal> Commitment,
        SortedDictionary<string, decimal> Resentment);

    internal sealed record BackstoryEntry(
        PropositionSeed Seed,
        GenesisSource Source,
        string Ref,
        long? StreamDraw,
        string? LlmCallId,
        string? PairKey);

    internal sealed class MutableDyad
    {
        public MutableDyad(string a, string b, string? originTypeId, SortedDictionary<string, decimal> vector)
        {
            A = a;
            B = b;
            OriginTypeId = originTypeId;
            Vector = vector;
        }

        public string A { get; }

        public string B { get; }

        public string? OriginTypeId { get; set; }

        public SortedDictionary<string, decimal> Vector { get; }

        public DyadSeed ToSeed()
            => new(A, B, OriginTypeId, new SortedDictionary<string, decimal>(Vector, StringComparer.Ordinal), []);
    }
}
