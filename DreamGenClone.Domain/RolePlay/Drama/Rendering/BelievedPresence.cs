using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>The named sources of a believed presence entry (the actor view's own vocabulary).</summary>
public static class PresenceSources
{
    /// <summary>The target is visible to the observer right now: believed location = actual, confidence 100.</summary>
    public const string Sight = "sight";

    /// <summary>The target is not visible; the belief is the location of the most recent sighting, decayed by beats.</summary>
    public const string LastKnown = "last-known";

    /// <summary>The observer has never seen the target: no location is believed at all.</summary>
    public const string Unknown = "unknown";
}

/// <summary>
/// One entry of an actor's BELIEVED presence: where that character thinks another character is, how sure they are, and
/// why. It is derived at read time and never stored (see <see cref="BelievedPresenceBuilder"/>).
/// <para>
/// <see cref="LocationId"/> is null exactly when the belief is <see cref="PresenceSources.Unknown"/>. <see cref="Confidence"/>
/// is a percentage 0-100 (the presence scale, deliberately different from a <c>Belief</c>'s 0-1 confidence).
/// <see cref="BeatsSinceSighting"/> is null for <c>sight</c> (zero beats, by definition) and for <c>unknown</c>.
/// <see cref="SightingFactId"/> cites the <c>seen</c> fact a <c>last-known</c> entry was read from; a live sighting has no
/// journaled fact yet at prompt-build time.
/// </para>
/// </summary>
public sealed record BelievedPresence(
    string TargetAgentId,
    string DisplayName,
    string? LocationId,
    decimal Confidence,
    string Source,
    int? BeatsSinceSighting,
    string? SightingFactId);

/// <summary>
/// The READ-TIME derivation of believed presence (ARCHITECTURE-V2 section 12.2, the actor view). For every OTHER agent it
/// answers, for one observer at one beat, exactly one of three things:
/// <list type="number">
/// <item><b>sight</b> - the target is at the observer's recorded scene location, is not concealed from the observer, and
/// there is no location contradiction (the target's committed location is the beat's scene, including "not off stage").
/// The believed location is the ACTUAL location, confidence <see cref="SightConfidence"/>, source <c>sight</c>.</item>
/// <item><b>last-known</b> - otherwise, the location of the observer's most recent committed <c>seen</c> fact for that
/// target. Confidence decays by COMMITTED BEATS since that sighting:
/// <c>clamp(100 - 15 * beatsSince, 0, 100)</c>. No clock, no wall time: a beat is the engine's unit of story progress, and
/// seven beats is roughly a full scene, so the memory of a room someone walked to has faded to zero by then. The numbers:
/// 100 (just seen), 85, 70, 55, 40, 25, 10, 0 (seven or more beats).</item>
/// <item><b>unknown</b> - the observer has no sighting of the target at all. Location unknown, confidence 0.</item>
/// </list>
/// <para>
/// <b>It can never fall back to the truth.</b> The only expressions that produce a location in this file are the
/// <c>sight</c> branch — the beat's recorded scene, for an observer and target the beat actually places there — and the
/// <c>loc</c> argument of a committed <c>seen</c> fact under <c>last-known</c>; the <c>unknown</c> branch returns null.
/// There is no third assignment that could copy an actual location into a belief, so the legacy leak (the "assumed"
/// branch that reported the true location at confidence 35) is impossible by construction rather than by discipline.
/// </para>
/// <para>
/// Pure and replay-identical: it reads only the committed fact list, the committed agent locations, the beat's own
/// effective presence (from the plan) and the derived concealment, all of which are journaled, so the same journal yields
/// the same beliefs on every replay.
/// </para>
/// </summary>
public static class BelievedPresenceBuilder
{
    /// <summary>The confidence of a live sighting: the observer can see the target, so there is nothing to doubt.</summary>
    public const decimal SightConfidence = 100m;

    /// <summary>The confidence lost per committed beat since the last sighting.</summary>
    public const decimal DecayPerBeat = 15m;

    /// <summary>The lowest confidence (a last-known location never decays below zero).</summary>
    public const decimal MinimumConfidence = 0m;

    /// <summary>The highest confidence.</summary>
    public const decimal MaximumConfidence = 100m;

    /// <summary>
    /// Every other agent's believed presence for <paramref name="observerId"/> at <paramref name="beatIndex"/>, in ordinal
    /// agent-id order. <paramref name="sceneLocationId"/> is the beat's recorded scene (the place the observer is being
    /// rendered in).
    /// <para>
    /// <b>STEP 2 (2026-11-23) — the beat's own movements count.</b> <paramref name="scenePresentAgentIds"/> is the set of
    /// agents the BEAT puts in the scene: its rendering positions and the agents its declared movement brings there
    /// (<c>move</c>, <c>move_to</c>, an arena's arrival, a relocation). The movement commits with the beat, so those
    /// agents ARE at the scene for the beat's views even though the pre-commit state still has them where they left —
    /// the same rule the present list already follows. Without it the belief table was one commit behind: measured in
    /// session <c>5e590e3d</c> step 17, the prose put Ken in the hallway (which is where the beat had just brought him)
    /// and the verifier refused it because the table said he was last seen in the game room seven beats earlier. A
    /// character that the beat moves is at the new place, and the view must say so. Null means "read committed locations
    /// only", the pre-existing behaviour for a caller with no plan.
    /// </para>
    /// </summary>
    public static IReadOnlyList<BelievedPresence> For(
        DramaState state,
        string sceneLocationId,
        string observerId,
        int beatIndex,
        ConcealmentState? concealment = null,
        IReadOnlyCollection<string>? scenePresentAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(observerId);

        if (!state.Agents.TryGetValue(observerId, out var observer))
        {
            throw new DramaConfigurationException(
                "DRAMA-CEL-003",
                $"believed presence: observer '{observerId}' is not an agent of the state.");
        }

        if (concealment is null)
        {
            concealment = ConcealmentState.InForce(state, beatIndex);
        }

        var beliefs = new List<BelievedPresence>(state.Agents.Count);
        foreach (var pair in state.Agents)
        {
            if (string.Equals(pair.Key, observerId, StringComparison.Ordinal))
            {
                continue;
            }

            beliefs.Add(ForOne(
                state,
                sceneLocationId,
                observer,
                pair.Value,
                beatIndex,
                concealment,
                scenePresentAgentIds));
        }

        return beliefs;
    }

    /// <summary>One observer/target pair's believed presence (the three-branch rule above).</summary>
    public static BelievedPresence ForOne(
        DramaState state,
        string sceneLocationId,
        AgentRuntime observer,
        AgentRuntime target,
        int beatIndex,
        ConcealmentState concealment,
        IReadOnlyCollection<string>? scenePresentAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(observer);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(concealment);

        // (a) SIGHT. Both are in the recorded scene for THIS beat — the target's committed location is the scene, or the
        // beat itself brings either of them there (its rendering positions and declared movements) — the target is not
        // concealed away from the observer, and there is no location contradiction. The believed location is the SCENE:
        // an agent the beat has just moved is there, not at the place the pre-commit state still records.
        var observerHere = AtScene(observer, sceneLocationId, scenePresentAgentIds);
        var targetHere = AtScene(target, sceneLocationId, scenePresentAgentIds);
        if (observerHere && targetHere && concealment.Perceives(observer.AgentId, target.AgentId))
        {
            return new BelievedPresence(
                target.AgentId,
                target.DisplayName,
                sceneLocationId,
                SightConfidence,
                PresenceSources.Sight,
                null,
                null);
        }

        // (b) LAST-KNOWN. The target's location in the MOST RECENT committed `seen` fact for this observer/target. The
        // believed location comes from the fact's own `loc` argument; the actual location is never read here.
        var sighting = LatestSighting(state, observer.AgentId, target.AgentId, beatIndex);
        if (sighting is not null)
        {
            var found = sighting.Value;
            var beats = beatIndex - found.StepIndex;
            if (beats < 0)
            {
                beats = 0;
            }

            var confidence = Clamp(SightConfidence - (DecayPerBeat * beats));
            return new BelievedPresence(
                target.AgentId,
                target.DisplayName,
                found.LocationId,
                confidence,
                PresenceSources.LastKnown,
                beats,
                found.FactId);
        }

        // (c) UNKNOWN. Never a location, never truth.
        return new BelievedPresence(
            target.AgentId,
            target.DisplayName,
            null,
            0m,
            PresenceSources.Unknown,
            null,
            null);
    }

    /// <summary>
    /// The same three-branch belief over the CEL read port (the selector/exposure gate holds an <see cref="ICelState"/>,
    /// not a <see cref="DramaState"/>). Display names are the agent ids because the exposure reader needs only the
    /// believed location/confidence/source, never a rendered name.
    /// </summary>
    public static BelievedPresence ForOne(
        ICelState state,
        string sceneLocationId,
        string observerId,
        string targetId,
        int beatIndex,
        ConcealmentState concealment,
        IReadOnlyCollection<string>? scenePresentAgentIds = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(concealment);
        ArgumentException.ThrowIfNullOrWhiteSpace(observerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetId);

        var observerHere = string.Equals(state.LocationOf(observerId), sceneLocationId, StringComparison.Ordinal)
            || (scenePresentAgentIds is not null && scenePresentAgentIds.Contains(observerId, StringComparer.Ordinal));
        var targetHere = string.Equals(state.LocationOf(targetId), sceneLocationId, StringComparison.Ordinal)
            || (scenePresentAgentIds is not null && scenePresentAgentIds.Contains(targetId, StringComparer.Ordinal));
        if (observerHere && targetHere && concealment.Perceives(observerId, targetId))
        {
            return new BelievedPresence(
                targetId,
                targetId,
                sceneLocationId,
                SightConfidence,
                PresenceSources.Sight,
                null,
                null);
        }

        var sighting = LatestSighting(state.AllFacts(), observerId, targetId, beatIndex);
        if (sighting is not null)
        {
            var found = sighting.Value;
            var beats = beatIndex - found.StepIndex;
            if (beats < 0)
            {
                beats = 0;
            }

            return new BelievedPresence(
                targetId,
                targetId,
                found.LocationId,
                Clamp(SightConfidence - (DecayPerBeat * beats)),
                PresenceSources.LastKnown,
                beats,
                found.FactId);
        }

        return new BelievedPresence(
            targetId,
            targetId,
            null,
            0m,
            PresenceSources.Unknown,
            null,
            null);
    }

    /// <summary>
    /// True when the agent is in the beat's scene: its committed location is that place, or the beat itself puts it
    /// there (a rendering position or a declared movement — <paramref name="scenePresentAgentIds"/>). The second half is
    /// what makes "a character always knows where they are" true for a beat that is moving them: the movement commits
    /// with the beat, so the new place is the actual one.
    /// </summary>
    private static bool AtScene(
        AgentRuntime agent,
        string sceneLocationId,
        IReadOnlyCollection<string>? scenePresentAgentIds)
    {
        if (string.Equals(agent.LocationId, sceneLocationId, StringComparison.Ordinal))
        {
            return true;
        }

        if (scenePresentAgentIds is null)
        {
            return false;
        }

        foreach (var agentId in scenePresentAgentIds)
        {
            if (string.Equals(agentId, agent.AgentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary><c>clamp(100 - 15 * beatsSince, 0, 100)</c>, the decay the view states.</summary>
    public static decimal ConfidenceAfter(int beatsSince)
    {
        if (beatsSince < 0)
        {
            beatsSince = 0;
        }

        return Clamp(SightConfidence - (DecayPerBeat * beatsSince));
    }

    private static decimal Clamp(decimal value)
    {
        if (value < MinimumConfidence)
        {
            return MinimumConfidence;
        }

        return value > MaximumConfidence ? MaximumConfidence : value;
    }

    private readonly record struct Sighting(string FactId, string LocationId, int StepIndex);

    /// <summary>
    /// The observer's newest <c>seen</c> fact for the target at or before <paramref name="beatIndex"/>. Ties are broken
    /// by list order (the journal appends in commit order), so the answer is deterministic.
    /// </summary>
    private static Sighting? LatestSighting(DramaState state, string observerId, string targetAgentId, int beatIndex)
        => LatestSighting(state.Facts, observerId, targetAgentId, beatIndex);

    private static Sighting? LatestSighting(
        IReadOnlyList<Fact> facts,
        string observerId,
        string targetAgentId,
        int beatIndex)
    {
        Sighting? latest = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SightingWriter.SeenFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.StepIndex > beatIndex)
            {
                continue;
            }

            if (!fact.Args.TryGetValue(SightingWriter.ObserverArg, out var rawObserver)
                || rawObserver is not string observer
                || !string.Equals(observer, observerId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(SightingWriter.TargetArg, out var rawTarget)
                || rawTarget is not string target
                || !string.Equals(target, targetAgentId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(SightingWriter.LocationArg, out var rawLocation)
                || rawLocation is not string location
                || string.IsNullOrWhiteSpace(location))
            {
                continue;
            }

            if (latest is null || fact.StepIndex >= latest.Value.StepIndex)
            {
                latest = new Sighting(fact.FactId, location, fact.StepIndex);
            }
        }

        return latest;
    }
}
