using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>B-170 DATA-MODEL 7 / B-193 8.1 step 6: one proposed origin for an open pair.</summary>
public sealed record GenesisProposalOrigin(string A, string B, string OriginTypeId, string? Rationale);

/// <summary>B-170 DATA-MODEL 7: one proposed narrative backstory fact.</summary>
public sealed record GenesisProposalBackstory(string FactTypeId, SortedDictionary<string, object> Args, string? Rationale);

/// <summary>B-170 DATA-MODEL 7: one proposed sex-life type for a couple.</summary>
public sealed record GenesisProposalCouple(string A, string B, string Type, string? Rationale);

/// <summary>B-170 DATA-MODEL 7: the proposed starting arrangement.</summary>
public sealed record GenesisProposalArrangement(string Id, string? Rationale);

/// <summary>
/// B-170 DATA-MODEL 7: the genesis LLM output schema. Every list is nullable so a missing required array is a
/// validation violation (GEN-009) rather than a silently empty proposal.
/// </summary>
public sealed record GenesisProposal(
    IReadOnlyList<GenesisProposalOrigin>? Origins,
    IReadOnlyList<GenesisProposalBackstory>? Backstory,
    IReadOnlyList<GenesisProposalCouple>? Couples,
    GenesisProposalArrangement? Arrangement,
    string? Climate);

/// <summary>One open pair the proposal must fill, in the scenario's declaration order.</summary>
public sealed record GenesisProposalPair(string A, string B);

/// <summary>One couple and the sex-life types its marriage preset options allow.</summary>
public sealed record GenesisProposalCoupleContext(string A, string B, IReadOnlyList<string> AllowedTypes);

/// <summary>
/// B-193 8.1 step 7: the allowed sets a proposal is validated against (origin types, fact types, couple types, and
/// the arrangement). Built from the pinned catalog plus the session settings.
/// </summary>
public sealed record GenesisProposalContext(
    IReadOnlyList<string> CastAgentIds,
    IReadOnlyList<GenesisProposalPair> OpenPairs,
    IReadOnlyList<string> AllowedOriginTypeIds,
    IReadOnlyList<GenesisProposalCoupleContext> Couples,
    IReadOnlyList<string> AllowedArrangements,
    IReadOnlyList<string> KnownFactTypeIds)
{
    public static GenesisProposalContext Create(GenesisInput input)
    {
        var cast = new List<string>(input.Setup.Cast.Count);
        foreach (var member in input.Setup.Cast)
        {
            cast.Add(member.AgentId);
        }

        var openPairs = new List<GenesisProposalPair>();
        foreach (var pair in input.Setup.Pairs)
        {
            if (pair.OriginTypeId is null)
            {
                openPairs.Add(new GenesisProposalPair(pair.A, pair.B));
            }
        }

        var couples = new List<GenesisProposalCoupleContext>();
        foreach (var definition in input.Setup.Couples)
        {
            var allowed = new List<string>();
            var statedType = definition.Stated?.Type;
            if (statedType is not null)
            {
                allowed.Add(statedType);
            }
            else
            {
                if (definition.Marriage.Options is null)
                {
                    throw new DramaConfigurationException(
                        "GEN-005",
                        $"Couple '{definition.A}' + '{definition.B}' has no marriage preset options.");
                }

                foreach (var option in definition.Marriage.Options)
                {
                    if (!input.Presets.TryGetValue(option.PresetId, out var preset) || preset.Couple is null)
                    {
                        continue;
                    }

                    foreach (var type in preset.Couple.Types)
                    {
                        if (!allowed.Contains(type, StringComparer.Ordinal))
                        {
                            allowed.Add(type);
                        }
                    }
                }
            }

            couples.Add(new GenesisProposalCoupleContext(definition.A, definition.B, allowed));
        }

        return new GenesisProposalContext(
            cast,
            openPairs,
            input.OriginTypes.Keys.ToList(),
            couples,
            [input.Session.Arrangement],
            input.FactTypes.Keys.ToList());
    }
}

/// <summary>
/// B-193 8.1 step 7 / GEN-009: validates a genesis proposal against the allowed sets. Returns one message per
/// violation so the client can re-prompt once with exactly those violations.
/// </summary>
public static class GenesisProposalValidator
{
    public static IReadOnlyList<string> Validate(GenesisProposalContext context, GenesisProposal? proposal)
    {
        var violations = new List<string>();
        if (proposal is null)
        {
            violations.Add("the response is not a GenesisProposal JSON object.");
            return violations;
        }

        ValidateOrigins(context, proposal, violations);
        ValidateBackstory(context, proposal, violations);
        ValidateCouples(context, proposal, violations);
        ValidateArrangement(context, proposal, violations);
        ValidateClimate(proposal, violations);
        return violations;
    }

    /// <summary>Throws <c>GEN-009</c> when any violation remains (used after the one repair re-prompt).</summary>
    public static void EnsureValid(GenesisProposalContext context, GenesisProposal? proposal)
    {
        var violations = Validate(context, proposal);
        if (violations.Count == 0)
        {
            return;
        }

        throw new DramaConfigurationException(
            "GEN-009",
            "The genesis proposal stays outside the allowed sets: " + string.Join(" | ", violations));
    }

    private static void ValidateOrigins(GenesisProposalContext context, GenesisProposal proposal, List<string> violations)
    {
        if (proposal.Origins is null)
        {
            violations.Add("origins[] is required.");
            return;
        }

        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var origin in proposal.Origins)
        {
            if (origin is null)
            {
                violations.Add("origins[] contains a null entry.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(origin.A) || string.IsNullOrWhiteSpace(origin.B))
            {
                violations.Add("origins[] has an entry without both agent ids.");
                continue;
            }

            if (!context.CastAgentIds.Contains(origin.A, StringComparer.Ordinal)
                || !context.CastAgentIds.Contains(origin.B, StringComparer.Ordinal))
            {
                violations.Add($"origin for '{origin.A}' + '{origin.B}' names an agent outside the scenario cast.");
                continue;
            }

            GenesisProposalPair? openPair = null;
            foreach (var pair in context.OpenPairs)
            {
                if (SamePair(pair, origin.A, origin.B))
                {
                    openPair = pair;
                    break;
                }
            }

            if (openPair is null)
            {
                violations.Add($"origin for '{origin.A}' + '{origin.B}' is not an open pair of the scenario.");
                continue;
            }

            if (!context.AllowedOriginTypeIds.Contains(origin.OriginTypeId, StringComparer.Ordinal))
            {
                violations.Add($"origin '{origin.OriginTypeId}' for '{origin.A}' + '{origin.B}' is not an allowed origin type.");
            }

            if (string.IsNullOrWhiteSpace(origin.Rationale))
            {
                violations.Add($"origin for '{origin.A}' + '{origin.B}' has no rationale.");
            }

            if (!covered.Add(GenesisCollections.OrderedKey(origin.A, origin.B)))
            {
                violations.Add($"origins[] proposes '{origin.A}' + '{origin.B}' more than once.");
            }
        }

        foreach (var pair in context.OpenPairs)
        {
            if (!covered.Contains(GenesisCollections.OrderedKey(pair.A, pair.B)))
            {
                violations.Add($"origins[] is missing the open pair '{pair.A}' + '{pair.B}'.");
            }
        }
    }

    private static void ValidateBackstory(GenesisProposalContext context, GenesisProposal proposal, List<string> violations)
    {
        if (proposal.Backstory is null)
        {
            violations.Add("backstory[] is required (it may be empty).");
            return;
        }

        for (var i = 0; i < proposal.Backstory.Count; i++)
        {
            var fact = proposal.Backstory[i];
            if (fact is null)
            {
                violations.Add($"backstory[{i}] is null.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(fact.FactTypeId))
            {
                violations.Add($"backstory[{i}].factTypeId is required.");
            }
            else if (!context.KnownFactTypeIds.Contains(fact.FactTypeId, StringComparer.Ordinal))
            {
                violations.Add($"backstory[{i}].factTypeId '{fact.FactTypeId}' is not a catalog fact type.");
            }

            if (fact.Args is null)
            {
                violations.Add($"backstory[{i}].args is required (it may be an empty object).");
            }

            if (string.IsNullOrWhiteSpace(fact.Rationale))
            {
                violations.Add($"backstory[{i}] has no rationale.");
            }
        }
    }

    private static void ValidateCouples(GenesisProposalContext context, GenesisProposal proposal, List<string> violations)
    {
        if (proposal.Couples is null)
        {
            violations.Add("couples[] is required (it may be empty).");
            return;
        }

        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var couple in proposal.Couples)
        {
            if (couple is null)
            {
                violations.Add("couples[] contains a null entry.");
                continue;
            }

            if (!context.CastAgentIds.Contains(couple.A, StringComparer.Ordinal)
                || !context.CastAgentIds.Contains(couple.B, StringComparer.Ordinal))
            {
                violations.Add($"couple '{couple.A}' + '{couple.B}' names an agent outside the scenario cast.");
                continue;
            }

            GenesisProposalCoupleContext? match = null;
            foreach (var candidate in context.Couples)
            {
                if (SamePair(candidate.A, candidate.B, couple.A, couple.B))
                {
                    match = candidate;
                    break;
                }
            }

            if (match is null)
            {
                violations.Add($"couple '{couple.A}' + '{couple.B}' is not a couple of the scenario.");
                continue;
            }

            if (!match.AllowedTypes.Contains(couple.Type, StringComparer.Ordinal))
            {
                violations.Add($"couple '{couple.A}' + '{couple.B}' sex-life type '{couple.Type}' is not allowed.");
            }

            if (string.IsNullOrWhiteSpace(couple.Rationale))
            {
                violations.Add($"couple '{couple.A}' + '{couple.B}' has no rationale.");
            }

            if (!covered.Add(GenesisCollections.OrderedKey(couple.A, couple.B)))
            {
                violations.Add($"couples[] proposes '{couple.A}' + '{couple.B}' more than once.");
            }
        }
    }

    private static void ValidateArrangement(GenesisProposalContext context, GenesisProposal proposal, List<string> violations)
    {
        if (proposal.Arrangement is null)
        {
            return;
        }

        if (!context.AllowedArrangements.Contains(proposal.Arrangement.Id, StringComparer.Ordinal))
        {
            violations.Add($"arrangement '{proposal.Arrangement.Id}' is not the session's arrangement.");
        }

        if (string.IsNullOrWhiteSpace(proposal.Arrangement.Rationale))
        {
            violations.Add("arrangement has no rationale.");
        }
    }

    private static void ValidateClimate(GenesisProposal proposal, List<string> violations)
    {
        if (string.IsNullOrWhiteSpace(proposal.Climate))
        {
            violations.Add("climate must be one paragraph (it is required).");
        }
    }

    private static bool SamePair(GenesisProposalPair pair, string a, string b)
        => SamePair(pair.A, pair.B, a, b);

    private static bool SamePair(string leftA, string leftB, string rightA, string rightB)
        => string.Equals(GenesisCollections.OrderedKey(leftA, leftB), GenesisCollections.OrderedKey(rightA, rightB), StringComparison.Ordinal);
}

/// <summary>
/// B-193 8.1 step 7 / DATA-MODEL 7: applies a validated proposal to the draft. It fills open origins (GEN-004), applies
/// the proposed sex-life type, appends the proposed backstory with <c>Genesis</c> provenance and the LLM call id, and
/// re-runs the blocking validator, the contradictions (GEN-008), and the warnings.
/// </summary>
public static class GenesisSeedAssembler
{
    public static GenesisSeed Apply(
        GenesisInput input,
        GenesisDraft draft,
        GenesisProposal proposal,
        IReadOnlyList<string> genesisLlmCallIds)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(proposal);

        var context = GenesisProposalContext.Create(input);
        GenesisProposalValidator.EnsureValid(context, proposal);

        var seed = draft.Seed;
        var dyads = new SortedDictionary<string, GenesisDraftBuilder.MutableDyad>(StringComparer.Ordinal);
        foreach (var dyad in seed.Dyads)
        {
            var mutable = new GenesisDraftBuilder.MutableDyad(
                dyad.A,
                dyad.B,
                dyad.OriginTypeId,
                new SortedDictionary<string, decimal>(dyad.Vector, StringComparer.Ordinal));
            dyads[GenesisCollections.DirectedKey(dyad.A, dyad.B)] = mutable;
        }

        var provenance = new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal);
        foreach (var pair in seed.Provenance)
        {
            provenance[pair.Key] = pair.Value;
        }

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

        foreach (var dyad in seed.Dyads)
        {
            celState.Dyads[GenesisCollections.DirectedKey(dyad.A, dyad.B)] = dyad;
        }

        foreach (var couple in seed.Couples)
        {
            celState.Couples[GenesisCollections.OrderedKey(couple.A, couple.B)] = couple;
        }

        var rng = new GenesisRng(seed.SeedValue, seed.Draws);
        var llmCallId = genesisLlmCallIds.Count == 0 ? null : genesisLlmCallIds[genesisLlmCallIds.Count - 1];
        var backstory = new List<PropositionSeed>(seed.Backstory);

        foreach (var pair in input.Setup.Pairs)
        {
            if (pair.OriginTypeId is not null)
            {
                continue;
            }

            GenesisProposalOrigin? proposed = null;
            foreach (var proposedOrigin in proposal.Origins!)
            {
                if (string.Equals(GenesisCollections.OrderedKey(proposedOrigin.A, proposedOrigin.B), GenesisCollections.OrderedKey(pair.A, pair.B), StringComparison.Ordinal))
                {
                    proposed = proposedOrigin;
                    break;
                }
            }

            if (proposed is null)
            {
                throw new DramaConfigurationException(
                    "GEN-004",
                    $"Pair '{pair.A}' + '{pair.B}' has no proposed origin type; the start is blocked.");
            }

            if (!input.OriginTypes.TryGetValue(proposed.OriginTypeId, out var origin))
            {
                throw new DramaConfigurationException(
                    "GEN-004",
                    $"Pair '{pair.A}' + '{pair.B}' references unknown origin type '{proposed.OriginTypeId}'.");
            }

            var forward = GenesisDraftBuilder.CreateOriginDyad(
                input,
                rng,
                celState,
                provenance,
                pair.A,
                pair.B,
                proposed.OriginTypeId,
                origin,
                GenesisSource.Genesis,
                llmCallId);
            var backward = GenesisDraftBuilder.CreateOriginDyad(
                input,
                rng,
                celState,
                provenance,
                pair.B,
                pair.A,
                proposed.OriginTypeId,
                origin,
                GenesisSource.Genesis,
                llmCallId);

            dyads[GenesisCollections.DirectedKey(pair.A, pair.B)] = forward;
            dyads[GenesisCollections.DirectedKey(pair.B, pair.A)] = backward;

            GenesisDraftBuilder.ApplyHusbandOriginRanges(
                input,
                rng,
                celState,
                dyads,
                agents,
                provenance,
                pair.A,
                pair.B,
                proposed.OriginTypeId,
                origin);

            foreach (var fact in origin.BackstoryFacts)
            {
                if (!input.FactTypes.ContainsKey(fact.FactTypeId))
                {
                    throw new DramaConfigurationException(
                        "GEN-007",
                        $"Origin '{proposed.OriginTypeId}' references unknown fact type '{fact.FactTypeId}'.");
                }

                var args = GenesisValues.NormalizeArgs(
                    fact.Args,
                    $"Origin backstory fact of type '{fact.FactTypeId}'");
                var index = backstory.Count;
                backstory.Add(new PropositionSeed(fact.FactTypeId, args, true, "Backstory"));
                provenance[GenesisDraftBuilder.BackstoryProvenanceKey(index)] =
                    new GenesisProvenance(
                        GenesisSource.Genesis,
                        GenesisHistory.PairRef(pair.A, pair.B, "origin:" + proposed.OriginTypeId),
                        null,
                        llmCallId);
            }
        }

        // The proposal only fills open origins; every dyad it created is new to the seed and needs its directional
        // attraction seeded now (ARCHITECTURE-V2 10.1). The draft's existing dyads were already derived.
        var existing = new HashSet<string>(
            seed.Dyads.Select(dyad => GenesisCollections.DirectedKey(dyad.A, dyad.B)),
            StringComparer.Ordinal);
        var marriages = new SortedDictionary<string, CoupleSeed>(StringComparer.Ordinal);
        foreach (var couple in seed.Couples)
        {
            marriages[GenesisCollections.OrderedKey(couple.A, couple.B)] = couple;
        }

        foreach (var pair in dyads)
        {
            if (existing.Contains(pair.Key))
            {
                continue;
            }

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

        foreach (var fact in proposal.Backstory!)
        {
            var args = GenesisValues.NormalizeArgs(
                fact.Args,
                $"Proposed backstory fact of type '{fact.FactTypeId}'");
            var index = backstory.Count;
            backstory.Add(new PropositionSeed(fact.FactTypeId, args, true, "Backstory"));
            provenance[GenesisDraftBuilder.BackstoryProvenanceKey(index)] =
                new GenesisProvenance(GenesisSource.Genesis, "proposal", null, llmCallId);
        }

        var couples = new List<CoupleSeed>(seed.Couples);
        foreach (var proposed in proposal.Couples!)
        {
            var updated = false;
            for (var i = 0; i < couples.Count; i++)
            {
                if (!string.Equals(GenesisCollections.OrderedKey(couples[i].A, couples[i].B), GenesisCollections.OrderedKey(proposed.A, proposed.B), StringComparison.Ordinal))
                {
                    continue;
                }

                couples[i] = couples[i] with { Type = proposed.Type };
                provenance["couple." + GenesisCollections.OrderedKey(proposed.A, proposed.B) + ".type"] =
                    new GenesisProvenance(GenesisSource.Genesis, "proposal", null, llmCallId);
                updated = true;
            }

            if (!updated)
            {
                throw new DramaConfigurationException(
                    "GEN-005",
                    $"Proposal names couple '{proposed.A}' + '{proposed.B}', which the seed does not carry.");
            }
        }

        var finalDyads = new List<DyadSeed>(dyads.Count);
        foreach (var pair in dyads)
        {
            finalDyads.Add(new DyadSeed(
                pair.Value.A,
                pair.Value.B,
                pair.Value.OriginTypeId,
                new SortedDictionary<string, decimal>(pair.Value.Vector, StringComparer.Ordinal),
                []));
        }

        var arrangements = seed.Arrangement;
        if (proposal.Arrangement is not null && arrangements.Source == GenesisSource.Operator)
        {
            arrangements = new ArrangementSeed(proposal.Arrangement.Id, GenesisSource.Genesis);
            provenance["arrangement"] = new GenesisProvenance(GenesisSource.Genesis, "proposal", null, llmCallId);
        }

        provenance["climate"] = new GenesisProvenance(GenesisSource.Genesis, "proposal", null, llmCallId);

        var assembled = seed with
        {
            Dyads = finalDyads,
            Couples = couples,
            Backstory = backstory,
            Arrangement = arrangements,
            Provenance = provenance,
            GenesisLlmCallIds = genesisLlmCallIds.ToList(),
            Draws = rng.Draws.ToList(),
            Climate = proposal.Climate,
        };

        // Recompute each pair's history fact ids against the final backstory list.
        var withHistory = new List<DyadSeed>(finalDyads.Count);
        foreach (var dyad in finalDyads)
        {
            withHistory.Add(dyad with
            {
                HistoryPropositionIds = GenesisHistory.ForPair(backstory, provenance, dyad.A, dyad.B),
            });
        }

        assembled = assembled with { Dyads = withHistory };
        assembled = assembled with { Diagnostics = GenesisDraftBuilder.SeedDiagnostics(input, assembled) };
        GenesisValidator.Validate(input, assembled, allowOpenPairs: false);
        return assembled;
    }
}
