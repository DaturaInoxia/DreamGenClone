using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-322 (operator, session `0b4c33f8`, 2026-12-13): the concealed watcher must be BACK where he was supposed to be when
/// the encounter ends — *"the watcher needs to 'hurry back and pretend he was always in that location not in the watching
/// location'"* — so the pair's clean-up and return play exactly as they would on a night with no watcher.
/// <para>
/// The fiction is one movement: after the finish and the residue he leaves the dark and gets back before her. The state
/// needs the same two things: the concealment is released (<c>concealed cover: none</c>) and he is moved to the place she
/// believes he is — the location of the wife's most recent <c>seen</c> fact for him, which is exactly "always in that
/// location" as far as she is concerned. The return beat then resolves to HIS place (<c>finishresolve.return</c> is
/// initiated by the wife and gathers her to him) instead of to the dark he was watching from.
/// </para>
/// <para>
/// D-376 (2026-12-14, session 930219cc) moved the release from the finish's scene-close to the resolve. D-378
/// (session a0ea005b) changes it again: the resolve only makes the return beat eligible. The release requires the
/// rendered return's <c>watcher-returned</c> marker, so the page actually shows him leaving his hiding place and
/// getting back before her. The terminal finish and scene-close must already be history; a finish without any
/// terminal finish or without the resolve has nothing to release.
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

    /// <summary>
    /// D-376: the residue was dealt with. D-378: it makes the rendered watcher-return beat eligible; it is no longer the
    /// release itself.
    /// </summary>
    public const string FinishResolvedFactType = "finish-resolved";

    /// <summary>
    /// D-378 (session a0ea005b steps 15-16): the cue is the RENDERED return beat, not the resolution of the residue.
    /// Releasing at resolve put him in the room before the next page, but gave the reader no walk back. The storylet
    /// writes this marker; the same commit then releases and moves him.
    /// </summary>
    public const string WatcherReturnedFactType = WatcherReturnFacts.ReturnedFactType;

    /// <summary>The journal stage a return is recorded under.</summary>
    public const string CommitStep = "watcher-return";

    /// <summary>
    /// The return for this step, or null when there is nothing to do (the husband is not waiting to return, no terminal
    /// finish/resolve is history, or the cast has no husband). D-378: this is NOT driven by the resolve itself; the
    /// rendered return must also have written <c>watcher-returned</c> in <paramref name="newFacts"/>. When the wife has
    /// no sighting of him, <see cref="WatcherReturnPlan.Place"/> is null and the caller journals the skip — never a
    /// guess at where he should be.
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

        var allFacts = new List<Fact>(state.Facts.Count + newFacts.Count);
        allFacts.AddRange(state.Facts);
        allFacts.AddRange(newFacts);

        // D-356 + D-376 + D-378: the watcher stays for the finish AND THE RESOLVE. The cue is now the rendered return
        // beat's own marker (this step). The terminal finish, scene-close, resolve and the watcher RETURN must all be
        // present; no earlier trigger can release him into a silent teleport.
        var returned = false;
        foreach (var fact in newFacts)
        {
            if (string.Equals(fact.FactTypeId, WatcherReturnedFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var a) && a is string returnedHusband
                && string.Equals(returnedHusband, husband, StringComparison.Ordinal))
            {
                returned = true;
                break;
            }
        }

        if (!returned
            || !AwaitingReturn(state.Facts, husband, wife, stepIndex))
        {
            return null;
        }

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

    /// <summary>
    /// D-378: the selection-time state of the watcher path between the residue and the rendered return. True only when
    /// a terminal finish is closed and resolved, the husband is still concealed, and no <c>watcher-returned</c> marker
    /// has been committed since that resolve. Non-watcher paths cannot enter this state.
    /// </summary>
    public static bool AwaitingReturn(
        IReadOnlyList<Fact> facts,
        string husband,
        string wife,
        int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(facts);

        Fact? terminal = null;
        Fact? sceneClose = null;
        Fact? resolved = null;
        Fact? returned = null;
        foreach (var fact in facts)
        {
            if (fact.StepIndex > stepIndex)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal)
                && !FinishTerminal.IsInAct(fact)
                && (terminal is null || fact.StepIndex >= terminal.StepIndex))
            {
                terminal = fact;
            }

            if (string.Equals(fact.FactTypeId, SceneCloseFactType, StringComparison.Ordinal)
                && (sceneClose is null || fact.StepIndex >= sceneClose.StepIndex))
            {
                sceneClose = fact;
            }

            if (string.Equals(fact.FactTypeId, FinishResolvedFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var resolveA) && resolveA is string resolveWife
                && string.Equals(resolveWife, wife, StringComparison.Ordinal)
                && (resolved is null || fact.StepIndex >= resolved.StepIndex))
            {
                resolved = fact;
            }

            if (string.Equals(fact.FactTypeId, WatcherReturnedFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var returnA) && returnA is string returnHusband
                && string.Equals(returnHusband, husband, StringComparison.Ordinal)
                && (returned is null || fact.StepIndex >= returned.StepIndex))
            {
                returned = fact;
            }
        }

        var concealed = ConcealmentState.InForce(facts, stepIndex).IsConcealed(husband);
        if (!concealed || sceneClose is null)
        {
            return false;
        }

        // Never await a watcher return while any encounter involving the wife is currently open.
        var totalOpens = 0;
        var totalCloses = 0;
        foreach (var fact in facts)
        {
            if (fact.StepIndex > stepIndex)
            {
                continue;
            }
            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                totalOpens++;
            }
            else if (string.Equals(fact.FactTypeId, SceneCloseFactType, StringComparison.Ordinal))
            {
                totalCloses++;
            }
        }
        if (totalOpens > totalCloses)
        {
            return false;
        }

        // Case 1: latest scene-close was a terminal-finish close -> wait for finish-resolved, then clear on watcher-returned >= resolved.
        if (terminal is not null && sceneClose.StepIndex == terminal.StepIndex)
        {
            if (resolved is null || resolved.StepIndex < sceneClose.StepIndex)
            {
                return false;
            }

            return returned is null || returned.StepIndex < resolved.StepIndex;
        }

        // Case 2: latest scene-close was a non-finish close (after any earlier encounter's terminal finish) ->
        // clear on watcher-returned >= sceneClose, and require a surviving sighting (BelievedPlace) to return to.
        if (terminal is not null && sceneClose.StepIndex < terminal.StepIndex)
        {
            return false;
        }

        if (returned is not null && returned.StepIndex >= sceneClose.StepIndex)
        {
            return false;
        }

        return LastSeenPlace(facts, [], wife, husband) is not null;
    }

    private static bool HasTerminalFinish(IReadOnlyList<Fact> facts)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, FinishFactType, StringComparison.Ordinal)
                && !FinishTerminal.IsInAct(fact))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasSceneClose(IReadOnlyList<Fact> facts)
    {
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, SceneCloseFactType, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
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
    /// <summary>
    /// D-378: the selection-time view of <see cref="LastSeenPlace"/>. The watcher-return beat exists only when the wife's
    /// most recent sighting gives it a destination; without one there is no return beat and nothing is invented.
    /// </summary>
    public static string? BelievedPlace(IReadOnlyList<Fact> facts, string wife, string husband)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return LastSeenPlace(facts, [], wife, husband);
    }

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
