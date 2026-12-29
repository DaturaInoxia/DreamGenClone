using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-239: the room graph's vocabulary and its pure lookups. A place's authored <see cref="CoverZone"/>s,
/// <see cref="Vantage"/>s and <see cref="Sightline"/>s say what the furniture hides, who sees from where, and what sits
/// between - the geometry the facade needs and the old affordances could not express.
/// <para>
/// This class holds no prose and makes no choice: it names the shared vocabulary the validator, the projector and the
/// readers use, and it resolves a sightline by its endpoints. The readers decide what to do with a state; the data
/// describes the room.
/// </para>
/// </summary>
public static class RoomGraph
{
    /// <summary>The occluding heights a cover zone may author, shallowest first.</summary>
    public static readonly IReadOnlyList<string> CoverHeights = ["lap", "waist", "chest", "shoulder", "full"];

    /// <summary>How a cover zone meets a line of sight: it ends it, passes it as shapes, or returns it.</summary>
    public static readonly IReadOnlyList<string> Opacities = ["opaque", "translucent", "reflective"];

    /// <summary>Whether the cover can be moved or is the door's own swing.</summary>
    public static readonly IReadOnlyList<string> Fixities = ["fixed", "movable", "door-swing"];

    /// <summary>What a cover zone can hide from a viewer.</summary>
    public static readonly IReadOnlyList<string> CoveredParts =
        ["lap", "lower-body", "standing-grope", "seated-act", "upper-body", "whole-body", "faces"];

    /// <summary>The facade family for the warm-up bands a lap/standing cover can hide (1f, 2c).</summary>
    public const string WarmUpFamily = "warm-up";

    /// <summary>
    /// D-460 (2026-12-18): the face-level warm-up family. The kiss (1c), neck (1d), and hold (1e) are at mouth/face
    /// height: a waist/chest cover hides the lap and hands but leaves the faces over it, so their cover reading asks
    /// the zone to hide <c>faces</c> or <c>whole-body</c>, never the lap-level <c>warm-up</c> family.
    /// </summary>
    public const string FaceLevelWarmUpFamily = "warm-up-face";

    /// <summary>
    /// D-601 (2026-12-29): chest/upper-body acts (2a bare-skin, 2d breast) expose the torso above the waist. A
    /// waist-high table/bar or low couch-back leaves the chest and upper body open to the room, so they require an
    /// <c>upper-body</c> or <c>whole-body</c> cover zone, never a lap-level cover.
    /// </summary>
    public const string UpperBodyActFamily = "upper-body-act";

    /// <summary>
    /// Full-body acts — grinding (1g clothed, 2e bare, 4c her grind), undress (2b), oral (5a/5b/6a), and non-seated
    /// penetrative sex — cannot hide behind a waist- or chest-height sofa/table/bar cover; they require a
    /// <c>whole-body</c> cover zone or a private room. D-601 classifies all grinding (including 1g) here because two
    /// bodies pressed together cannot hide behind a waist/standing cover.
    /// </summary>
    public const string FullBodyActFamily = "full-body-act";

    private static readonly string[] SeatedLapBodyCues =
        ["in his lap", "seated", "chair", "straddling"];

    private static readonly string[] FullBodyPenetrativeDisqualifiers =
        ["on her feet", "bent over", "hands and knees", "standing", "against the wall", "on her back", "face down"];

    /// <summary>The height a vantage's occupant is at.</summary>
    public static readonly IReadOnlyList<string> VantageHeights = ["seated", "standing", "kneeling"];

    /// <summary>The three sightline states: nothing between, something in the way, the line is broken.</summary>
    public static readonly IReadOnlyList<string> SightlineStates = ["clear", "partial", "blocked"];

    /// <summary>The cast roles a vantage may be for (the same roles the activity schedule names).</summary>
    public static readonly IReadOnlyList<string> VantageRoles = ["husband", "wife", "other", "guests"];

    /// <summary>True when the place authored any part of the room graph (a partial graph is a configuration error).</summary>
    public static bool HasAny(LocationDefinition place) =>
        place.CoverZones is not null || place.Vantages is not null || place.Sightlines is not null;

    /// <summary>True when all three parts are authored. A complete graph may still have zero zones (a corridor).</summary>
    public static bool IsComplete(LocationDefinition place) =>
        place.CoverZones is not null && place.Vantages is not null && place.Sightlines is not null;

    /// <summary>The cover zone with this id, or null when the place authors none.</summary>
    public static CoverZone? Zone(LocationDefinition place, string id)
    {
        if (place.CoverZones is null)
        {
            return null;
        }

        foreach (var zone in place.CoverZones)
        {
            if (string.Equals(zone.Id, id, StringComparison.Ordinal))
            {
                return zone;
            }
        }

        return null;
    }

    /// <summary>The vantage with this id, or null when the place authors none.</summary>
    public static Vantage? VantageOf(LocationDefinition place, string id)
    {
        if (place.Vantages is null)
        {
            return null;
        }

        foreach (var vantage in place.Vantages)
        {
            if (string.Equals(vantage.Id, id, StringComparison.Ordinal))
            {
                return vantage;
            }
        }

        return null;
    }

    /// <summary>The authored sightline from one endpoint to another, or null when the room does not record it.</summary>
    public static Sightline? Between(LocationDefinition place, string from, string to)
    {
        if (place.Sightlines is null)
        {
            return null;
        }

        foreach (var sightline in place.Sightlines)
        {
            if (string.Equals(sightline.From, from, StringComparison.Ordinal)
                && string.Equals(sightline.To, to, StringComparison.Ordinal))
            {
                return sightline;
            }
        }

        return null;
    }

    /// <summary>
    /// The vantages a role occupies in this room, in authored order. Empty when the place authors no room graph or marks
    /// no vantage for the role - the caller must treat that as "the engine cannot know where this person is", never as a
    /// guessed seat.
    /// </summary>
    public static IReadOnlyList<Vantage> VantagesOf(LocationDefinition place, string role)
    {
        if (place.Vantages is null)
        {
            return [];
        }

        var result = new List<Vantage>();
        foreach (var vantage in place.Vantages)
        {
            if (vantage.OccupiedBy.Contains(role, StringComparer.Ordinal))
            {
                result.Add(vantage);
            }
        }

        return result;
    }

    /// <summary>
    /// D-239: the one facade reading this room can give an act family, or null when the room cannot hide it from the
    /// role's vantage. It picks the cover zone whose <see cref="CoverZone.Covers"/> fits the act family's contact and
    /// whose sightline from a vantage the role occupies is the most occluded (<c>blocked</c> over <c>partial</c> over
    /// <c>clear</c>), deterministically by authored order on ties. A <c>clear</c> best line is returned as null: the
    /// piece is not a facade spot, and the caller must not call it one.
    /// <para>
    /// This reads the room; it never selects the beat. The manager's pick is law (the intent page), so a null here only
    /// means "the room does not offer this act a hidden spot from that vantage" - the caller prints that, it does not
    /// refuse the beat.
    /// </para>
    /// </summary>
    public static RoomSightline? ReadFacade(LocationDefinition place, string role, string? actFamily)

    {
        if (!IsComplete(place) || place.Vantages is null || place.CoverZones is null || place.Sightlines is null)
        {
            return null;
        }

        var wanted = HidingPartsOf(actFamily);
        if (wanted is null)
        {
            return null;
        }

        var vantages = VantagesOf(place, role);
        if (vantages.Count == 0)
        {
            return null;
        }

        RoomSightline? best = null;
        var bestScore = 0;
        foreach (var vantage in vantages)
        {
            foreach (var zone in place.CoverZones)
            {
                if (!zone.Covers.Any(part => wanted.Contains(part, StringComparer.Ordinal)))
                {
                    continue;
                }

                var sightline = Between(place, vantage.Id, zone.Id);
                if (sightline is null)
                {
                    continue;
                }

                var score = sightline.State switch
                {
                    "blocked" => 2,
                    "partial" => 1,
                    _ => 0,
                };
                if (score <= bestScore)
                {
                    continue;
                }

                bestScore = score;
                best = new RoomSightline(
                    vantage.Id,
                    vantage.Label,
                    zone.Id,
                    zone.Label,
                    zone.Kind,
                    sightline.State,
                    sightline.Reveals);
            }
        }

        return best;
    }

    /// <summary>
    /// Reads one shared cover zone for the whole visible audience. Every authored vantage for every role must have an
    /// occluding sightline to that same zone; missing vantages or sightlines do not prove cover. Capacity must also fit
    /// the participant set. Ties are resolved by lowest discover-risk (when present), then authored zone order.
    /// </summary>
    public static RoomSightline? ReadFacadeForAudience(
        LocationDefinition place, IReadOnlyList<string> roles, string? actFamily) =>
        ReadFacadeForAudience(place, roles, actFamily, coveredParticipantCount: 2, maxDiscoverRisk: null, pinnedZoneId: null);

    /// <summary>
    /// D-527 / D-601: reads one shared cover zone for the whole visible audience, enforcing participant capacity,
    /// optional <paramref name="maxDiscoverRisk"/> ceiling (when supplied, a zone missing <c>DiscoverRisk</c> fails
    /// fast with <c>DRAMA-CFG-002</c>, and any zone above the ceiling is ineligible), and optional
    /// <paramref name="pinnedZoneId"/> (when supplied, only that committed cover zone is evaluated so a facade
    /// encounter never silently relocates to a second zone mid-scene).
    /// </summary>
    public static RoomSightline? ReadFacadeForAudience(
        LocationDefinition place,
        IReadOnlyList<string> roles,
        string? actFamily,
        int coveredParticipantCount,
        decimal? maxDiscoverRisk = null,
        string? pinnedZoneId = null)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(roles);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(coveredParticipantCount);
        if (roles.Count == 0)
        {
            return null;
        }

        if (!IsComplete(place) || place.CoverZones is null)
        {
            return null;
        }

        var wanted = HidingPartsOf(actFamily);
        if (wanted is null)
        {
            return null;
        }

        RoomSightline? best = null;
        var bestScore = 0;
        var bestRisk = decimal.MaxValue;
        foreach (var zone in place.CoverZones)
        {
            if (!string.IsNullOrWhiteSpace(pinnedZoneId)
                && !string.Equals(zone.Id, pinnedZoneId, StringComparison.Ordinal))
            {
                continue;
            }

            if (maxDiscoverRisk is { } riskCeiling)
            {
                if (zone.DiscoverRisk is not { } zoneRisk || zoneRisk < 0m || zoneRisk > 100m)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Location '{place.Id}' cover zone '{zone.Id}' requires discoverRisk in [0, 100].");
                }

                if (zoneRisk > riskCeiling)
                {
                    continue;
                }
            }

            if (zone.MaxCoveredParticipants is not int capacity
                || capacity < coveredParticipantCount
                || !zone.Covers.Any(part => wanted.Contains(part, StringComparer.Ordinal)))
            {
                continue;
            }

            var candidateScore = int.MaxValue;
            RoomSightline? candidateWorst = null;
            var provenForEveryVantage = true;
            foreach (var role in roles)
            {
                var vantages = VantagesOf(place, role);
                if (vantages.Count == 0)
                {
                    provenForEveryVantage = false;
                    break;
                }

                foreach (var vantage in vantages)
                {
                    var sightline = Between(place, vantage.Id, zone.Id);
                    if (sightline is null)
                    {
                        provenForEveryVantage = false;
                        break;
                    }

                    var score = sightline.State switch
                    {
                        "blocked" => 2,
                        "partial" => 1,
                        _ => 0,
                    };
                    if (score == 0)
                    {
                        provenForEveryVantage = false;
                        break;
                    }

                    if (score < candidateScore)
                    {
                        candidateScore = score;
                        candidateWorst = new RoomSightline(
                            vantage.Id,
                            vantage.Label,
                            zone.Id,
                            zone.Label,
                            zone.Kind,
                            sightline.State,
                            sightline.Reveals);
                    }
                }

                if (!provenForEveryVantage)
                {
                    break;
                }
            }

            if (!provenForEveryVantage)
            {
                continue;
            }

            var candidateRisk = zone.DiscoverRisk is { } explicitRisk ? explicitRisk : decimal.MaxValue;
            if (candidateScore > bestScore || (candidateScore == bestScore && candidateRisk < bestRisk))
            {
                best = candidateWorst;
                bestScore = candidateScore;
                bestRisk = candidateRisk;
            }
        }

        return best;
    }

    /// <summary>
    /// D-601: true when <paramref name="place"/> has at least one cover zone that can hide a facade warm-up act for
    /// <paramref name="roles"/> within <paramref name="maxDiscoverRisk"/> (or, when no audience roles are present, at
    /// least one cover zone within <paramref name="maxDiscoverRisk"/> and capacity).
    /// </summary>
    public static bool HasViableCoverZone(
        LocationDefinition place,
        IReadOnlyList<string> roles,
        int coveredParticipantCount,
        decimal? maxDiscoverRisk)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(roles);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(coveredParticipantCount);

        if (place.CoverZones is not { Count: > 0 })
        {
            return false;
        }

        if (roles.Count > 0)
        {
            return ReadFacadeForAudience(
                place,
                roles,
                WarmUpFamily,
                coveredParticipantCount,
                maxDiscoverRisk) is not null;
        }

        foreach (var zone in place.CoverZones)
        {
            if (zone.MaxCoveredParticipants is not int capacity || capacity < coveredParticipantCount)
            {
                continue;
            }

            if (maxDiscoverRisk is { } riskCeiling)
            {
                if (zone.DiscoverRisk is not { } zoneRisk || zoneRisk < 0m || zoneRisk > 100m)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Location '{place.Id}' cover zone '{zone.Id}' requires discoverRisk in [0, 100].");
                }

                if (zoneRisk > riskCeiling)
                {
                    continue;
                }
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// D-463 (2026-12-18, session 707bef99 step 6): the pair's own room-graph cover. The wife and other man share an
    /// authored vantage (the garden bench), and a cover zone blocks at least one sightline TO that vantage (the pergola
    /// over the bench). The band is the LEAST occluded line to the pair's vantage (the path sees the bench, the house
    /// door and the bamboo gap see it partially), so a real but partial cover is not reported as full. Null when the pair
    /// share no authored vantage, no sightline reaches it, or no cover zone blocks a line to it.
    /// </summary>
    public static RoomPairCover? ReadPairCover(LocationDefinition place)
    {
        ArgumentNullException.ThrowIfNull(place);
        if (!IsComplete(place) || place.Vantages is null || place.CoverZones is null || place.Sightlines is null)
        {
            return null;
        }

        Vantage? shared = null;
        var others = VantagesOf(place, DramaRoles.Other);
        foreach (var wife in VantagesOf(place, DramaRoles.Wife))
        {
            if (others.Any(other => string.Equals(other.Id, wife.Id, StringComparison.Ordinal)))
            {
                shared = wife;
                break;
            }
        }

        if (shared is null)
        {
            return null;
        }

        var lines = place.Sightlines
            .Where(line => string.Equals(line.To, shared.Id, StringComparison.Ordinal))
            .ToList();
        if (lines.Count == 0)
        {
            return null;
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            if (string.Equals(line.State, "clear", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var zoneId in line.BlockedBy)
            {
                if (place.CoverZones.Any(zone => string.Equals(zone.Id, zoneId, StringComparison.Ordinal)))
                {
                    counts[zoneId] = counts.TryGetValue(zoneId, out var count) ? count + 1 : 1;
                }
            }
        }

        if (counts.Count == 0)
        {
            return null;
        }

        var bestZoneId = counts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .First()
            .Key;
        var zone = Zone(place, bestZoneId);
        if (zone is null)
        {
            return null;
        }

        var worst = lines
            .OrderBy(line => line.State switch
            {
                "blocked" => 2,
                "partial" => 1,
                _ => 0,
            })
            .ThenBy(line => line.Id, StringComparer.Ordinal)
            .First();

        var band = string.Equals(worst.State, "blocked", StringComparison.Ordinal)
            ? ConcealmentBand.Hidden
            : ConcealmentBand.Partly;
        return new RoomPairCover(
            shared.Id,
            shared.Label,
            zone.Id,
            zone.Label,
            zone.Kind,
            band,
            worst.State,
            worst.Reveals);
    }

    /// <summary>
    /// D-460 (2026-12-18): the one facade-family reader shared by the selector, the brief and the verifier. A kiss/neck
    /// or hold (1c/1d/1e) is a face-level contact; the oral acts (5a/5b/6a) and non-seated penetrative acts (standing,
    /// bent-over, hands-and-knees, prone, missionary, wall, riding, spoon, legs-up, pounding) require whole-body cover
    /// (<see cref="FullBodyActFamily"/>); seated lap penetrative acts keep <c>penetrative</c> (<c>seated-act</c> or
    /// <c>whole-body</c> cover); remaining warm-up rungs are the lap/standing family; other higher acts keep their
    /// finish family (manual/grinding). A display, an approach or a finish has no family here. D-535: 5a/5b oral are
    /// whole-body like 6a; a chest-high sofa back leaves the heads/mouths above it.
    /// </summary>
    public static string? FacadeFamily(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        var code = ActRungs.CodeOf(storylet);
        if (code is "1c" or "1d" or "1e")
        {
            return FaceLevelWarmUpFamily;
        }

        if (code is "2a" or "2d")
        {
            return UpperBodyActFamily;
        }

        if (code is "1g" or "2b" or "2e" or "4c" or "5a" or "5b" or "6a")
        {
            return FullBodyActFamily;
        }

        var family = ActStaging.FamilyOf(storylet);
        if (string.Equals(family, "penetrative", StringComparison.Ordinal))
        {
            return IsSeatedLapPenetrative(storylet, code) ? "penetrative" : FullBodyActFamily;
        }

        if (string.Equals(family, "grinding", StringComparison.Ordinal))
        {
            return FullBodyActFamily;
        }

        if (family is not null)
        {
            return family;
        }

        return code is not null && SceneSelectionContext.LadderRungOf(code) <= 2 ? WarmUpFamily : null;
    }

    /// <summary>
    /// Shared code-based facade-family mapping for callers that only hold an open-act <c>intimacy-step</c> code
    /// (such as a finish beat reading the open act's cover in <see cref="SceneBriefBuilder"/>).
    /// </summary>
    public static string? FacadeFamilyForCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        if (code is "1c" or "1d" or "1e")
        {
            return FaceLevelWarmUpFamily;
        }

        if (code is "2a" or "2d")
        {
            return UpperBodyActFamily;
        }

        if (code is "1g" or "2b" or "2e" or "4c" or "5a" or "5b" or "6a")
        {
            return FullBodyActFamily;
        }

        var family = FinishMoveSelector.ActFamilyOf(code);
        if (string.Equals(family, "penetrative", StringComparison.Ordinal))
        {
            return string.Equals(code, "8f", StringComparison.Ordinal) ? "penetrative" : FullBodyActFamily;
        }

        if (string.Equals(family, "grinding", StringComparison.Ordinal))
        {
            return FullBodyActFamily;
        }

        if (family is not null)
        {
            return family;
        }

        return SceneSelectionContext.LadderRungOf(code) <= 2 ? WarmUpFamily : null;
    }

    private static bool IsSeatedLapPenetrative(Storylet storylet, string? code)
    {
        var body = storylet.Mechanics?.Body;
        if (!string.IsNullOrWhiteSpace(body))
        {
            foreach (var disqualifier in FullBodyPenetrativeDisqualifiers)
            {
                if (body.Contains(disqualifier, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
        }

        if (string.Equals(code, "8f", StringComparison.Ordinal))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        foreach (var cue in SeatedLapBodyCues)
        {
            if (body.Contains(cue, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>What a cover zone must hide for an act family to be staged behind it (null for a non-act beat).</summary>
    private static IReadOnlyList<string>? HidingPartsOf(string? actFamily) => actFamily switch
    {
        "penetrative" => ["seated-act", "whole-body"],
        FullBodyActFamily => ["whole-body"],
        // D-601: chest/upper-body acts (2a bare-skin, 2d breast) require upper-body or whole-body cover.
        UpperBodyActFamily => ["upper-body", "whole-body"],
        "manual" or "oral" => ["lap", "lower-body"],
        // D-601: grinding (1g/2e/4c) requires whole-body cover like kissing and missionary.
        "grinding" => ["whole-body"],
        // A warm-up rung is a lap/waist contact act (1f clothed touch, 2c show-him).
        WarmUpFamily => ["lap", "lower-body", "standing-grope"],
        // D-460: a kiss/neck/hold is not hidden by a lap-level cover; the zone must hide the faces (or the whole body).
        FaceLevelWarmUpFamily => ["faces", "whole-body"],
        _ => null,
    };

    /// <summary>
    /// D-239: the writer-facing room description - the cover, the vantages and the sightlines, in the room's own words.
    /// Printed in the PLACE block so the prose can stage the plausible version instead of inventing one. Returns an empty
    /// string for a place that authors no complete graph (the documentation absence: the old affordances alone speak).
    /// </summary>
    public static string Describe(LocationDefinition place)
    {
        var resolvedSightlines = new List<(Sightline Sightline, string FromLabel, string ToLabel)>();
        if (place.Sightlines is not null)
        {
            foreach (var sightline in place.Sightlines)
            {
                var labels = ResolveSightlineLabels(place, sightline);
                resolvedSightlines.Add((sightline, labels.FromLabel, labels.ToLabel));
            }
        }

        if (!IsComplete(place) || place.CoverZones is null || place.Vantages is null || place.Sightlines is null)
        {
            return string.Empty;
        }

        var text = new System.Text.StringBuilder();
        if (place.CoverZones.Count > 0)
        {
            text.Append("Cover: ");
            for (var i = 0; i < place.CoverZones.Count; i++)
            {
                var zone = place.CoverZones[i];
                if (i > 0)
                {
                    text.Append("; ");
                }

                text.Append(zone.Label).Append(" (").Append(zone.Height).Append(", ").Append(zone.Position)
                    .Append(") hides ").Append(string.Join(" and ", zone.Covers));
                if (!string.IsNullOrWhiteSpace(zone.Note))
                {
                    text.Append(" - ").Append(zone.Note);
                }
            }

            text.AppendLine(".");
        }

        if (place.Vantages.Count > 0)
        {
            text.Append("From where: ");
            for (var i = 0; i < place.Vantages.Count; i++)
            {
                var vantage = place.Vantages[i];
                if (i > 0)
                {
                    text.Append("; ");
                }

                text.Append(vantage.Label).Append(" (").Append(vantage.Height).Append(", faces ")
                    .Append(vantage.Facing).Append(")");
                if (vantage.OccupiedBy.Count > 0)
                {
                    text.Append(" [").Append(string.Join(", ", vantage.OccupiedBy)).Append(']');
                }
            }

            text.AppendLine(".");
        }

        var rows = 0;
        foreach (var (sightline, fromLabel, toLabel) in resolvedSightlines)
        {
            if (rows >= 20)
            {
                break;
            }

            text.Append("- ").Append(fromLabel).Append(" to ").Append(toLabel).Append(": ").Append(sightline.State)
                .Append(" - ").Append(sightline.Reveals).AppendLine();
            rows++;
        }

        return text.ToString().TrimEnd();
    }

    private static (string FromLabel, string ToLabel) ResolveSightlineLabels(
        LocationDefinition place,
        Sightline sightline)
    {
        var source = VantageOf(place, sightline.From);
        if (source is null)
        {
            throw InvalidSightlineEndpoint(place, sightline, "from", sightline.From, "a vantage");
        }

        var destinationZone = Zone(place, sightline.To);
        if (destinationZone is not null)
        {
            return (source.Label, destinationZone.Label);
        }

        var destinationVantage = VantageOf(place, sightline.To);
        if (destinationVantage is null)
        {
            throw InvalidSightlineEndpoint(place, sightline, "to", sightline.To, "a vantage or cover zone");
        }

        return (source.Label, destinationVantage.Label);
    }

    private static DramaConfigurationException InvalidSightlineEndpoint(
        LocationDefinition place,
        Sightline sightline,
        string endpoint,
        string endpointId,
        string requiredReference)
        => new(
            "DRAMA-CFG-002",
            $"Place='{place.Id}', Sightline='{sightline.Id}', Endpoint='{endpoint}' ('{endpointId}'): must reference {requiredReference} in this place.");
}

/// <summary>
/// D-239: one facade reading - the vantage the viewer occupies, the cover zone the couple can use, and the sightline
/// between them in the room's own words. Computed by <see cref="RoomGraph.ReadFacade"/>; carried on the scene brief and
/// rendered as one sentence. It is a DESCRIPTION of the room, never a gate.
/// </summary>
public sealed record RoomSightline(
    string VantageId,
    string VantageLabel,
    string ZoneId,
    string ZoneLabel,
    string ZoneKind,
    string State,
    string Reveals);

/// <summary>
/// D-463: the pair's room-graph cover reading. Vantage is the pair's shared authored position (the garden bench), Zone
/// the cover that blocks a sightline to it (the pergola), Band the least occluded line to that vantage (the path sees the
/// bench, so Partly). The room graph says what furniture is over the pair; the brief/state use it as the pair's real
/// cover instead of the page's wisteria being unsupported.
/// </summary>
public sealed record RoomPairCover(
    string VantageId,
    string VantageLabel,
    string ZoneId,
    string ZoneLabel,
    string ZoneKind,
    ConcealmentBand Band,
    string State,
    string Reveals);
