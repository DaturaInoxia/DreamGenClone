using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-592 (2026-12-27): plan-time observation grounding for <c>discovery.someone-notices*</c>.
/// <para>
/// Deterministically selects the concrete committed <c>observed-interaction</c> fact the husband is reacting to,
/// supplies the writer/verifier grounding clauses naming that interaction and other man, and links the committed
/// discovery <c>noticed</c> fact back to <see cref="ObservationFactId"/> so <see cref="HusbandAcceptance"/> accepts
/// only verified discovery outcomes and never unrelated generic signs.
/// </para>
/// </summary>
public sealed record DiscoveryGround(
    string ObservationFactId,
    string SourceFactId,
    string HusbandAgentId,
    string WifeAgentId,
    string OtherAgentId,
    string OtherDisplayName,
    string How,
    string Kind)
{
    public const string DiscoverySourceValue = "discovery";
    public const string NoticingPrefix = "discovery.someone-notices";

    public static bool IsNoticingStoryletId(string? storyletId)
        => !string.IsNullOrWhiteSpace(storyletId)
            && (string.Equals(storyletId, NoticingPrefix, StringComparison.Ordinal)
                || storyletId.StartsWith(NoticingPrefix + ".", StringComparison.Ordinal));

    /// <summary>
    /// Resolves the concrete <c>observed-interaction</c> grounding for a <c>discovery.someone-notices*</c> beat.
    /// Returns null for all other storylets; fails fast with <c>DRAMA-CFG-002</c> if a noticing beat is planned
    /// without a qualifying committed <c>observed-interaction</c>.
    /// </summary>
    public static DiscoveryGround? Resolve(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        DramaState state,
        IReadOnlyDictionary<string, string> displayNames)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(displayNames);

        if (!IsNoticingStoryletId(storylet.Id))
        {
            return null;
        }

        if (!bindings.TryGetValue(DramaRoles.Husband, out var husbandId) || string.IsNullOrWhiteSpace(husbandId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Discovery ground: storylet '{storylet.Id}' has no binding for role '{DramaRoles.Husband}'.");
        }

        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId) || string.IsNullOrWhiteSpace(wifeId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Discovery ground: storylet '{storylet.Id}' has no binding for role '{DramaRoles.Wife}'.");
        }

        Fact? chosen = null;
        foreach (var fact in state.Facts)
        {
            if (!fact.Truth
                || !string.Equals(fact.FactTypeId, DiscoveryObservation.FactTypeId, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("a", out var rawA) || !string.Equals(rawA as string, husbandId, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("b", out var rawB) || !string.Equals(rawB as string, wifeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (chosen is null
                || fact.StepIndex > chosen.StepIndex
                || (fact.StepIndex == chosen.StepIndex && fact.ClockMinute > chosen.ClockMinute)
                || (fact.StepIndex == chosen.StepIndex
                    && fact.ClockMinute == chosen.ClockMinute
                    && string.CompareOrdinal(fact.FactId, chosen.FactId) > 0))
            {
                chosen = fact;
            }
        }

        if (chosen is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Discovery ground: storylet '{storylet.Id}' requires a committed '{DiscoveryObservation.FactTypeId}' "
                + $"fact for husband '{husbandId}' and wife '{wifeId}', but none exists in state.");
        }

        var otherId = RequireArg(chosen, "c", storylet.Id);
        var sourceId = RequireArg(chosen, "source", storylet.Id);
        var how = RequireArg(chosen, "how", storylet.Id);
        var kind = RequireArg(chosen, "kind", storylet.Id);

        if (!displayNames.TryGetValue(otherId, out var otherName) || string.IsNullOrWhiteSpace(otherName))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Discovery ground: observed other man '{otherId}' from '{chosen.FactId}' has no display name.");
        }

        return new DiscoveryGround(
            chosen.FactId,
            sourceId,
            husbandId,
            wifeId,
            otherId,
            otherName,
            how,
            kind);
    }

    public static (string MustInclude, string MustNot) ContractClauses(DiscoveryGround ground, string wifeName)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeName);

        var verb = string.Equals(ground.How, DiscoveryObservation.Heard, StringComparison.Ordinal)
            ? "heard"
            : "saw";
        var interaction = ReadableKind(ground.Kind);
        var include =
            $"His attention sharpens on the interaction he actually {verb} between {wifeName} and {ground.OtherDisplayName} "
            + $"({interaction}); the sign he cannot un-notice is tied to that observed moment, not an unrelated detail.";
        const string mustNot = "an unrelated sign or a different man from the interaction he observed";
        return (include, mustNot);
    }

    private static string ReadableKind(string kind) => kind switch
    {
        "courted" => "their public exchange",
        "facade-held" => "the closeness she held under cover",
        "intimacy-step" or "act-in-progress" or "sexual-contact" => "their physical intimacy",
        _ => kind,
    };

    private static string RequireArg(Fact fact, string argName, string storyletId)
    {
        if (fact.Args.TryGetValue(argName, out var raw) && raw is string text && !string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Discovery ground: '{DiscoveryObservation.FactTypeId}' fact '{fact.FactId}' for storylet '{storyletId}' "
            + $"is missing required string argument '{argName}'.");
    }
}
