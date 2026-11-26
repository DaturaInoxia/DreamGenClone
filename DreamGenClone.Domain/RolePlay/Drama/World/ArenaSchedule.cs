using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.World;

/// <summary>
/// One live arena read at a beat: the authored activity, whether its expected roles are ACTUALLY there (a role that is
/// co-present, one whose beat brings it, or one the cast cannot fill at all), and its own draw. It is plan data — the
/// selector and the accept/report surfaces read the same record — never a second computation.
/// </summary>
public sealed record ArenaReading(
    string Id,
    string Label,
    string LocationId,
    int OpenMinute,
    int CloseMinute,
    IReadOnlyList<string> ExpectedRoles,
    IReadOnlyList<string> PresentRoles,
    IReadOnlyList<string> AbsentRoles,
    decimal Draw,
    bool Social)
{
    /// <summary>True when every expected role that names a cast role is present (or arriving with the beat).</summary>
    public bool CoPresent => AbsentRoles.Count == 0;

    /// <summary>The beat-transcript form: <c>drinks@living-room</c>, with a trailing <c>!</c> when a role is missing.</summary>
    public string ShortForm() => CoPresent ? Id + "@" + LocationId : Id + "@" + LocationId + "!";
}

/// <summary>
/// THE PARTY AS CONCURRENT ARENAS (2026-11-23, THEME-MODEL / TIME-AND-OCCASIONS-DESIGN). The engine reads the clock,
/// resolves which of the scenario's <see cref="ActivityArena"/>s are live, and exposes them to the chooser. Nothing here
/// ORDERS anything: several arenas are live at once, the clock only says what is available, and a night that skips the
/// buffet or never opens the tub is a legal night.
/// <para>
/// <b>The clock.</b> The session clock is elapsed story minutes (<c>world.clock.minute</c>); the activities are authored
/// in wall-clock minutes of the day the timeframe starts at. <see cref="MinuteOfDay"/> is the one conversion, and it is
/// the same <see cref="WorldAdvancer.InstantOf"/> the render's story time uses, so the schedule and the prose cannot
/// disagree about what time it is.
/// </para>
/// <para>
/// <b>The window.</b> <c>open &lt;= now &lt; close</c>; when <c>close &lt; open</c> the window wraps midnight
/// (21:30–00:30 is 1290 → 30). An equal pair is a load error, not "all day" (the private rooms are the places that are
/// always available, and they are not arenas).
/// </para>
/// <para>
/// <b>Why a bias and not a gate.</b> A beat is never refused because its arena is closed — the private rooms, the
/// hallway and the whole established content set must stay selectable at any minute. What a live arena with its people
/// in it does is make the beats staged THERE more likely: its draw scales the beat's existing interest term, exactly as
/// the scene cap and the thread bias already do, so the salience product keeps its five terms.
/// </para>
/// </summary>
public static class ArenaSchedule
{
    /// <summary>
    /// The share of the existing interest term an arena's <c>draw</c> can add at most: a beat in a live, populated arena
    /// of draw 1.0 keeps <c>1.5×</c> its authored interest. Half a point is enough to matter in a weighted draw over a
    /// pool of ten-odd candidates without letting the schedule outvote the story (the measured failure this addresses
    /// was that nothing was ever eligible at all, not that the pool was too flat).
    /// </summary>
    public const decimal ArenaBiasWeight = 0.5m;

    /// <summary>The tag that makes an arena a room the party is visibly in (see the <c>both-absent</c> rule).</summary>
    public const string SocialTag = "social";

    /// <summary>The background cast's role: what an arena's <c>guests</c> expectation resolves to.</summary>
    public const string GuestsRole = "guests";

    public const string BackgroundRole = "background";

    /// <summary>The wall-clock minute of the day a session clock minute falls on (the timeframe's own start).</summary>
    public static int MinuteOfDay(TimeframeProfile timeframe, int clockMinute)
    {
        ArgumentNullException.ThrowIfNull(timeframe);
        return WorldAdvancer.InstantOf(timeframe, new WorldClock(clockMinute)).MinuteOfDay;
    }

    /// <summary>True when the arena's window contains <paramref name="minuteOfDay"/>.</summary>
    public static bool IsLive(ActivityArena arena, int minuteOfDay)
    {
        ArgumentNullException.ThrowIfNull(arena);
        var now = Normalize(minuteOfDay);
        var open = Normalize(arena.OpenMinute);
        var close = Normalize(arena.CloseMinute);
        if (open == close)
        {
            // Rejected at load; a value that slips through (a fixture) is never live rather than always live, because
            // "always live" is what the private rooms are and they are deliberately not arenas.
            return false;
        }

        return open < close
            ? now >= open && now < close
            : now >= open || now < close;
    }

    /// <summary>
    /// The place a storylet's declared arena names at this minute, or null when the arena is not declared by the scenario
    /// or is not live now. It is the one resolver the selector uses for <c>Storylet.arena</c>; a scenario that declares no
    /// schedule answers null for every arena, which makes an arena beat ineligible instead of a configuration failure.
    /// </summary>
    public static string? LocationIdOf(IReadOnlyList<ActivityArena>? liveArenas, string? arenaId)
    {
        if (liveArenas is null || string.IsNullOrWhiteSpace(arenaId))
        {
            return null;
        }

        foreach (var arena in liveArenas)
        {
            if (string.Equals(arena.Id, arenaId, StringComparison.Ordinal))
            {
                return arena.LocationId;
            }
        }

        return null;
    }

    /// <summary>The live arenas at a minute of the day, in entry-id order (a stable journal).</summary>
    public static IReadOnlyList<ActivityArena> LiveAt(IReadOnlyList<ActivityArena>? activities, int minuteOfDay)
    {
        var live = new List<ActivityArena>();
        if (activities is null || activities.Count == 0)
        {
            return live;
        }

        foreach (var arena in activities)
        {
            if (IsLive(arena, minuteOfDay))
            {
                live.Add(arena);
            }
        }

        live.Sort(static (left, right) => string.CompareOrdinal(left.Id, right.Id));
        return live;
    }

    /// <summary>
    /// Every live arena read against the cast BEFORE the beat, each at its own place: who the arena expects and who is
    /// actually there. This is the per-beat journal line ("arenas live: drinks@living-room, cards@game-room"), and it is
    /// the reading a report prints — it is not recomputed anywhere.
    /// </summary>
    public static IReadOnlyList<ArenaReading> Read(
        IReadOnlyList<ActivityArena>? liveArenas,
        IReadOnlyCollection<AgentRuntime> agents)
    {
        ArgumentNullException.ThrowIfNull(agents);

        var read = new List<ArenaReading>();
        if (liveArenas is null || liveArenas.Count == 0)
        {
            return read;
        }

        foreach (var arena in liveArenas)
        {
            read.Add(Reading(arena, agents, arena.LocationId, arrivedAgentIds: null));
        }

        return read;
    }

    /// <summary>
    /// The multiplier a live arena adds to a beat's interest: <c>1 + Weight * draw</c> for the best populated live arena
    /// at the beat's recorded place, else exactly <c>1</c>. The roles a beat's own movements bring there count as
    /// present (the movement commits with the beat), so a beat that walks the pair out to the tub is as much "in the
    /// arena" as one that starts there.
    /// </summary>
    public static decimal BiasAt(
        IReadOnlyList<ActivityArena>? liveArenas,
        IReadOnlyCollection<AgentRuntime> agents,
        string? sceneLocationId,
        IReadOnlyCollection<string>? arrivedAgentIds)
    {
        if (liveArenas is null || liveArenas.Count == 0 || string.IsNullOrWhiteSpace(sceneLocationId))
        {
            return 1m;
        }

        var best = 0m;
        foreach (var arena in liveArenas)
        {
            if (!string.Equals(arena.LocationId, sceneLocationId, StringComparison.Ordinal))
            {
                continue;
            }

            var reading = Reading(arena, agents, sceneLocationId, arrivedAgentIds);
            if (!reading.CoPresent)
            {
                continue;
            }

            if (arena.Draw > best)
            {
                best = arena.Draw;
            }
        }

        return 1m + (ArenaBiasWeight * best);
    }

    /// <summary>
    /// One arena's reading against the cast at a place. A role is PRESENT when at least one agent of that role is at the
    /// place or is among the agents the beat brings there; <c>guests</c> resolves to any background agent; a role no cast
    /// member carries is AMBIENT (it cannot be missing, because the cast was never able to fill it) and is recorded in
    /// neither list.
    /// </summary>
    public static ArenaReading Reading(
        ActivityArena arena,
        IReadOnlyCollection<AgentRuntime> agents,
        string locationId,
        IReadOnlyCollection<string>? arrivedAgentIds)
    {
        ArgumentNullException.ThrowIfNull(arena);
        ArgumentNullException.ThrowIfNull(agents);

        var present = new List<string>();
        var absent = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var expected in arena.ExpectedRoles)
        {
            if (!seen.Add(expected))
            {
                continue;
            }

            var role = string.Equals(expected, GuestsRole, StringComparison.Ordinal) ? BackgroundRole : expected;
            var bound = false;
            var there = false;
            foreach (var agent in agents)
            {
                // MULTIPLE OTHER MEN (2026-11-23): an arena's `other` expectation is filled by ANY pool member, so a
                // two-suitor party is not read as "the other man is missing" just because the cast role is `other2`.
                if (!DramaRoles.SlotMatches(role, agent.Role))
                {
                    continue;
                }

                bound = true;
                if (IsThere(agent, locationId, arrivedAgentIds))
                {
                    there = true;
                    break;
                }
            }

            if (!bound)
            {
                // Ambient expectation: no cast member can ever fill it, so it can never make the arena empty.
                continue;
            }

            (there ? present : absent).Add(expected);
        }

        return new ArenaReading(
            arena.Id,
            arena.Label,
            locationId,
            arena.OpenMinute,
            arena.CloseMinute,
            arena.ExpectedRoles,
            present,
            absent,
            arena.Draw,
            IsSocial(arena));
    }

    /// <summary>True when the arena carries the <c>social</c> tag: a room the party is visibly still in.</summary>
    public static bool IsSocial(ActivityArena arena)
    {
        ArgumentNullException.ThrowIfNull(arena);
        foreach (var tag in arena.Tags)
        {
            if (string.Equals(tag, SocialTag, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The wall-clock time an authored minute names (<c>1290</c> → <c>21:30</c>), for a report or a transcript. Minutes
    /// past 1440 are still rendered on the same day ("24:30" is not a thing), so the hour is taken modulo 24 and a
    /// wrapped value is rendered as the next day's early hour.
    /// </summary>
    public static string ClockLabel(int minuteOfDay)
    {
        var minute = Normalize(minuteOfDay);
        return (minute / 60).ToString("00", CultureInfo.InvariantCulture)
            + ":"
            + (minute % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    private static bool IsThere(AgentRuntime agent, string locationId, IReadOnlyCollection<string>? arrivedAgentIds)
    {
        if (!string.IsNullOrWhiteSpace(agent.LocationId)
            && string.Equals(agent.LocationId, locationId, StringComparison.Ordinal))
        {
            return true;
        }

        if (arrivedAgentIds is null)
        {
            return false;
        }

        foreach (var arrived in arrivedAgentIds)
        {
            if (string.Equals(arrived, agent.AgentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static int Normalize(int minuteOfDay)
    {
        var minute = minuteOfDay % WorldAdvancer.MinutesPerDay;
        return minute < 0 ? minute + WorldAdvancer.MinutesPerDay : minute;
    }
}
