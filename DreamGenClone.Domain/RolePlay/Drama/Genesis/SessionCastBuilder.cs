using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67; DQ-1, DQ-14=A, DQ-15=B, DQ-18=A): one operator-selected other man to add to a
/// session's projected <see cref="ScenarioSetup"/> copy at creation.
/// </summary>
public sealed record SessionOtherManAddition(
    string AgentId,
    string DisplayName,
    string CharacterDefinitionId,
    string StartLocationId,
    /// <summary>
    /// Optional explicit origins keyed by partner <c>AgentId</c> (wife, husband, existing other men). A missing key or
    /// null value leaves that pair's <see cref="PairDefinition.OriginTypeId"/> open (null) for step-0 genesis proposal;
    /// any provided non-null value must be non-blank and active in the catalog.
    /// </summary>
    IReadOnlyDictionary<string, string?>? PairOrigins = null,
    IReadOnlyList<PropositionSeed>? StatedFacts = null);

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67; DQ-1, DQ-14=A, DQ-15=B, DQ-18=A): pure per-session cast builder for
/// <c>/roleplay/create</c>. Every operation returns a brand-new <see cref="ScenarioSetup"/> without mutating its input
/// or touching catalog persistence. Capacity is enforced strictly through <see cref="ScenarioCastValidator.Validate"/>
/// (1..<c>maxOtherMen</c>, ceiling 9, naming every cast ID, zero truncation), minimum starting other men is 1
/// (<c>DQ-15=B</c>), and adding an other man generates every required directed <see cref="PairDefinition"/> entry per
/// <c>DQ-18=A</c>.
/// </summary>
public static class SessionCastBuilder
{
    /// <summary>DQ-15 = B: minimum starting other-man count at session creation.</summary>
    public const int MinimumStartingOtherMen = 1;

    /// <summary>
    /// The existing cast members that require canonical <see cref="PairDefinition"/> entries with any newly added other
    /// man per <c>DQ-18=A</c>: the wife first, then the husband (when present), then every existing other man,
    /// preserving cast order within each role bucket.
    /// </summary>
    public static IReadOnlyList<CastMember> RequiredPairPartners(ScenarioSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var wives = new List<CastMember>();
        var husbands = new List<CastMember>();
        var others = new List<CastMember>();
        foreach (var member in setup.Cast)
        {
            if (string.Equals(member.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                wives.Add(member);
            }
            else if (string.Equals(member.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                husbands.Add(member);
            }
            else if (DramaRoles.IsOtherMan(member.Role))
            {
                others.Add(member);
            }
        }

        var partners = new List<CastMember>(wives.Count + husbands.Count + others.Count);
        partners.AddRange(wives);
        partners.AddRange(husbands);
        partners.AddRange(others);
        return partners;
    }

    public static ScenarioSetup AddOtherMan(ScenarioSetup setup, SessionOtherManAddition addition)
        => AddOtherMan(setup, addition, "session", allowedOriginTypeIds: null);

    public static ScenarioSetup AddOtherMan(
        ScenarioSetup setup,
        SessionOtherManAddition addition,
        string scenarioId,
        IReadOnlySet<string>? allowedOriginTypeIds = null)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(addition);

        var entryId = string.IsNullOrWhiteSpace(scenarioId) ? "session" : scenarioId;

        if (string.IsNullOrWhiteSpace(addition.AgentId))
        {
            throw ConfigError(entryId, "agentId", "a non-blank agentId is required to add an other man.");
        }

        if (string.IsNullOrWhiteSpace(addition.DisplayName))
        {
            throw ConfigError(
                entryId,
                "displayName",
                $"agent '{addition.AgentId}' requires a non-blank displayName.");
        }

        if (string.IsNullOrWhiteSpace(addition.CharacterDefinitionId))
        {
            throw ConfigError(
                entryId,
                "characterDefinitionId",
                $"agent '{addition.AgentId}' requires an active characterDefinitionId (O-14: no invented characters).");
        }

        if (string.IsNullOrWhiteSpace(addition.StartLocationId))
        {
            throw ConfigError(
                entryId,
                "startLocationId",
                $"agent '{addition.AgentId}' requires an explicit starting location from the scenario's rooms.");
        }

        var locationExists = false;
        foreach (var location in setup.Locations)
        {
            if (string.Equals(location.Id, addition.StartLocationId, StringComparison.Ordinal))
            {
                locationExists = true;
                break;
            }
        }

        if (!locationExists)
        {
            var declared = string.Join(
                ", ",
                setup.Locations.Select(location => location.Id).OrderBy(id => id, StringComparer.Ordinal));
            throw ConfigError(
                entryId,
                "startLocationId",
                $"agent '{addition.AgentId}' names startLocationId '{addition.StartLocationId}', which is not in "
                + $"ScenarioSetup.Locations [{declared}].");
        }

        var castIds = new HashSet<string>(StringComparer.Ordinal);
        var hasWife = false;
        foreach (var existing in setup.Cast)
        {
            castIds.Add(existing.AgentId);
            if (string.Equals(existing.AgentId, addition.AgentId, StringComparison.Ordinal))
            {
                throw ConfigError(
                    entryId,
                    "cast",
                    $"agent '{addition.AgentId}' is already in the session cast and cannot be added twice.");
            }

            if (string.Equals(existing.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                hasWife = true;
            }
        }

        if (!hasWife)
        {
            throw ConfigError(
                entryId,
                "cast",
                $"cannot add other man '{addition.AgentId}' because the session cast has no '{DramaRoles.Wife}' member.");
        }

        ValidatePairOrigins(entryId, addition, castIds, allowedOriginTypeIds);

        var statedFacts = new List<PropositionSeed>();
        if (addition.StatedFacts is not null)
        {
            statedFacts.AddRange(addition.StatedFacts);
        }

        var newMember = new CastMember(
            addition.AgentId,
            addition.DisplayName,
            addition.CharacterDefinitionId,
            DramaRoles.Other,
            CastControl.Engine,
            Principal: true,
            statedFacts);

        var expandedCast = new List<CastMember>(setup.Cast.Count + 1);
        expandedCast.AddRange(setup.Cast);
        expandedCast.Add(newMember);

        var expandedPresence = new List<Presence>(setup.StartPresence.Count + 1);
        foreach (var presence in setup.StartPresence)
        {
            if (string.Equals(presence.AgentId, addition.AgentId, StringComparison.Ordinal))
            {
                throw ConfigError(
                    entryId,
                    "startPresence",
                    $"agent '{addition.AgentId}' already has a startPresence row in the session setup.");
            }

            expandedPresence.Add(presence);
        }

        expandedPresence.Add(new Presence(addition.AgentId, addition.StartLocationId));

        var partners = RequiredPairPartners(setup);
        var expandedPairs = new List<PairDefinition>(setup.Pairs.Count + partners.Count);
        var existingUnorderedPairs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in setup.Pairs)
        {
            expandedPairs.Add(pair);
            existingUnorderedPairs.Add(GenesisCollections.OrderedKey(pair.A, pair.B));
        }

        // DQ-18 = A: emit ONE canonical PairDefinition(partner, addition.AgentId, originTypeId) per required partner
        // (wife first, then husband when present, then existing other men), deduplicated by unordered pair key.
        // GenesisDraftBuilder.BuildDyads and GenesisSeedAssembler.Apply already expand each canonical PairDefinition
        // into both directed DyadRuntimes (partner|M and M|partner) without duplicating backstory facts or GEN-004 gaps.
        foreach (var partner in partners)
        {
            string? originTypeId = null;
            if (addition.PairOrigins is not null
                && addition.PairOrigins.TryGetValue(partner.AgentId, out var chosenOrigin))
            {
                originTypeId = chosenOrigin;
            }

            var unorderedKey = GenesisCollections.OrderedKey(partner.AgentId, addition.AgentId);
            if (existingUnorderedPairs.Add(unorderedKey))
            {
                expandedPairs.Add(new PairDefinition(partner.AgentId, addition.AgentId, originTypeId, []));
            }
        }

        var updated = setup with
        {
            Cast = expandedCast,
            Pairs = expandedPairs,
            StartPresence = expandedPresence,
        };

        // DQ-1: validate 1..maxOtherMen (ceiling 9); over-capacity fails DRAMA-CFG-002 naming every cast ID.
        ScenarioCastValidator.Validate(updated, entryId);
        return updated;
    }

    public static ScenarioSetup RemoveOtherMan(
        ScenarioSetup setup,
        string agentId,
        string? personaAgentId = null)
        => RemoveOtherMan(setup, agentId, personaAgentId, "session");

    public static ScenarioSetup RemoveOtherMan(
        ScenarioSetup setup,
        string agentId,
        string? personaAgentId,
        string scenarioId)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var entryId = string.IsNullOrWhiteSpace(scenarioId) ? "session" : scenarioId;

        if (string.IsNullOrWhiteSpace(agentId))
        {
            throw ConfigError(entryId, "agentId", "a non-blank agentId is required to remove an other man.");
        }

        CastMember? target = null;
        var otherManCount = 0;
        foreach (var member in setup.Cast)
        {
            if (DramaRoles.IsOtherMan(member.Role))
            {
                otherManCount++;
            }

            if (string.Equals(member.AgentId, agentId, StringComparison.Ordinal))
            {
                target = member;
            }
        }

        if (target is null)
        {
            throw ConfigError(
                entryId,
                "cast",
                $"agent '{agentId}' is not in the session cast and cannot be removed.");
        }

        if (!DramaRoles.IsOtherMan(target.Role))
        {
            throw ConfigError(
                entryId,
                "cast",
                $"agent '{agentId}' has protected role '{target.Role}'; only other-man cast members can be removed at session creation.");
        }

        if (!string.IsNullOrWhiteSpace(personaAgentId)
            && string.Equals(personaAgentId, agentId, StringComparison.Ordinal))
        {
            throw ConfigError(
                entryId,
                "persona",
                $"agent '{agentId}' is pinned as the session persona; clear or change the persona before removing "
                + "this character (persona is never switched silently).");
        }

        // DQ-15 = B: minimum starting other-man count at creation is 1.
        if (otherManCount - 1 < MinimumStartingOtherMen)
        {
            throw ConfigError(
                entryId,
                "cast",
                $"cannot remove other man '{agentId}': at least {MinimumStartingOtherMen} starting other man is "
                + "required at session creation (DQ-15=B).");
        }

        foreach (var couple in setup.Couples)
        {
            if (string.Equals(couple.A, agentId, StringComparison.Ordinal)
                || string.Equals(couple.B, agentId, StringComparison.Ordinal))
            {
                throw ConfigError(
                    entryId,
                    "couples",
                    $"agent '{agentId}' is referenced by marriage couple '{couple.A}' + '{couple.B}' and cannot be removed.");
            }
        }

        var remainingCast = new List<CastMember>(setup.Cast.Count - 1);
        foreach (var member in setup.Cast)
        {
            if (!string.Equals(member.AgentId, agentId, StringComparison.Ordinal))
            {
                remainingCast.Add(member);
            }
        }

        var remainingPairs = new List<PairDefinition>(setup.Pairs.Count);
        foreach (var pair in setup.Pairs)
        {
            if (!string.Equals(pair.A, agentId, StringComparison.Ordinal)
                && !string.Equals(pair.B, agentId, StringComparison.Ordinal))
            {
                remainingPairs.Add(pair);
            }
        }

        var remainingPresence = new List<Presence>(setup.StartPresence.Count);
        foreach (var presence in setup.StartPresence)
        {
            if (!string.Equals(presence.AgentId, agentId, StringComparison.Ordinal))
            {
                remainingPresence.Add(presence);
            }
        }

        var updated = setup with
        {
            Cast = remainingCast,
            Pairs = remainingPairs,
            StartPresence = remainingPresence,
        };

        ScenarioCastValidator.Validate(updated, entryId);
        return updated;
    }

    private static void ValidatePairOrigins(
        string entryId,
        SessionOtherManAddition addition,
        HashSet<string> castIds,
        IReadOnlySet<string>? allowedOriginTypeIds)
    {
        if (addition.PairOrigins is null)
        {
            return;
        }

        foreach (var entry in addition.PairOrigins)
        {
            if (string.IsNullOrWhiteSpace(entry.Key) || !castIds.Contains(entry.Key))
            {
                throw ConfigError(
                    entryId,
                    "pairs",
                    $"origin override for '{addition.AgentId}' names partner '{entry.Key}', who is not in the current session cast.");
            }

            if (entry.Value is null)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.Value))
            {
                throw ConfigError(
                    entryId,
                    "pairs",
                    $"origin for pair '{entry.Key}' + '{addition.AgentId}' must be an active origin type id or null (open for genesis proposal).");
            }

            if (allowedOriginTypeIds is not null && !allowedOriginTypeIds.Contains(entry.Value))
            {
                throw ConfigError(
                    entryId,
                    "pairs",
                    $"origin '{entry.Value}' for pair '{entry.Key}' + '{addition.AgentId}' is not an active OriginType.");
            }
        }
    }

    private static DramaConfigurationException ConfigError(string entryId, string field, string detail)
        => new(
            "DRAMA-CFG-002",
            $"Kind='ScenarioSetup', EntryId='{entryId}', Field='{field}': {detail}");
}
