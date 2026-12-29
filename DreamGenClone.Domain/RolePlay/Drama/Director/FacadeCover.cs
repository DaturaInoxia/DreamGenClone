using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-521: THE FACADE ENCOUNTER'S ROOM COVER IS STATE. A facade contact act is allowed by the room-cover reading
/// (<see cref="RoomGraph.ReadFacadeForAudience"/>), but that reading is a description of the room, not a committed
/// cover fact. The facade-only beats (publicfacade.*, facade.almost-seen, ...) read <c>cover</c>/<c>cover-change</c> and
/// were therefore blocked even while the act was legal. When the act OPENS the facade encounter, this writes the cover
/// it used into the same journal: the room cover kind, the cover-change, and the pair's concealment. It runs once, only
/// on the opening beat, only after the act landed, and only when the pair is not already under a cover. It never
/// reclassifies the encounter: the encounter kind is still the one the frame resolved.
/// <para>
/// D-544: the same room cover is also the pair's visibility at CONTRACT time. The opening beat has no committed cover
/// fact yet (the commit writes it), so the planner's stance and the orchestrator's contract would otherwise read the
/// pair as uncovered and compose the watch frame. The two <see cref="RoomCoverHidesPair(SceneBrief)"/> and
/// <see cref="RoomCoverHidesPair(LocationDefinition, StoryletEntry, IReadOnlyList{string}, int)"/> readers expose the
/// room-cover reading so the stance can read the cover the act itself is legal through, not only the cover state the
/// previous beat left behind.
/// </para>
/// </summary>
public static class FacadeCover
{
    public const string CoverFactType = "cover";

    public const string CoverChangeFactType = "cover-change";

    public const string TakenHow = "taken";

    /// <summary>D-540: the cover-change word when a facade cover is left behind on the route to the brief.</summary>
    public const string LeftHow = "left";

    /// <summary>
    /// D-523: a room cover used by a facade act is NOT the pair's brief cover. The normal <c>cover</c> fact is the
    /// Brief-scene marker (<c>ActSituationDerivation</c> derives Brief from any cover in force); the facade bridge marks
    /// its cover with this scope so the scene-kind derivation keeps the open encounter's kind, while concealment and the
    /// facade beats still read the cover. The ordinary pair-cover beats write no scope and keep their Brief meaning.
    /// </summary>
    public const string ScopeArg = "scope";

    public const string FacadeScope = "facade";

    /// <summary>The concealment the authored cover-taking beats set for a lap/lower-body cover.</summary>
    public const decimal ConcealmentOnTake = 50m;

    /// <summary>Optional cover-zone id argument on <c>cover</c> / <c>cover-change</c> facts (D-601).</summary>
    public const string ZoneIdArg = "zoneId";

    /// <summary>
    /// D-601: true when <paramref name="entry"/> is a cover-taking beat (<c>cover.pair.take</c> or
    /// <c>frame.cover.take</c>) whose contract and committed cover fact must bind to the room's resolved cover zone.
    /// </summary>
    public static bool IsCoverTakeBeat(StoryletEntry? entry)
        => entry is not null
            && (string.Equals(entry.Id, StoryletSelector.CoverStarterId, StringComparison.Ordinal)
                || string.Equals(entry.Id, "frame.cover.take", StringComparison.Ordinal));

    /// <summary>
    /// D-544: true when this beat's scene brief carries the authored room cover that hides its facade contact act from
    /// the husband and the other people present. The opening beat has no committed cover fact yet, so the contract's
    /// hidden frame and the facade clause read this room cover, not only <see cref="ConcealmentState.InForce"/>.
    /// A brief with no resolved situation fails through <see cref="SceneBrief.ActKind"/> (D-142: never defaulted).
    /// </summary>
    public static bool RoomCoverHidesPair(SceneBrief brief)
    {
        ArgumentNullException.ThrowIfNull(brief);
        return brief.ActKind == "facade" && brief.ContactAct && brief.FacadeSightline is not null;
    }

    /// <summary>
    /// D-544 / D-601: the same question before the scene brief exists (the agent-directed planner asks it for the beat
    /// the selector already chose). Reads the room graph exactly as <see cref="SceneBriefBuilder"/> does: the selected
    /// beat's facade family and one cover hiding every vantage of the given audience roles within the configured
    /// discover-risk ceiling and pinned zone (when open).
    /// </summary>
    public static bool RoomCoverHidesPair(
        LocationDefinition place,
        StoryletEntry selected,
        IReadOnlyList<string> audienceRoles,
        int coveredParticipantCount,
        decimal? maxDiscoverRisk = null,
        string? pinnedZoneId = null)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(audienceRoles);

        if (audienceRoles.Count == 0)
        {
            return false;
        }

        var family = IsCoverTakeBeat(selected)
            ? RoomGraph.WarmUpFamily
            : RoomGraph.FacadeFamily(selected.Payload);
        if (family is null)
        {
            return false;
        }

        return RoomGraph.ReadFacadeForAudience(
            place,
            audienceRoles,
            family,
            coveredParticipantCount,
            maxDiscoverRisk,
            pinnedZoneId) is not null;
    }

    /// <summary>
    /// The engine effects the opening facade beat commits. Empty when this beat does not open a facade contact
    /// encounter, did not land, has no authored facade sightline, or all bound active participants already share a cover
    /// in force.
    /// </summary>
    public static IReadOnlyList<string> Effects(
        IReadOnlyDictionary<string, string> bindings,
        RoomSightline? sightline,
        int sceneNumber,
        bool opensScene,
        bool actLanded,
        bool facadeContactAct,
        IReadOnlyList<Fact> facts,
        bool includeHusband = false)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(facts);

        if (!opensScene || !actLanded || !facadeContactAct || sightline is null)
        {
            return [];
        }

        if (sceneNumber < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The opening facade beat has no scene number (got {sceneNumber}); the cover-change cannot be recorded.");
        }

        if (string.IsNullOrWhiteSpace(sightline.ZoneKind))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "The facade sightline has no cover-zone kind; the opening facade act cannot record the cover it used.");
        }

        if (!TryActiveParticipants(bindings, includeHusband, out var others, out var participantIds))
        {
            return [];
        }

        if (HasCoverInForceForAll(facts, participantIds))
        {
            return [];
        }

        var primaryOtherRole = others[0].Key;
        var kind = Escape(sightline.ZoneKind);
        var zoneId = Escape(sightline.ZoneId);
        var concealment = ConcealmentOnTake.ToString(CultureInfo.InvariantCulture);

        var effects = new List<string>(others.Count + 2);
        if (participantIds.Count >= 3)
        {
            var sortedParticipants = new List<string>(participantIds.Count);
            foreach (var participantId in participantIds)
            {
                sortedParticipants.Add(EscapeParticipant(participantId));
            }

            sortedParticipants.Sort(StringComparer.Ordinal);
            var participantsLiteral = string.Join(";", sortedParticipants);
            effects.Add(
                $"fact('{CoverFactType}', {{a: wife, b: {primaryOtherRole}, {ConcealmentState.ParticipantsArg}: '{participantsLiteral}', kind: '{kind}', {ScopeArg}: '{FacadeScope}', {ZoneIdArg}: '{zoneId}'}}, channel: 'Private')");
        }
        else
        {
            effects.Add(
                $"fact('{CoverFactType}', {{a: wife, b: {primaryOtherRole}, kind: '{kind}', {ScopeArg}: '{FacadeScope}', {ZoneIdArg}: '{zoneId}'}}, channel: 'Private')");
        }

        effects.Add(
            $"fact('{CoverChangeFactType}', {{a: wife, b: {primaryOtherRole}, to: '{kind}', how: '{TakenHow}', scene: {sceneNumber}, {ScopeArg}: '{FacadeScope}', {ZoneIdArg}: '{zoneId}'}}, channel: 'Public')");

        foreach (var otherBinding in others)
        {
            effects.Add($"set(dyad(wife, {otherBinding.Key}).concealment, {concealment})");
        }

        return effects;
    }

    /// <summary>
    /// D-523: true when the newest cover in force for the pair is a facade-scoped room cover. The scene-kind derivation
    /// must ignore that cover for the Brief precedence; the concealment and the facade-only beats still read it.
    /// Recognizes covers naming <paramref name="wife"/> and <paramref name="other"/> via either <c>(a, b)</c> or
    /// <c>participants</c>.
    /// </summary>
    public static bool IsFacadeScopedCover(IReadOnlyList<Fact> facts, string wife, string other)
    {
        ArgumentNullException.ThrowIfNull(facts);

        if (string.Equals(wife, other, StringComparison.Ordinal))
        {
            return false;
        }

        var concealment = ConcealmentState.InForce(facts);
        if (!concealment.SharesGroupWith(wife, other))
        {
            return false;
        }

        foreach (var record in concealment.Records)
        {
            if (!string.Equals(record.FactTypeId, CoverFactType, StringComparison.Ordinal)
                || string.Equals(record.Cover, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase)
                || !record.Agents.Contains(wife, StringComparer.Ordinal)
                || !record.Agents.Contains(other, StringComparer.Ordinal))
            {
                continue;
            }

            var fact = facts[record.Order - 1];
            return fact.Args.TryGetValue(ScopeArg, out var scope)
                && scope is string scopeText
                && string.Equals(scopeText, FacadeScope, StringComparison.Ordinal);
        }

        return false;
    }

    /// <summary>
    /// True when an active <c>cover</c> fact currently covers both <paramref name="wife"/> and <paramref name="other"/>
    /// in one shared cover group, via either <c>(a, b)</c> or <c>participants</c>.
    /// </summary>
    public static bool HasCoverInForce(IReadOnlyList<Fact> facts, string wife, string other)
    {
        ArgumentNullException.ThrowIfNull(facts);

        if (string.Equals(wife, other, StringComparison.Ordinal))
        {
            return false;
        }

        return HasCoverInForceForAll(facts, [wife, other]);
    }

    private static bool HasCoverInForceForAll(IReadOnlyList<Fact> facts, IReadOnlyList<string> participants)
    {
        var concealment = ConcealmentState.InForce(facts);
        foreach (var record in concealment.Records)
        {
            if (!string.Equals(record.FactTypeId, CoverFactType, StringComparison.Ordinal)
                || string.Equals(record.Cover, ConcealmentState.NoCover, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var coversAll = true;
            foreach (var participantId in participants)
            {
                if (!record.Agents.Contains(participantId, StringComparer.Ordinal))
                {
                    coversAll = false;
                    break;
                }
            }

            if (coversAll)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryActiveParticipants(
        IReadOnlyDictionary<string, string> bindings,
        bool includeHusband,
        out List<KeyValuePair<string, string>> others,
        out List<string> participantIds)
    {
        others = [];
        participantIds = [];

        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId) || string.IsNullOrWhiteSpace(wifeId))
        {
            return false;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal) { wifeId };
        participantIds.Add(wifeId);

        foreach (var pair in DramaRoles.OtherBindings(bindings))
        {
            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                continue;
            }

            if (seen.Add(pair.Value))
            {
                others.Add(pair);
                participantIds.Add(pair.Value);
            }
        }

        if (others.Count == 0)
        {
            return false;
        }

        if (includeHusband
            && bindings.TryGetValue(DramaRoles.Husband, out var husbandId)
            && !string.IsNullOrWhiteSpace(husbandId)
            && seen.Add(husbandId))
        {
            participantIds.Add(husbandId);
        }

        return true;
    }

    /// <summary>
    /// The CEL effect strings carry the cover kind as a single-quoted literal. The lexer has no escapes, so an
    /// apostrophe would silently truncate the effect; the authored zone kind must not contain one. This is a
    /// configuration failure, never a guessed replacement.
    /// </summary>
    private static string Escape(string value)
    {
        if (value.IndexOf('\'') >= 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The facade cover kind \"{value}\" contains a single quote, which the CEL effect syntax cannot carry.");
        }

        return value;
    }

    private static string EscapeParticipant(string value)
    {
        var escaped = Escape(value);
        if (escaped.IndexOf(';') >= 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The facade cover participant id \"{value}\" contains a semicolon, which collides with the participants delimiter.");
        }

        return escaped;
    }
}
