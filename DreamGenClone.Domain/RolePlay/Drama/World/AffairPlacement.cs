using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// Who the place belongs to (the escalation's 2026-11-21 location-ownership payload, <c>LocationDefinition.OwnerRole</c>).
/// <para>
/// Privacy alone cannot answer "whose room is this?": the guest room (75) and the den (80) are both private enough to
/// host an encounter, but one is the marriage bed and the other is the other man's own room. The owner is the authored
/// fact that makes the relocation rank the places for THIS affair instead of for privacy alone.
/// </para>
/// </summary>
public enum PlaceOwner
{
    /// <summary>
    /// No authored owner: an in-memory fixture or a legacy place that predates the field. It ranks by privacy only and is
    /// never a marital room (the loaded pack REQUIRES an owner, so this is a test/legacy shape, not a shipped one).
    /// </summary>
    Unknown,

    /// <summary>Nobody's room: a trail shelter, a shed, a bunkie. A neutral private place.</summary>
    None,

    /// <summary>A communal room of the house or venue: the living room, a bathroom, the hot tub, the garden.</summary>
    Shared,

    /// <summary>The other man's own room (his den / overnight room, his trailer).</summary>
    Other,

    /// <summary>The married couple's room: the guest room they are staying in, the marital trailer.</summary>
    HusbandWife,
}

/// <summary>
/// The state the affair's place ranking reads. It is not a new willingness model: it answers "would a wife take her
/// lover here, tonight?" — whose room it is, where her husband is, whether he is part of this beat, and how far gone
/// she is. Every field is a reading of committed state, supplied by the caller.
/// </summary>
public sealed record AffairContext(
    bool HasHusband = false,
    string? HusbandLocationId = null,
    bool HusbandIsParticipant = false,
    OpportunityBand? Window = null,
    TrafficBand? Traffic = null,
    decimal WifeArousal = 0m,
    decimal WifeThrill = 0m,
    decimal WifeDominance = 0m,
    decimal WifeBoundaryFirmness = 100m)
{
    /// <summary>No husband information (fixtures, a scenario with no husband, an editor preview): the owner still ranks.</summary>
    public static readonly AffairContext None = new();

    /// <summary>
    /// The operator's "escalated enough to be reckless" arm: high arousal and thrill, and either high dominance or a
    /// lowered boundary. It is the state in which taking her lover to the marriage bed is a CHOICE, not an accident, so
    /// the marital room may outrank the den — and it carries the door/risk clause, because he is still in the house.
    /// </summary>
    public bool WifeReckless
        => WifeArousal >= 70m
            && WifeThrill >= 65m
            && (WifeDominance >= 65m || WifeBoundaryFirmness <= 30m);

    /// <summary>
    /// The night has emptied the house: a long/open window and nobody about. This is the operator's condition (c); it is
    /// applied to a marital room only when the husband is NOT one door away (see <see cref="AffairPlacement"/>), because
    /// the measured night that chose the guest room was exactly a long window with the husband in the hall.
    /// </summary>
    public bool HouseIsQuiet
        => Window is OpportunityBand.Long or OpportunityBand.Open && Traffic is TrafficBand.None;
}

/// <summary>One candidate place's suitability, with the reasons the operator can audit.</summary>
public sealed record PlaceSuitability(
    string LocationId,
    PlaceOwner Owner,
    int Score,
    bool MaritalRisk,
    IReadOnlyList<string> Reasons);

/// <summary>What the private-relocation policy decided: whether it moves, where, and why.</summary>
public sealed record AffairDestination(
    string LocationId,
    int Score,
    bool Relocates,
    bool MaritalRisk,
    IReadOnlyList<string> Reasons);

/// <summary>
/// The suitability model the escalation's private relocation ranks places by (2026-11-21, the guest-room defect).
/// <para>
/// <b>Why privacy alone was wrong.</b> The measured default night relocated the affair into the guest room — the room
/// the wife and her husband were staying in — although the scenario authors the Den ("Dean's overnight room", 80) and
/// three private bunkies (85). Privacy says a private room is a private room; the operator says "this is the last place
/// a wife would go". The place's authored <see cref="PlaceOwner"/> and the husband's distance are what distinguish the
/// marriage bed from the other man's own room.
/// </para>
/// <para>
/// <b>The ranking</b> (higher is better; the score is an auditable rank, not a probability):
/// <code>
/// score = privacy
///   owner other        : +18   his own room is where the affair belongs
///   owner none         : +10   a neutral private place (a bunkie, a shelter, a shed)
///   owner shared       :   0   the garden, the hot tub, a bathroom
///   owner husband-wife : the deliberate cases below, else -25
///
/// husband-wife, the husband is an invited participant of THIS beat : +28
/// husband-wife, the husband is away / off stage                    : +25
/// husband-wife, he is elsewhere and the house is quiet (long/open, traffic none) : +25
/// husband-wife, he is nearby and she is reckless (AffairContext.WifeReckless)   : +28
/// husband-wife, he is nearby and she is calm                        : -25
/// </code>
/// A "nearby" husband is at the candidate or at a place one declared step from it: he could be in the room at any
/// moment. "Elsewhere" is in the scenario but not next door. The deliberate bonuses can take the marital room above the
/// den (75+28=103 &gt; 80+18=98), which is the operator's "a wife taking her lover to the marriage bed is a stronger
/// story when it is deliberate". The calm-nearby penalty (75-25=50) puts it below the engine's private band edge (67),
/// so the pair are walked out of it, while every other private place above it is unaffected.
/// </para>
/// <para>
/// <b>Not a prohibition.</b> The marital room is never excluded: when no better place exists it is still a candidate,
/// and the reckless case chooses it with the door/risk clause. What it cannot be is the destination a quick
/// opportunistic relocation drifts into while her husband is one door away.
/// </para>
/// </summary>
public static class AffairPlacement
{
    /// <summary>His own room is where the affair belongs.</summary>
    public const int OtherOwnerBonus = 18;

    /// <summary>A neutral private place outranks a communal one.</summary>
    public const int NeutralOwnerBonus = 10;

    /// <summary>The marriage bed, deliberately chosen with her husband an invited participant.</summary>
    public const int ParticipantBonus = 28;

    /// <summary>The marriage bed, deliberately chosen because her husband is away.</summary>
    public const int AbsentHusbandBonus = 25;

    /// <summary>The marriage bed, deliberately chosen because the house is quiet and the window is long.</summary>
    public const int QuietHouseBonus = 25;

    /// <summary>The marriage bed, chosen by a wife escalated enough to be reckless while he is in the house.</summary>
    public const int RecklessBonus = 28;

    /// <summary>The marriage bed with her husband one door away and no story that makes it deliberate.</summary>
    public const int NearbyHusbandPenalty = -25;

    /// <summary>Scores at or above this keep a <c>private-if-needed</c> beat where it is (the engine's private edge).</summary>
    public const int SuitableEnoughScore = 67;

    /// <summary>The suitability of one place in one state, with every reason that moved the score.</summary>
    public static PlaceSuitability Score(
        LocationDefinition place,
        AffairContext context,
        LocationMap locations)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(locations);

        var owner = string.IsNullOrWhiteSpace(place.OwnerRole) ? PlaceOwner.Unknown : ParseOwner(place);
        var score = (int)place.Privacy;
        var reasons = new List<string>(4)
        {
            $"privacy {place.Privacy} ({place.Id})",
        };

        switch (owner)
        {
            case PlaceOwner.Unknown:
                reasons.Add("no owner authored (a fixture or legacy place): privacy only (0)");
                break;

            case PlaceOwner.Other:
                score += OtherOwnerBonus;
                reasons.Add("his own room (+18)");
                break;

            case PlaceOwner.None:
                score += NeutralOwnerBonus;
                reasons.Add("a neutral private place (+10)");
                break;

            case PlaceOwner.Shared:
                reasons.Add("a shared place (0)");
                break;

            case PlaceOwner.HusbandWife:
                ScoreMarital(place, context, locations, reasons, ref score);
                break;

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Location '{place.Id}' has ownerRole '{place.OwnerRole}', which no suitability rule describes.");
        }

        var maritalRisk = owner == PlaceOwner.HusbandWife
            && !context.HusbandIsParticipant
            && PresenceFor(place, context, locations) is HusbandPresence.Nearby or HusbandPresence.CoPresent;
        if (maritalRisk)
        {
            reasons.Add("the door is the only thing between her and her husband");
        }

        return new PlaceSuitability(place.Id, owner, score, maritalRisk, reasons);
    }

    /// <summary>Where the husband is relative to this candidate: at it, next door, elsewhere, away, or unknown.</summary>
    public static HusbandPresence PresenceFor(
        LocationDefinition place,
        AffairContext context,
        LocationMap locations)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(locations);

        if (!context.HasHusband)
        {
            return HusbandPresence.Unknown;
        }

        if (string.IsNullOrWhiteSpace(context.HusbandLocationId))
        {
            return HusbandPresence.Absent;
        }

        if (string.Equals(context.HusbandLocationId, place.Id, StringComparison.Ordinal))
        {
            return HusbandPresence.CoPresent;
        }

        if (locations.Adjacent(place.Id, "the affair's suitability").Contains(context.HusbandLocationId, StringComparer.Ordinal)
            || locations.Adjacent(context.HusbandLocationId, "the affair's suitability").Contains(place.Id, StringComparer.Ordinal))
        {
            return HusbandPresence.Nearby;
        }

        return HusbandPresence.Elsewhere;
    }

    /// <summary>
    /// The private-relocation destination: stay when the starting place already scores at least
    /// <see cref="SuitableEnoughScore"/>, otherwise the highest-scoring declared place, with the shortest walk and then
    /// the ordinal id breaking a tie. A place that scores no better than where the beat already is does not move it.
    /// </summary>
    public static AffairDestination Choose(
        LocationMap locations,
        string? fromLocationId,
        AffairContext context,
        string contextDescription)
    {
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentException.ThrowIfNullOrWhiteSpace(contextDescription);

        var current = locations.TryScore(fromLocationId, context);
        if (current is not null && current.Score >= SuitableEnoughScore)
        {
            return new AffairDestination(current.LocationId, current.Score, false, current.MaritalRisk, current.Reasons);
        }

        LocationDefinition? best = null;
        PlaceSuitability? bestScore = null;
        var bestDistance = int.MaxValue;
        foreach (var place in locations.Locations)
        {
            var score = Score(place, context, locations);
            var distance = locations.DistanceFrom(fromLocationId, place.Id);
            if (best is null
                || score.Score > bestScore!.Score
                || (score.Score == bestScore!.Score && distance < bestDistance))
            {
                best = place;
                bestScore = score;
                bestDistance = distance;
            }
        }

        if (best is null || bestScore is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The scenario's setup declares no locations, so {contextDescription} cannot resolve a private place "
                + "for its beat.");
        }

        if (current is null)
        {
            // The beat starts at a place the scenario does not declare: the best declared place is the destination.
            return new AffairDestination(best.Id, bestScore.Score, true, bestScore.MaritalRisk, bestScore.Reasons);
        }

        var relocates = !string.Equals(best.Id, fromLocationId, StringComparison.Ordinal)
            && bestScore.Score > current.Score;
        if (!relocates)
        {
            return new AffairDestination(current.LocationId, current.Score, false, current.MaritalRisk, current.Reasons);
        }

        return new AffairDestination(best.Id, bestScore.Score, true, bestScore.MaritalRisk, bestScore.Reasons);
    }

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the destination of a <c>private-room</c> relocation — the highest
    /// scoring declared place that is a ROOM (its authored owner is not <c>shared</c>), ALWAYS relocating, because the
    /// beat that declares it is the decision to go somewhere private together. It is <see cref="Choose"/> without the
    /// "the place we are in is already private enough" stay: a garden scores 90 by privacy and would keep the pair
    /// outside, and the den (the other man's own room, +18) is the destination this policy exists to name.
    /// </summary>
    public static AffairDestination ChooseRoom(
        LocationMap locations,
        string? fromLocationId,
        AffairContext context,
        string contextDescription)
    {
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentException.ThrowIfNullOrWhiteSpace(contextDescription);

        LocationDefinition? best = null;
        PlaceSuitability? bestScore = null;
        var bestDistance = int.MaxValue;
        foreach (var place in locations.Locations)
        {
            var score = Score(place, context, locations);
            if (score.Owner == PlaceOwner.Shared)
            {
                // A shared place is not a room: the garden, the hot tub, a bathroom. The commitment this policy carries
                // is entering a room together, so a communal place can never be its destination.
                continue;
            }

            var distance = locations.DistanceFrom(fromLocationId, place.Id);
            if (best is null
                || score.Score > bestScore!.Score
                || (score.Score == bestScore!.Score && distance < bestDistance))
            {
                best = place;
                bestScore = score;
                bestDistance = distance;
            }
        }

        if (best is null || bestScore is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The scenario's setup declares no private room (every place is shared), so {contextDescription} cannot "
                + "resolve a room for its beat.");
        }

        return new AffairDestination(best.Id, bestScore.Score, true, bestScore.MaritalRisk, bestScore.Reasons);
    }

    /// <summary>The authored owner of a place; an absent or unknown value is a configuration failure by name.</summary>
    public static PlaceOwner ParseOwner(LocationDefinition place)
    {
        ArgumentNullException.ThrowIfNull(place);
        if (TryParseOwner(place.OwnerRole, out var owner))
        {
            return owner;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Location '{place.Id}' field 'ownerRole': '{(place.OwnerRole is null ? "(absent)" : place.OwnerRole)}' is "
            + "not one of the authored owners (husband-wife, other, shared, none). The catalog rejects this at load; "
            + "the relocation never guesses whose room a place is.");
    }

    /// <summary>The authored owner spelling (<c>husband-wife</c> / <c>other</c> / <c>shared</c> / <c>none</c>).</summary>
    public static bool TryParseOwner(string? value, out PlaceOwner owner)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "husband-wife":
                owner = PlaceOwner.HusbandWife;
                return true;
            case "other":
                owner = PlaceOwner.Other;
                return true;
            case "shared":
                owner = PlaceOwner.Shared;
                return true;
            case "none":
                owner = PlaceOwner.None;
                return true;
            default:
                owner = PlaceOwner.None;
                return false;
        }
    }

    /// <summary>The authored spelling of an owner, for payloads and diagnostics.</summary>
    public static string Name(PlaceOwner owner) => owner switch
    {
        PlaceOwner.HusbandWife => "husband-wife",
        PlaceOwner.Other => "other",
        PlaceOwner.Shared => "shared",
        PlaceOwner.Unknown => "unknown",
        _ => "none",
    };

    /// <summary>
    /// The ambient half of the context: the cast's husband and wife, her reckless-state readings, and the world's window
    /// and traffic. It is computed once per step (selection evaluation, the orchestrator's refusal re-resolution and the
    /// contract) so every reader scores the same places the same way; the per-candidate half is just
    /// <see cref="ForBeat"/>.
    /// </summary>
    public static AffairContext Ambient(
        IReadOnlyCollection<AgentRuntime> agents,
        OpportunityBand? window,
        TrafficBand? traffic)
    {
        ArgumentNullException.ThrowIfNull(agents);

        AgentRuntime? wife = null;
        AgentRuntime? husband = null;
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                wife = agent;
            }
            else if (string.Equals(agent.Role, "husband", StringComparison.Ordinal))
            {
                husband = agent;
            }
        }

        return new AffairContext(
            HasHusband: husband is not null,
            HusbandLocationId: husband?.LocationId,
            HusbandIsParticipant: false,
            Window: window,
            Traffic: traffic,
            WifeArousal: Dimension(wife, "affect.arousal"),
            WifeThrill: Dimension(wife, "affect.thrill"),
            WifeDominance: Dimension(wife, "disposition.dominance"),
            WifeBoundaryFirmness: Dimension(wife, "disposition.boundaryFirmness"));
    }

    /// <summary>
    /// The beat's half: a beat that binds the husband role stages him as an invited participant, which is the operator's
    /// threesome case and makes the marital room a deliberate destination.
    /// </summary>
    public static AffairContext ForBeat(
        AffairContext ambient,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(ambient);
        ArgumentNullException.ThrowIfNull(bindings);
        return ambient with { HusbandIsParticipant = bindings.ContainsKey("husband") };
    }

    private static decimal Dimension(AgentRuntime? agent, string dimension)
    {
        if (agent is null)
        {
            return 0m;
        }

        if (agent.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        return 0m;
    }

    private static void ScoreMarital(
        LocationDefinition place,
        AffairContext context,
        LocationMap locations,
        List<string> reasons,
        ref int score)
    {
        if (context.HusbandIsParticipant)
        {
            score += ParticipantBonus;
            reasons.Add("deliberate: her husband is an invited participant (+28)");
            return;
        }

        switch (PresenceFor(place, context, locations))
        {
            case HusbandPresence.Absent:
                score += AbsentHusbandBonus;
                reasons.Add("deliberate: her husband is away (+25)");
                return;

            case HusbandPresence.Unknown:
                reasons.Add("no husband in the cast, so ownership does not rank it (0)");
                return;

            case HusbandPresence.Elsewhere:
                if (context.HouseIsQuiet)
                {
                    score += QuietHouseBonus;
                    reasons.Add("deliberate: the house is quiet and the window is long (+25)");
                }
                else
                {
                    score += NearbyHusbandPenalty;
                    reasons.Add("he is in the house (-25)");
                }

                return;

            case HusbandPresence.Nearby:
            case HusbandPresence.CoPresent:
                if (context.WifeReckless)
                {
                    score += RecklessBonus;
                    reasons.Add("deliberate: she is reckless enough to choose it with him in the house (+28)");
                }
                else
                {
                    score += NearbyHusbandPenalty;
                    reasons.Add("the room she shares with her husband, and he is one door away (-25)");
                }

                return;

            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Location '{place.Id}' field 'ownerRole': the husband presence is not described.");
        }
    }
}

/// <summary>Where the husband is relative to a candidate destination, for the affair's suitability.</summary>
public enum HusbandPresence
{
    /// <summary>The cast has no husband role, or its location is unknown: ownership cannot be judged.</summary>
    Unknown,

    /// <summary>Off stage (or otherwise not in the scenario's places): he is away, and the house is hers.</summary>
    Absent,

    /// <summary>In the scenario, but not next door to the candidate: he could walk back, but not in a moment.</summary>
    Elsewhere,

    /// <summary>At the candidate, or at a place one declared step from it: he could be in the room at any moment.</summary>
    Nearby,

    /// <summary>At the candidate itself.</summary>
    CoPresent,
}
