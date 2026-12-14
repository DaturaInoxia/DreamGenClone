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
        ["lap", "lower-body", "standing-grope", "seated-act", "whole-body", "faces"];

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
                    sightline.State,
                    sightline.Reveals);
            }
        }

        return best;
    }

    /// <summary>What a cover zone must hide for an act family to be staged behind it (null for a non-act beat).</summary>
    private static IReadOnlyList<string>? HidingPartsOf(string? actFamily) => actFamily switch
    {
        "penetrative" => ["seated-act", "lap", "lower-body"],
        "manual" or "oral" => ["lap", "lower-body"],
        "grinding" => ["lap", "standing-grope"],
        // A warm-up rung (1a-1f) is a contact act too: the claw-pull, the brush, the hand at the waist are hidden by a
        // table or a bar exactly as a bare act is. It has no finish family, so the caller names it "warm-up".
        "warm-up" => ["lap", "lower-body", "standing-grope"],
        _ => null,
    };

    /// <summary>
    /// D-239: the writer-facing room description - the cover, the vantages and the sightlines, in the room's own words.
    /// Printed in the PLACE block so the prose can stage the plausible version instead of inventing one. Returns an empty
    /// string for a place that authors no complete graph (the documentation absence: the old affordances alone speak).
    /// </summary>
    public static string Describe(LocationDefinition place)
    {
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
        foreach (var sightline in place.Sightlines)
        {
            if (rows >= 20)
            {
                break;
            }

            var from = VantageOf(place, sightline.From)?.Label ?? sightline.From;
            var to = Zone(place, sightline.To)?.Label ?? VantageOf(place, sightline.To)?.Label ?? sightline.To;
            text.Append("- ").Append(from).Append(" to ").Append(to).Append(": ").Append(sightline.State)
                .Append(" - ").Append(sightline.Reveals).AppendLine();
            rows++;
        }

        return text.ToString().TrimEnd();
    }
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
    string State,
    string Reveals);
