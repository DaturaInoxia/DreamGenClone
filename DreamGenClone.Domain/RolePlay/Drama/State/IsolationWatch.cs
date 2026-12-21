using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// One committed beat's principal presence: every principal agent id mapped to the place it stood in after the beat, or
/// <c>null</c> when it was off stage. Only principals are carried; the background cast never makes the stage.
/// </summary>
public sealed record BeatPresence(IReadOnlyDictionary<string, string?> Locations);

/// <summary>One principal that has been present but alone for more consecutive beats than the threshold allows.</summary>
/// <param name="AtLeast">
/// True when the streak reached the oldest beat the guard was given, so the real streak may be longer (the guard reads a
/// bounded window of committed beats, never the whole journal).
/// </param>
public sealed record IsolatedPrincipal(
    string AgentId,
    string DisplayName,
    string LocationId,
    int ConsecutiveBeats,
    bool AtLeast);

/// <summary>
/// ARCHITECTURE-V2 section 16.1 rule 7 (proposed, 2026-11-18): the "present but isolated" diagnostic. It is the sibling of
/// <see cref="CastPresence"/>, which only notices a principal who is OFF stage entirely.
/// <para>
/// Session <c>3d22aa48-7547-45a9-8260-8ee5f7d883b3</c> is the shape this exists for: Ken stood in the hallway at every
/// snapshot from step 2 to step 12 while Becky and Dean moved living-room -> kitchen -> living-room together. He was on
/// stage, so the off-stage guard said nothing; every selected beat bound the wife and the other man (or the background
/// cast), and no husband storylet was eligible because every one of them needed the pair in one room. The party went on
/// around a principal who had been left in the hall.
/// </para>
/// <para>
/// This is a DIAGNOSTIC, not a director input. It reads committed states and emits a warning; it never feeds selection,
/// salience, or completion, and it is not a progress counter the story advances by. The consecutive-beat count exists to
/// keep the warning quiet for the ordinary staging case (a character steps out for one beat, or crosses the house) and to
/// speak only when the absence has become structural.
/// </para>
/// <para>
/// The threshold is <see cref="DefaultThresholdBeats"/>: a warning fires when a principal has been isolated for MORE than
/// that many consecutive committed beats (so the fourth beat is the first that can warn). Three is chosen against the
/// tempo the pack runs at: <c>tempo.steady</c> beats are 10-25 story minutes, so three consecutive beats is already 30-75
/// minutes of story time with that principal in no scene at all. One beat alone is staging, two can be a slow errand, and
/// three is the point where a principal the story is about has stopped being in it.
/// </para>
/// <para>Pure: no I/O, no clock, no randomness.</para>
/// </summary>
public static class IsolationWatch
{
    /// <summary>Warn when a principal has been present-but-alone for MORE than this many consecutive beats.</summary>
    public const int DefaultThresholdBeats = 3;

    /// <summary>
    /// The longest streak the guard reports exactly. It reads at most this many committed beats so a long session never
    /// turns the diagnostic into a full journal replay; a longer streak is reported as "at least" this many.
    /// </summary>
    public const int DefaultWindowBeats = 12;

    /// <summary>
    /// The principal presence of one committed state, in cast order. A principal missing from the state is recorded as
    /// off stage (the committed state cannot stage what it does not hold), which is exactly how
    /// <see cref="CastPresence"/> reads a missing agent.
    /// </summary>
    public static BeatPresence Capture(DramaState state, IReadOnlyList<CastMember> cast)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(cast);

        var locations = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var member in cast)
        {
            if (!member.Principal)
            {
                continue;
            }

            if (state.Agents.TryGetValue(member.AgentId, out var agent))
            {
                locations[member.AgentId] = agent.LocationId;
                continue;
            }

            locations[member.AgentId] = null;
        }

        return new BeatPresence(locations);
    }

    /// <summary>
    /// The principals that have been present but alone among the principal cast for more than
    /// <paramref name="threshold"/> consecutive beats, in cast order. <paramref name="beats"/> is oldest first and its
    /// LAST entry is the beat just committed; an empty list (or one whose newest beat isolates nobody) returns no alert.
    /// </summary>
    public static IReadOnlyList<IsolatedPrincipal> Alerts(
        IReadOnlyList<BeatPresence> beats,
        IReadOnlyList<CastMember> cast,
        int threshold = DefaultThresholdBeats)
    {
        ArgumentNullException.ThrowIfNull(beats);
        ArgumentNullException.ThrowIfNull(cast);
        ArgumentOutOfRangeException.ThrowIfNegative(threshold);

        if (beats.Count == 0)
        {
            return [];
        }

        var newest = beats[^1];
        var alerts = new List<IsolatedPrincipal>();
        foreach (var member in cast)
        {
            if (!member.Principal)
            {
                continue;
            }

            if (!newest.Locations.TryGetValue(member.AgentId, out var location) || location is null)
            {
                continue;
            }

            if (!IsAlone(newest, member.AgentId, location))
            {
                continue;
            }

            var consecutive = 1;
            for (var index = beats.Count - 2; index >= 0; index--)
            {
                if (!IsIsolated(beats[index], member.AgentId))
                {
                    break;
                }

                consecutive++;
            }

            if (consecutive <= threshold)
            {
                continue;
            }

            alerts.Add(new IsolatedPrincipal(
                member.AgentId,
                member.DisplayName,
                location,
                consecutive,
                consecutive == beats.Count));
        }

        return alerts;
    }

    /// <summary>
    /// True when the agent is on stage in this beat and no OTHER principal shares its place. A background character in
    /// the same room does not rescue the principal: the guard is about the scenario's own cast, the same cast
    /// <see cref="CastPresence"/> guards.
    /// </summary>
    public static bool IsIsolated(BeatPresence beat, string agentId)
    {
        ArgumentNullException.ThrowIfNull(beat);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!beat.Locations.TryGetValue(agentId, out var location) || location is null)
        {
            return false;
        }

        return IsAlone(beat, agentId, location);
    }

    private static bool IsAlone(BeatPresence beat, string agentId, string locationId)
    {
        foreach (var pair in beat.Locations)
        {
            if (string.Equals(pair.Key, agentId, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(pair.Value, locationId, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
