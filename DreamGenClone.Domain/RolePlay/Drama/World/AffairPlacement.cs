using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// Who the place belongs to (the escalation's 2026-11-21 location-ownership payload, <c>LocationDefinition.OwnerRole</c>).
/// <para>
/// Privacy alone cannot answer "whose room is this?": the guest room (75) and the den (80) are both private enough to
/// host an encounter, but one is the marriage bed and the other is a communal room of the house. The owner is the
/// authored fact that makes the relocation rank the places for THIS affair instead of for privacy alone.
/// <para>
/// Ownership note (operator ruling, 2026-12-30): the den is authored <c>shared</c> — it is no longer the other man's
/// room; the other man's room at the party is guest-room-two (across the landing from the couple's).
/// </para>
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
/// lover here, tonight?" â€” whose room it is, where her husband is, whether he is part of this beat, and how far gone
/// she is. Every field is a reading of committed state, supplied by the caller.
/// </summary>
public sealed record AffairContext(
    bool HasHusband = false,
    string? HusbandLocationId = null,
    bool HusbandIsParticipant = false,
    /// <summary>
    /// D-379 S2b (2026-12-15): the husband is PERCEIVED — nobody has him hidden under an in-force concealment. It is
    /// D-317's <see cref="ConcealmentState"/> read, computed once by <see cref="AffairPlacement.Ambient"/> from the
    /// committed facts and carried here, so a concealed husband is never an occupant of the room he hides in: the pair
    /// believe they are alone, and the route's occupancy block must read their side. A context built without the
    /// concealment read (a fixture, <see cref="None"/>) carries true, which is exactly the derivation over an empty
    /// fact list — nobody is hidden — never a second default path.
    /// </summary>
    bool HusbandVisible = true,
    OpportunityBand? Window = null,
    TrafficBand? Traffic = null,
    decimal WifeArousal = 0m,
    decimal WifeThrill = 0m,
    decimal WifeBoundaryFirmness = 100m,
    /// <summary>
    /// D-263 (2026-12-08): the wife's appetite for being seen - the trait that makes a risky room exciting rather than
    /// dangerous. Part of the pair's risk tolerance, together with <see cref="WifeThrill"/> and a low boundary.
    /// </summary>
    decimal WifeExhibitionism = 0m,
    /// <summary>D-263: the other man's pursuit drive - his half of the pair's risk tolerance.</summary>
    decimal? OtherPursuit = null,
    /// <summary>D-263: the other man's assertiveness - the other half of his risk tolerance.</summary>
    decimal? OtherAssertiveness = null,
    /// <summary>
    /// D-263: the environment's discretion (relaxed/normal/critical). "Critical" (the party, the house full of people
    /// who will remember) multiplies the cost of an unexplained presence; "relaxed" discounts it. Null keeps 1.0.
    /// </summary>
    DiscretionLevel? Discretion = null,
    /// <summary>
    /// D-527 Phase 3: the persisted EngineSettings.placement multipliers (quiet/normal house). Required whenever
    /// <see cref="AffairPlacement.Score"/> runs; missing configuration fails <c>DRAMA-CFG-002</c>.
    /// </summary>
    PlacementSettings? Placement = null)
{
    /// <summary>No husband information (fixtures, a scenario with no husband, an editor preview): the owner still ranks.</summary>
    public static readonly AffairContext None = new();

    /// <summary>
    /// D-263: how much of the encounter risk the PAIR are willing to carry, 0..100. The wife's half is her exhibitionism,
    /// thrill and a lowered boundary; the other man's is his pursuit and assertiveness. At 100 the risk costs nothing
    /// (they will take the bunkie); at 0 they take the den. It is the average of the two, and the wife's half alone when
    /// no other man is cast.
    /// </summary>
    public decimal RiskTolerance
    {
        get
        {
            var wife = (
                RequireRiskDimension(WifeExhibitionism, nameof(WifeExhibitionism))
                + RequireRiskDimension(WifeThrill, nameof(WifeThrill))
                + (100m - RequireRiskDimension(WifeBoundaryFirmness, nameof(WifeBoundaryFirmness)))) / 3m;

            if (OtherPursuit is null && OtherAssertiveness is null)
            {
                return wife;
            }

            if (OtherPursuit is null || OtherAssertiveness is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    "AffairContext requires both OtherPursuit and OtherAssertiveness when an other man is present.");
            }

            var other = (
                RequireRiskDimension(OtherPursuit.Value, nameof(OtherPursuit))
                + RequireRiskDimension(OtherAssertiveness.Value, nameof(OtherAssertiveness))) / 2m;
            return (wife + other) / 2m;
        }
    }

    private static decimal RequireRiskDimension(decimal value, string dimension)
        => value is >= 0m and <= 100m
            ? value
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"AffairContext dimension '{dimension}' has value {value}; expected a value from 0 through 100.");

    /// <summary>
    /// The night has emptied the house: a long/open window and nobody about. D-263 reads it as a discount on the
    /// encounter risk (the crowd that could see them go in is gone); it is no longer a marital-room bonus, because the
    /// risk model now says the cost directly.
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
/// The suitability model the escalation's private relocation ranks places by (2026-11-21; re-founded on the encounter
/// risk by D-263, 2026-12-08).
/// <para>
/// <b>Why privacy alone was wrong.</b> The measured default night relocated the affair into the guest room â€” the room the
/// wife and her husband were staying in â€” although the scenario authors the Den and three private bunkies. Privacy says a
/// private room is a private room. The missing fact is not whose room it is, but <b>how bad it is to be found there</b>.
/// </para>
/// <para>
/// <b>The ranking</b> (higher is better; the score is an auditable rank, not a probability):
/// <code>
/// score = privacy - effectiveRisk
/// effectiveRisk = place.encounterRisk
///               x husband factor    (participant 0.15, co-present 1.25, nearby 1.15, elsewhere 0.9, absent 0.5,
///                                    no husband 0.8)
///               x traffic           (none 0.9, low 1.0, high 1.15)
///               x discretion        (relaxed 0.9, normal 1.0, critical 1.15)
///               x quiet house       (0.8 when the night has emptied the house)
///               x (1 - pair risk tolerance / 100)
/// </code>
/// The pair's <see cref="AffairContext.RiskTolerance"/> is her exhibitionism, thrill and lowered boundary averaged with
/// his pursuit and assertiveness. A cautious pair takes the den (80 - ~20 = ~60); a pair who want the risk takes the
/// bunkie (90 - a discounted ~85). The old owner bonus (+18 his room, +10 neutral) is gone: it was a proxy for this one
/// fact, and the risk says it directly and per place.
/// </para>
/// <para>
/// <b>Not a prohibition.</b> The marriage bed is never excluded: when the husband is an invited participant its risk
/// collapses and it can outrank the den; what it cannot be is the destination a quick opportunistic relocation drifts
/// into while he is one door away. The marital-risk flag still travels with the score for the contract's door clause.
/// </para>
/// </summary>
public static class AffairPlacement
{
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
        if (place.EncounterRisk is not decimal authoredRisk)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Place '{place.Id}' is missing required EncounterRisk.");
        }

        if (context.Placement is not { } placement)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"AffairPlacement: EngineSettings.placement is required to score place '{place.Id}'; "
                + "quiet/normal house multipliers have no code defaults.");
        }

        var reasons = new List<string>(5)
        {
            $"privacy {place.Privacy} ({place.Id})",
        };

        // D-263 (2026-12-08): the ranking is privacy MINUS the cost of being caught. The old owner bonuses were a proxy
        // for this one fact (the operator's own note: they existed to stop the pair going to the spare room); the risk
        // now says it directly, per place, and the pair's tolerance and the husband/environment context scale it.
        var effectiveRisk = EffectiveRisk(place, authoredRisk, context, placement, locations, reasons);
        var score = (int)Math.Round(place.Privacy - effectiveRisk, MidpointRounding.AwayFromZero);
        reasons.Add($"score {score}: privacy {place.Privacy} - effective risk {effectiveRisk:0.#}");

        var maritalRisk = owner == PlaceOwner.HusbandWife
            && !context.HusbandIsParticipant
            && PresenceFor(place, context, locations) is HusbandPresence.Nearby or HusbandPresence.CoPresent;
        if (maritalRisk)
        {
            reasons.Add("the door is the only thing between her and her husband");
        }

        return new PlaceSuitability(place.Id, owner, score, maritalRisk, reasons);
    }

    /// <summary>
    /// D-263: the authored encounter risk after the state scales it. The husband's distance is the biggest factor (he is
    /// the one who must not find out), the environment's traffic and discretion are the crowd's, a quiet house lowers
    /// it, and the pair's <see cref="AffairContext.RiskTolerance"/> discounts it (a wife who wants to be seen and a man
    /// who chases do not feel the same risk a cautious pair does). Every factor is written into the reasons, so the
    /// journal shows exactly why a room was or was not chosen.
    /// </summary>
    private static decimal EffectiveRisk(
        LocationDefinition place,
        decimal authored,
        AffairContext context,
        PlacementSettings placement,
        LocationMap locations,
        List<string> reasons)
    {
        reasons.Add(
            $"risk {authored:0.#} ({place.Id}): "
            + (string.IsNullOrWhiteSpace(place.RiskNote) ? "no reason authored" : place.RiskNote));

        var husband = context.HusbandIsParticipant
            ? 0.15m
            : PresenceFor(place, context, locations) switch
            {
                HusbandPresence.CoPresent => 1.25m,
                HusbandPresence.Nearby => 1.15m,
                HusbandPresence.Elsewhere => 0.9m,
                HusbandPresence.Absent => 0.5m,
                _ => 0.8m,
            };
        // D-379 S2b: a co-located husband the pair cannot see keeps his proximity priced at the co-present factor —
        // he IS in the place, and the risk model must not silently treat him as absent — while the occupancy block
        // lifts (the pair believe they are alone). The reason names that treatment so the journal says exactly how a
        // hidden husband moved a score.
        if (!context.HusbandVisible
            && context.HasHusband
            && PresenceFor(place, context, locations) == HusbandPresence.CoPresent)
        {
            reasons.Add(
                "husband hidden in the room (concealed): not an occupant for the pair's alone-decision, "
                + "proximity priced at the co-present factor");
        }

        var traffic = context.Traffic switch
        {
            TrafficBand.None => 0.9m,
            TrafficBand.High => 1.15m,
            _ => 1m,
        };
        var discretion = context.Discretion switch
        {
            DiscretionLevel.Relaxed => 0.9m,
            DiscretionLevel.Critical => 1.15m,
            _ => 1m,
        };
        var quiet = context.HouseIsQuiet ? placement.QuietHouseMultiplier : placement.NormalHouseMultiplier;
        var tolerance = context.RiskTolerance / 100m;
        var effective = authored * husband * traffic * discretion * quiet * (1m - tolerance);
        reasons.Add(
            $"risk {authored:0.#} x husband {husband:0.##} x traffic {traffic:0.##} x discretion {discretion:0.##} "
            + $"x quiet {quiet:0.##} x (1 - tolerance {context.RiskTolerance:0}%) = {effective:0.#}");
        return effective;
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
    /// D-179 (2026-12-03, session <c>c8bc01b4</c> step 18): true when her husband is standing in this place, is not part
    /// of this beat, and is PERCEIVED — D-379 S2b (2026-12-15) adds the visibility half of D-317's reading: a husband
    /// hidden under an in-force concealment is not an occupant. The conceal frame's own clause says he is somewhere
    /// else, and the pair believe they are alone — so a room he hides in can host the pair's beat and can be a route
    /// destination. A hidden husband's proximity is still priced (<see cref="EffectiveRisk"/>), never silently absent.
    /// The place is skipped by <see cref="Choose"/> and <see cref="ChooseRoom"/> while he is visible; when no
    /// unoccupied place remains the relocation answers "nowhere" and the beat is ineligible, never shadow-placed in
    /// his room.
    /// </summary>
    public static bool OccupiedByHusband(LocationDefinition place, AffairContext context, LocationMap locations)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(locations);

        return context.HasHusband
            && context.HusbandVisible
            && !context.HusbandIsParticipant
            && PresenceFor(place, context, locations) == HusbandPresence.CoPresent;
    }

    /// <summary>
    /// The private-relocation destination: stay when the starting place already scores at least
    /// <see cref="SuitableEnoughScore"/>, otherwise the highest-scoring declared place, with the shortest walk and then
    /// the ordinal id breaking a tie. A place that scores no better than where the beat already is does not move it.
    /// A place her husband is standing in is never a destination (<see cref="OccupiedByHusband"/>); when every private
    /// place is his, the answer is <c>null</c> (nowhere) and the caller refuses the beat by name.
    /// </summary>
    public static AffairDestination? Choose(
        LocationMap locations,
        string? fromLocationId,
        AffairContext context,
        string contextDescription)
    {
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentException.ThrowIfNullOrWhiteSpace(contextDescription);

        if (locations.Locations.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"The scenario's setup declares no locations, so {contextDescription} cannot resolve a private place "
                + "for its beat.");
        }

        var current = locations.TryScore(fromLocationId, context);
        var currentIsOccupied = current is not null
            && OccupiedByHusband(locations.Require(current.LocationId, contextDescription), context, locations);
        if (current is not null
            && !currentIsOccupied
            && current.Score >= SuitableEnoughScore)
        {
            return new AffairDestination(current.LocationId, current.Score, false, current.MaritalRisk, current.Reasons);
        }

        LocationDefinition? best = null;
        PlaceSuitability? bestScore = null;
        var bestDistance = int.MaxValue;
        foreach (var place in locations.Locations)
        {
            if (OccupiedByHusband(place, context, locations))
            {
                continue;
            }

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
            // Every declared private place holds her husband and he is not part of this beat: there is nowhere to stage
            // it. Null is "nowhere", which the placement reads as ineligible; it never falls back to his room.
            return null;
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
            if (currentIsOccupied)
            {
                // They are already in his room and nothing free beats it: there is nowhere private to go, so the answer
                // is nowhere rather than the room he is standing in (D-179).
                return null;
            }

            return new AffairDestination(current.LocationId, current.Score, false, current.MaritalRisk, current.Reasons);
        }

        return new AffairDestination(best.Id, bestScore.Score, true, bestScore.MaritalRisk, bestScore.Reasons);
    }

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the destination of a <c>private-room</c> relocation â€” the highest
    /// scoring declared place that is a ROOM (its authored owner is not <c>shared</c>), ALWAYS relocating, because the
    /// beat that declares it is the decision to go somewhere private together. It is <see cref="Choose"/> without the
    /// "the place we are in is already private enough" stay: a garden scores 90 by privacy and would keep the pair
    /// outside, and the other man's own room (guest-room-two) or a bunkie is the destination this policy exists to
    /// name. The den is authored <c>shared</c> (operator ruling, 2026-12-30) and is never this policy's destination.
    /// </summary>
    public static AffairDestination? ChooseRoom(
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
        var sawRoom = false;
        foreach (var place in locations.Locations)
        {
            var score = Score(place, context, locations);
            if (score.Owner == PlaceOwner.Shared)
            {
                // A shared place is not a room: the garden, the hot tub, a bathroom. The commitment this policy carries
                // is entering a room together, so a communal place can never be its destination.
                continue;
            }

            sawRoom = true;
            if (OccupiedByHusband(place, context, locations))
            {
                // D-179: his room is not a private room while he is standing in it.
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
            if (!sawRoom)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"The scenario's setup declares no private room (every place is shared), so {contextDescription} cannot "
                    + "resolve a room for its beat.");
            }

            // Every private room holds her husband and he is not part of this beat: nowhere to go (D-179).
            return null;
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
    /// The ambient half of the context: the cast's wife, husband and first other man, the wife's and his risk-tolerance
    /// traits, and the world's window, traffic and discretion. It is computed once per step (selection evaluation, the
    /// orchestrator's refusal re-resolution and the contract) so every reader scores the same places the same way; the
    /// per-candidate half is just <see cref="ForBeat"/>.
    /// <para>
    /// D-379 S2b (2026-12-15): the husband's visibility is D-317's <see cref="ConcealmentState"/> read, computed here
    /// from the committed facts the caller passes, so route scoring and <see cref="OccupiedByHusband"/> share one
    /// visible-occupancy truth. A caller that passes none (a fixture, a preview) derives the empty-fact answer — nobody
    /// is hidden — which is the pre-S2b behaviour, never a second default.
    /// </para>
    /// </summary>
    public static AffairContext Ambient(
        IReadOnlyCollection<AgentRuntime> agents,
        OpportunityBand? window,
        TrafficBand? traffic,
        DiscretionLevel? discretion = null,
        ConcealmentState? concealment = null,
        PlacementSettings? placement = null)
    {
        ArgumentNullException.ThrowIfNull(agents);

        AgentRuntime? wife = null;
        AgentRuntime? husband = null;
        AgentRuntime? other = null;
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
            else if (other is null && DramaRoles.IsOtherMan(agent.Role))
            {
                other = agent;
            }
        }

        return new AffairContext(
            HasHusband: husband is not null,
            HusbandLocationId: husband?.LocationId,
            HusbandIsParticipant: false,
            // D-379 S2b: he is visible unless an in-force concealment hides him — the one D-317 read, shared by every
            // route consumer through this context.
            HusbandVisible: husband is null
                || (concealment is null || !concealment.IsConcealed(husband.AgentId)),
            Window: window,
            Traffic: traffic,
            WifeArousal: Dimension(wife, "affect.arousal"),
            WifeThrill: Dimension(wife, "affect.thrill"),
            WifeBoundaryFirmness: Dimension(wife, "disposition.boundaryFirmness"),
            // D-263: the pair's risk tolerance - her appetite for being seen, and his appetite for the chase.
            WifeExhibitionism: Dimension(wife, "disposition.exhibitionism"),
            OtherPursuit: other is null ? null : Dimension(other, "drive.pursuit"),
            OtherAssertiveness: other is null ? null : Dimension(other, "disposition.assertiveness"),
            Discretion: discretion,
            Placement: placement);
    }

    /// <summary>
    /// The beat's half: a beat that binds the husband role stages him as an invited participant, which is the operator's
    /// threesome case and makes the marital room a deliberate destination.
    /// </summary>
    public static AffairContext ForBeat(
        AffairContext ambient,
        IReadOnlyDictionary<string, string> bindings,
        PlacementSettings? placement = null)
    {
        ArgumentNullException.ThrowIfNull(ambient);
        ArgumentNullException.ThrowIfNull(bindings);
        var resolvedPlacement = placement is not null ? placement : ambient.Placement;
        return ambient with
        {
            HusbandIsParticipant = bindings.ContainsKey("husband"),
            Placement = resolvedPlacement,
        };
    }

    private static decimal Dimension(AgentRuntime? agent, string dimension)
    {
        if (agent is null)
        {
            return 0m;
        }

        return RequiredDimension.Read(agent.Dims, dimension, $"agent '{agent.AgentId}'");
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
