using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-322 (operator, session `0b4c33f8`, 2026-12-13): the concealed watcher must be BACK where he was supposed to be when
/// the encounter ends — *"the watcher needs to 'hurry back and pretend he was always in that location not in the watching
/// location'"* — so the pair's clean-up and return play exactly as they would on a night with no watcher.
/// <para>
/// The fiction is one movement: the moment the encounter finishes he leaves the dark and gets back before her. The state
/// needs the same two things: the concealment is released (<c>concealed cover: none</c>) and he is moved to the place she
/// believes he is — the location of the wife's most recent <c>seen</c> fact for him, which is exactly "always in that
/// location" as far as she is concerned. The return beat then resolves to HIS place (<c>finishresolve.return</c> is
/// initiated by the wife and gathers her to him) instead of to the dark he was watching from.
/// </para>
/// <para>
/// Pure: the committed facts, this step's new facts and the id sequence are everything. No clock, no randomness.
/// </para>
/// </summary>
public static class WatcherReturn
{
    /// <summary>The fact type whose landing ends the encounter (his or hers).</summary>
    public const string FinishFactType = "finish";

    /// <summary>D-356: the encounter end the return requires.</summary>
    public const string SceneCloseFactType = "scene-close";

    /// <summary>The journal stage a return is recorded under.</summary>
    public const string CommitStep = "watcher-return";

    /// <summary>
    /// The return for this step, or null when there is nothing to do (the husband is not concealed, no finish landed, or
    /// the cast has no husband). When the wife has no sighting of him, <see cref="WatcherReturnPlan.Place"/> is null and
    /// the caller journals the skip — never a guess at where he should be.
    /// </summary>
    public static WatcherReturnPlan? Decide(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        Func<string> nextFactId,
        int clockMinute,
        int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var husband = AgentWithRole(state, DramaRoles.Husband);
        var wife = AgentWithRole(state, DramaRoles.Wife);
        if (husband is null || wife is null)
        {
            return null;
        }

        // D-356 (2026-12-13, session 16ca3505 step 10): the return is the ENCOUNTER's end, not any finish. Her in-act
        // finish (the wife's orgasm inside the act) fired it mid-encounter: he left the dark, was moved to the living room
        // and the concealment was released while the pair were still at it. The encounter's end is the scene's close.
        var closed = false;
        foreach (var fact in newFacts)
        {
            if (string.Equals(fact.FactTypeId, SceneCloseFactType, StringComparison.Ordinal))
            {
                closed = true;
                break;
            }
        }

        if (!closed)
        {
            return null;
        }

        var allFacts = new List<Fact>(state.Facts.Count + newFacts.Count);
        allFacts.AddRange(state.Facts);
        allFacts.AddRange(newFacts);
        var concealment = ConcealmentState.InForce(allFacts, stepIndex);
        if (!concealment.IsConcealed(husband))
        {
            return null;
        }

        var place = LastSeenPlace(state.Facts, newFacts, wife, husband);
        if (place is null)
        {
            return new WatcherReturnPlan(
                husband,
                null,
                null,
                "no sighting of the husband survives, so there is no place he was supposed to be in");
        }

        var release = new Fact(
            nextFactId(),
            ConcealmentState.AgentConcealmentFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["agent"] = husband,
                ["cover"] = ConcealmentState.NoCover,
            },
            Provenance,
            FactChannels.Private,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);

        return new WatcherReturnPlan(husband, place, release, $"{husband}:{place}");
    }

    /// <summary>The engine's provenance for the release and the move.</summary>
    public const string Provenance = "Engine";

    private static string? AgentWithRole(DramaState state, string role)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    /// <summary>The newest place the wife saw the husband, newest fact first by step then append order.</summary>
    private static string? LastSeenPlace(
        IReadOnlyList<Fact> existingFacts,
        IReadOnlyList<Fact> newFacts,
        string wife,
        string husband)
    {
        string? place = null;
        var bestStep = int.MinValue;

        // New facts can carry a sighting written by this very step (the commit writes them before this stage).
        void Consider(Fact fact)
        {
            if (!fact.Truth
                || !string.Equals(fact.FactTypeId, SightingWriter.SeenFactType, StringComparison.Ordinal))
            {
                return;
            }

            if (!fact.Args.TryGetValue(SightingWriter.ObserverArg, out var observer)
                || observer is not string observerId
                || !string.Equals(observerId, wife, StringComparison.Ordinal))
            {
                return;
            }

            if (!fact.Args.TryGetValue(SightingWriter.TargetArg, out var target)
                || target is not string targetId
                || !string.Equals(targetId, husband, StringComparison.Ordinal))
            {
                return;
            }

            if (!fact.Args.TryGetValue(SightingWriter.LocationArg, out var location)
                || location is not string placeId
                || string.IsNullOrWhiteSpace(placeId))
            {
                return;
            }

            if (fact.StepIndex >= bestStep)
            {
                bestStep = fact.StepIndex;
                place = placeId;
            }
        }

        foreach (var fact in existingFacts)
        {
            Consider(fact);
        }

        foreach (var fact in newFacts)
        {
            Consider(fact);
        }

        return place;
    }
}

/// <summary>
/// D-322: the watcher's return decision. <see cref="Place"/> is the location the wife believes he is in (the newest
/// sighting); null means nobody has seen him, and the caller journals the skip instead of inventing a place.
/// </summary>
public sealed record WatcherReturnPlan(string HusbandId, string? Place, Fact? Release, string Detail);
