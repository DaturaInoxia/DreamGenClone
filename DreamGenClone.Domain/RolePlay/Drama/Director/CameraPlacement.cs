using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-570: where the husband plants the camera. It is the place he expects the encounter to happen, not necessarily the
/// room he is standing in.
/// <para>
/// <b>Known plan first.</b> A pair plan on the shared page (Public) that the husband actually saw — the engine's sighting
/// fact for him at the same step — may name the meeting place. A structured <c>secret-meeting</c>/<c>decided</c> place is
/// resolved through the scenario vocabulary; a <c>planned</c>/<c>evidence-found</c> text is read only as a declared place
/// mention (the note "The garden. 9.30." names the garden). A plan whose <c>atMinute</c> has passed is not a target.
/// </para>
/// <para>
/// <b>Guess when the evidence is absent or unusable.</b> With no current plan he guesses; the room he is in is a valid
/// guess. Every target must be a declared, reachable place with an authored surface — an encounter can happen there. The
/// target being the holder's current place is allowed and means no walk; a different place moves only the husband to it.
/// The encounter still may not happen there: this places the camera, it never starts the encounter.
/// </para>
/// </summary>
public static class CameraPlacement
{
    private const string PublicChannel = "Public";
    private const string SeenFactType = "seen";
    private const string ObserverArg = "observer";
    private const string TargetArg = "target";
    private const string PairFirstArg = "a";
    private const string PairSecondArg = "b";
    private const string PlaceArg = "place";
    private const string WhatArg = "what";
    private const string ModeArg = "mode";
    private const string AtMinuteArg = "atMinute";
    private const string SecretMode = "secret";

    /// <summary>
    /// The camera target for <paramref name="holderId"/>, or null when the holder is off stage or has no usable declared
    /// place to guess. <paramref name="wifeId"/>/<paramref name="otherId"/> are the pair the camera is for.
    /// </summary>
    public static string? AnticipatedPlace(
        ICelState state,
        LocationMap locations,
        string? holderId,
        string? wifeId,
        string? otherId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(locations);

        if (string.IsNullOrWhiteSpace(holderId)
            || string.IsNullOrWhiteSpace(wifeId)
            || string.IsNullOrWhiteSpace(otherId)
            || !state.HasAgent(holderId))
        {
            return null;
        }

        var current = state.LocationOf(holderId);
        if (string.IsNullOrWhiteSpace(current))
        {
            return null;
        }

        var facts = state.AllFacts();
        var candidates = new List<Candidate>();
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "secret-meeting", StringComparison.Ordinal)
                && IsPair(fact, wifeId, otherId)
                && IsPublic(fact)
                && SawThePair(facts, holderId, wifeId, otherId, fact.StepIndex)
                && !Past(fact, state.ClockMinute)
                && Arg(fact, PlaceArg) is { } meetingPlace
                && Resolve(meetingPlace, locations) is { } secretLocation)
            {
                candidates.Add(new Candidate(fact, secretLocation, 5));
                continue;
            }

            if (string.Equals(fact.FactTypeId, "decided", StringComparison.Ordinal)
                && IsPair(fact, wifeId, otherId)
                && IsPublic(fact)
                && SawThePair(facts, holderId, wifeId, otherId, fact.StepIndex)
                && string.Equals(Arg(fact, ModeArg), SecretMode, StringComparison.OrdinalIgnoreCase)
                && PlanIsPast(facts, wifeId, otherId, fact.StepIndex, state.ClockMinute) == false
                && Arg(fact, PlaceArg) is { } decidedPlace
                && Resolve(decidedPlace, locations) is { } decidedLocation)
            {
                candidates.Add(new Candidate(fact, decidedLocation, 3));
                continue;
            }

            if (string.Equals(fact.FactTypeId, "planned", StringComparison.Ordinal)
                && IsPair(fact, wifeId, otherId)
                && IsPublic(fact)
                && SawThePair(facts, holderId, wifeId, otherId, fact.StepIndex)
                && PlanIsPast(facts, wifeId, otherId, fact.StepIndex, state.ClockMinute) == false
                && Arg(fact, WhatArg) is { } plannedText
                && MentionedPlace(plannedText, locations) is { } plannedLocation)
            {
                candidates.Add(new Candidate(fact, plannedLocation, 2));
                continue;
            }

            if (string.Equals(fact.FactTypeId, "evidence-found", StringComparison.Ordinal)
                && string.Equals(Arg(fact, PairFirstArg), holderId, StringComparison.Ordinal)
                && IsPairMember(fact, wifeId, otherId)
                && Arg(fact, WhatArg) is { } evidenceText
                && MentionedPlace(evidenceText, locations) is { } evidenceLocation)
            {
                candidates.Add(new Candidate(fact, evidenceLocation, 4));
            }
        }

        foreach (var candidate in candidates
                     .OrderByDescending(candidate => candidate.Fact.StepIndex)
                     .ThenByDescending(candidate => candidate.Fact.ClockMinute)
                     .ThenByDescending(candidate => candidate.Rank)
                     .ThenByDescending(candidate => candidate.Fact.FactId, StringComparer.Ordinal))
        {
            if (CanHostEncounter(locations, current, candidate.LocationId))
            {
                return candidate.LocationId;
            }
        }

        return CanHostEncounter(locations, current, current) ? current : null;
    }

    private static bool IsPublic(Fact fact)
        => string.Equals(fact.Channel, PublicChannel, StringComparison.Ordinal);

    private static bool IsPair(Fact fact, string wifeId, string otherId)
    {
        var first = Arg(fact, PairFirstArg);
        var second = Arg(fact, PairSecondArg);
        return (string.Equals(first, wifeId, StringComparison.Ordinal)
                && string.Equals(second, otherId, StringComparison.Ordinal))
            || (string.Equals(first, otherId, StringComparison.Ordinal)
                && string.Equals(second, wifeId, StringComparison.Ordinal));
    }

    private static bool IsPairMember(Fact fact, string wifeId, string otherId)
    {
        var second = Arg(fact, PairSecondArg);
        return string.Equals(second, wifeId, StringComparison.Ordinal)
            || string.Equals(second, otherId, StringComparison.Ordinal);
    }

    /// <summary>The husband was actually in the room when the Public plan was stated.</summary>
    private static bool SawThePair(
        IReadOnlyList<Fact> facts,
        string holderId,
        string wifeId,
        string otherId,
        int stepIndex)
    {
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SeenFactType, StringComparison.Ordinal)
                || fact.StepIndex != stepIndex
                || !string.Equals(Arg(fact, ObserverArg), holderId, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(Arg(fact, TargetArg), wifeId, StringComparison.Ordinal)
                || string.Equals(Arg(fact, TargetArg), otherId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when this meeting's atMinute is not in the future (or has none).</summary>
    private static bool Past(Fact fact, int clockMinute)
        => fact.Args.TryGetValue(AtMinuteArg, out var value) && value is decimal at && at <= clockMinute;

    /// <summary>A text plan is stale when its same-step secret meeting is already in the past.</summary>
    private static bool PlanIsPast(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId,
        int stepIndex,
        int clockMinute)
    {
        var any = false;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "secret-meeting", StringComparison.Ordinal)
                && fact.StepIndex == stepIndex
                && IsPair(fact, wifeId, otherId)
                && fact.Args.TryGetValue(AtMinuteArg, out var value)
                && value is decimal at)
            {
                any = true;
                if (at > clockMinute)
                {
                    return false;
                }
            }
        }

        return any;
    }

    private static string? Resolve(string written, LocationMap locations)
    {
        var resolution = LocationVocabulary.Resolve(written, locations.Locations);
        return resolution.Resolved ? resolution.LocationId : null;
    }

    /// <summary>
    /// The one declared location whose id or label the text names; null when none or more than one (the engine never
    /// guesses between locations). This is a closed vocabulary read, not free-text inference.
    /// </summary>
    private static string? MentionedPlace(string text, LocationMap locations)
    {
        var words = Tokens(text);
        if (words.Length == 0)
        {
            return null;
        }

        var hits = new HashSet<string>(StringComparer.Ordinal);
        foreach (var location in locations.Locations)
        {
            if (Mentions(words, location.Id) || Mentions(words, location.Label))
            {
                hits.Add(location.Id);
            }
        }

        return hits.Count == 1 ? hits.First() : null;
    }

    private static bool Mentions(string text, string phrase)
    {
        var candidate = Tokens(phrase);
        return candidate.Length > 0
            && (" " + text + " ").Contains(" " + candidate + " ", StringComparison.Ordinal);
    }

    private static string Tokens(string value)
        => string.Join(' ', Regex.Replace(value.ToLowerInvariant(), "[^a-z0-9]+", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static bool CanHostEncounter(LocationMap locations, string current, string target)
    {
        if (!locations.Exists(current)
            || !locations.Exists(target)
            || string.Equals(target, LocationVocabulary.OffStageId, StringComparison.Ordinal))
        {
            return false;
        }

        var place = locations.Locations.FirstOrDefault(location => string.Equals(location.Id, target, StringComparison.Ordinal));
        if (place?.Surfaces is not { Count: > 0 })
        {
            return false;
        }

        return locations.DistanceFrom(current, target) != int.MaxValue;
    }

    private static string? Arg(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var value) && value is string text ? text : null;

    private sealed record Candidate(Fact Fact, string LocationId, int Rank);
}
