using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-514 (DQ-12 RULED, 2026-12-21): pure creation-side projection that derives a short, concrete, writer-safe evidence
/// phrase strictly from a source <see cref="Fact"/> that the belief holder actually PERCEIVED.
/// <para>
/// Hard rules:
/// <list type="bullet">
/// <item>Only facts the holder actually perceived (and never <see cref="FactChannels.Backstory"/> bookkeeping or presence
/// sightings) may supply evidence;</item>
/// <item>Reads only concrete plain-language arguments (<c>what</c>, <c>act</c>/<c>place</c>, <c>code</c>, <c>kind</c>,
/// <c>loc</c>); never invents a generic proposition when none is present;</item>
/// <item>Never leaks raw agent ids, GUIDs, source fact ids, numeric bookkeeping (<c>gravity</c>, confidence, level), or
/// pretence labels.</item>
/// </list>
/// </para>
/// </summary>
public static class BeliefEvidence
{
    private const string PresentFactType = "present";

    private static readonly Regex GuidSubstring = new(
        @"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b",
        RegexOptions.Compiled);

    /// <summary>
    /// Derives concrete belief evidence from <paramref name="sourceFact"/> only when <paramref name="holderId"/>
    /// actually perceived it (its <see cref="Fact.FactId"/> is in <paramref name="perceivedFactIds"/>). Returns
    /// <c>null</c> when the fact was not perceived by the holder, is Backstory/presence bookkeeping, or carries no
    /// concrete writer-safe evidence argument.
    /// </summary>
    public static string? ExtractFromPerceivedFact(
        Fact sourceFact,
        string holderId,
        IReadOnlySet<string> perceivedFactIds,
        IReadOnlyDictionary<string, AgentRuntime>? agents = null,
        IReadOnlyCollection<LocationDefinition>? locations = null)
    {
        ArgumentNullException.ThrowIfNull(sourceFact);
        ArgumentException.ThrowIfNullOrWhiteSpace(holderId);
        ArgumentNullException.ThrowIfNull(perceivedFactIds);

        if (!perceivedFactIds.Contains(sourceFact.FactId))
        {
            return null;
        }

        return Extract(sourceFact, agents, locations);
    }

    /// <summary>
    /// Derives concrete belief evidence from an already-verified perceived <paramref name="sourceFact"/>, or
    /// <c>null</c> when the fact carries no concrete writer-safe evidence.
    /// </summary>
    public static string? Extract(
        Fact sourceFact,
        IReadOnlyDictionary<string, AgentRuntime>? agents = null,
        IReadOnlyCollection<LocationDefinition>? locations = null)
    {
        ArgumentNullException.ThrowIfNull(sourceFact);

        if (string.Equals(sourceFact.Channel, FactChannels.Backstory, StringComparison.Ordinal))
        {
            return null;
        }

        if (string.Equals(sourceFact.FactTypeId, SightingWriter.SeenFactType, StringComparison.Ordinal)
            || string.Equals(sourceFact.FactTypeId, PresentFactType, StringComparison.Ordinal))
        {
            return null;
        }

        if (TryConcreteArg(sourceFact, "what", agents, out var what))
        {
            return what;
        }

        var hasAct = TryConcreteArg(sourceFact, "act", agents, out var act);
        var hasPlace = TryPlaceOrLocation(sourceFact, "place", agents, locations, out var place);
        if (hasAct && hasPlace)
        {
            return $"{act} ({place})";
        }

        if (hasAct)
        {
            return act;
        }

        if (TryConcreteArg(sourceFact, "code", agents, out var code))
        {
            return hasPlace ? $"{code} ({place})" : code;
        }

        if (hasPlace)
        {
            return place;
        }

        if (TryConcreteArg(sourceFact, "kind", agents, out var kind))
        {
            return kind;
        }

        if (TryPlaceOrLocation(sourceFact, "loc", agents, locations, out var loc))
        {
            return loc;
        }

        return null;
    }

    private static bool TryConcreteArg(
        Fact sourceFact,
        string argName,
        IReadOnlyDictionary<string, AgentRuntime>? agents,
        out string value)
    {
        value = string.Empty;
        if (!sourceFact.Args.TryGetValue(argName, out var raw) || raw is not string text)
        {
            return false;
        }

        var cleaned = text.Trim().TrimEnd('.');
        if (cleaned.Length == 0 || LooksLikeRawIdentifier(cleaned, sourceFact, agents))
        {
            return false;
        }

        value = cleaned;
        return true;
    }

    private static bool TryPlaceOrLocation(
        Fact sourceFact,
        string argName,
        IReadOnlyDictionary<string, AgentRuntime>? agents,
        IReadOnlyCollection<LocationDefinition>? locations,
        out string label)
    {
        label = string.Empty;
        if (!sourceFact.Args.TryGetValue(argName, out var raw) || raw is not string text)
        {
            return false;
        }

        var trimmed = text.Trim().TrimEnd('.');
        if (trimmed.Length == 0)
        {
            return false;
        }

        if (locations is not null)
        {
            foreach (var location in locations)
            {
                if (string.Equals(location.Id, trimmed, StringComparison.Ordinal))
                {
                    var authored = location.Label.Trim().TrimEnd('.');
                    if (authored.Length == 0 || LooksLikeRawIdentifier(authored, sourceFact, agents))
                    {
                        return false;
                    }

                    label = authored;
                    return true;
                }
            }

            // For `loc`, an unmatched id when the scenario location table was supplied would leak a raw location slug.
            if (string.Equals(argName, "loc", StringComparison.Ordinal))
            {
                return false;
            }
        }

        if (LooksLikeRawIdentifier(trimmed, sourceFact, agents))
        {
            return false;
        }

        label = trimmed;
        return true;
    }

    private static bool LooksLikeRawIdentifier(
        string text,
        Fact sourceFact,
        IReadOnlyDictionary<string, AgentRuntime>? agents)
    {
        if (Guid.TryParse(text, out _) || GuidSubstring.IsMatch(text))
        {
            return true;
        }

        if (!string.IsNullOrEmpty(sourceFact.FactId)
            && string.Equals(text, sourceFact.FactId, StringComparison.Ordinal))
        {
            return true;
        }

        if (agents is not null && agents.ContainsKey(text))
        {
            return true;
        }

        return false;
    }
}
