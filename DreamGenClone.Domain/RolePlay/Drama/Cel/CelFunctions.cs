using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>
/// B-170 DATA-MODEL 5.4: the CEL function library. Each function is pure and deterministic; numbers stay
/// <c>decimal</c>. Division by zero and <c>spouse()</c> of an unmarried agent are runtime errors (DRAMA-CEL-003) raised
/// by the callers (<see cref="CelEvaluator"/>) and helpers here.
/// </summary>
public static class CelFunctions
{
    public static decimal Min(IReadOnlyList<decimal> values)
    {
        if (values.Count == 0)
        {
            throw RuntimeError("min requires at least one argument.");
        }

        var result = values[0];
        for (var i = 1; i < values.Count; i++)
        {
            if (values[i] < result)
            {
                result = values[i];
            }
        }

        return result;
    }

    public static decimal Max(IReadOnlyList<decimal> values)
    {
        if (values.Count == 0)
        {
            throw RuntimeError("max requires at least one argument.");
        }

        var result = values[0];
        for (var i = 1; i < values.Count; i++)
        {
            if (values[i] > result)
            {
                result = values[i];
            }
        }

        return result;
    }

    public static decimal Clamp(decimal x, decimal lo, decimal hi)
    {
        if (x < lo)
        {
            return lo;
        }

        if (x > hi)
        {
            return hi;
        }

        return x;
    }

    public static decimal Abs(decimal x) => Math.Abs(x);

    public static bool Exists(ICelState state, FactPattern pattern)
        => state.QueryFacts(pattern).Count > 0;

    public static decimal Count(ICelState state, FactPattern pattern)
        => state.QueryFacts(pattern).Count;

    public static decimal Since(ICelState state, FactPattern pattern, decimal none)
    {
        var facts = state.QueryFacts(pattern);
        if (facts.Count == 0)
        {
            return none;
        }

        var latest = facts[0].ClockMinute;
        for (var i = 1; i < facts.Count; i++)
        {
            if (facts[i].ClockMinute > latest)
            {
                latest = facts[i].ClockMinute;
            }
        }

        return state.ClockMinute - latest;
    }

    /// <summary>
    /// <c>beats_since(pattern, none:)</c> — the number of COMMITTED STEPS since the most recent match, or
    /// <paramref name="none"/> when there is none (2026-11-21, the refractory). It is the non-temporal twin of
    /// <see cref="Since"/>: a beat is one committed step, not a duration, so "a high-recovery man can go again after
    /// 1-2 beats" is expressible without reading the clock (the operator rejected the design's minutes formula:
    /// "a 30-minute encounter is 30 minutes however many beats it takes"). It reads committed facts only — the newest
    /// match's <see cref="Fact.StepIndex"/> against the state's step index — so replay gives the same answer.
    /// </summary>
    public static decimal BeatsSince(ICelState state, FactPattern pattern, decimal none)
    {
        var facts = state.QueryFacts(pattern);
        if (facts.Count == 0)
        {
            return none;
        }

        var latest = facts[0].StepIndex;
        for (var i = 1; i < facts.Count; i++)
        {
            if (facts[i].StepIndex > latest)
            {
                latest = facts[i].StepIndex;
            }
        }

        var beats = state.StepIndex - latest;
        return beats < 0 ? 0 : beats;
    }

    /// <summary>
    /// True iff both named agents exist and currently share a location. An unknown id is a runtime error
    /// (<c>DRAMA-CEL-003</c>), the same style as <c>spouse()</c>; an agent that exists but is off stage (no location) makes
    /// the predicate false, because "not on stage" is a legitimate state, not a configuration error.
    /// <para>
    /// <c>present(x)</c> only means "on stage" (<c>LocationId is not null</c>), so it can never gate co-presence: this
    /// predicate is the one a two-person beat needs.
    /// </para>
    /// </summary>
    /// <summary>
    /// D-349: whether two agents are in the same place, PERCEPTION IGNORED. The follow's catch-up gate is a place fact ("has he
    /// got there yet?"), not a visibility fact; `together` answers the latter since D-340.
    /// </summary>
    public static bool CoLocated(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        if (!state.HasAgent(a) || !state.HasAgent(b))
        {
            return false;
        }

        var locationA = state.LocationOf(a);
        var locationB = state.LocationOf(b);
        return locationA is not null && string.Equals(locationA, locationB, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-565: true when the agent has a camera of theirs planted in the place they are currently standing. A device is
    /// the <c>camera-planted {holder, loc}</c> fact written by <c>camera_plant</c>; the view beat requires this so the
    /// holder has to go back to the camera to retrieve what it caught. An unknown agent is a runtime error; an off-stage
    /// agent is false.
    /// </summary>
    public static bool CameraHere(ICelState state, string agentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!state.HasAgent(agentId))
        {
            throw RuntimeError($"camera_here: agent '{agentId}' does not exist.");
        }

        var location = state.LocationOf(agentId);
        if (location is null)
        {
            return false;
        }

        foreach (var fact in state.AllFacts())
        {
            if (!string.Equals(fact.FactTypeId, CameraRecordingFacts.DeviceFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue(CameraRecordingFacts.HolderArg, out var holder)
                && holder is string holderId
                && string.Equals(holderId, agentId, StringComparison.Ordinal)
                && fact.Args.TryGetValue(CameraRecordingFacts.LocationArg, out var place)
                && place is string placeId
                && string.Equals(placeId, location, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public static bool Together(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        if (!state.HasAgent(a))
        {
            throw RuntimeError($"together: agent '{a}' does not exist.");
        }

        if (!state.HasAgent(b))
        {
            throw RuntimeError($"together: agent '{b}' does not exist.");
        }

        var locationA = state.LocationOf(a);
        if (locationA is null)
        {
            return false;
        }

        var locationB = state.LocationOf(b);
        if (locationB is null)
        {
            return false;
        }

        if (!string.Equals(locationA, locationB, StringComparison.Ordinal))
        {
            return false;
        }

        // D-340 (2026-12-13, session 0b4c33f8 steps 12/17): a concealed agent is not "together" with someone who cannot
        // perceive him. Location equality alone let the hidden husband in the garden satisfy the pair's `together(husband,
        // wife)` preconditions, so husband-noticing and facade beats became eligible for a man the pair could not see - the
        // "no difference whether there is a watcher" rule broken from the other side. A dyad under its own shared cover
        // still perceives its members (Perceives handles the group), so the pair's own acts are untouched.
        var concealment = ConcealmentState.InForce(state.AllFacts());
        return concealment.Perceives(a, b) && concealment.Perceives(b, a);
    }

    public static bool Alone(ICelState state, string a, string b)
    {
        var locationA = state.LocationOf(a);
        if (locationA is null)
        {
            return false;
        }

        var locationB = state.LocationOf(b);
        if (locationB is null)
        {
            return false;
        }

        if (!string.Equals(locationA, locationB, StringComparison.Ordinal))
        {
            return false;
        }

        var present = state.PresentAt(locationA);
        return present.Count == 2 && present.Contains(a, StringComparer.Ordinal) && present.Contains(b, StringComparer.Ordinal);
    }

    /// <summary>
    /// D-379 S3 (2026-12-15): <c>visible_alone(a, b)</c> — the pair are at the same place and no VISIBLE third party is
    /// there. A concealed watcher (a husband behind the curtain) is at the place but is not perceived by the pair, so he
    /// does not break their belief that they are alone: this is the exposure/undress reading of D-317's visible-cast rule
    /// (the same reading <see cref="Director.ActSituationDerivation.PairAlone"/> gives), and it is the live-occupancy
    /// half of the exposure gate beside the place's privacy/undress limit. Deliberately separate from the physical
    /// <see cref="Alone"/>: the room may hold him while the pair still have their window.
    /// </summary>
    public static bool VisibleAlone(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        var location = state.LocationOf(a);
        if (location is null || !string.Equals(state.LocationOf(b), location, StringComparison.Ordinal))
        {
            return false;
        }

        var concealment = ConcealmentState.InForce(state.AllFacts());
        foreach (var present in state.PresentAt(location))
        {
            if (string.Equals(present, a, StringComparison.Ordinal)
                || string.Equals(present, b, StringComparison.Ordinal))
            {
                continue;
            }

            if (!concealment.IsConcealed(present))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// D-527 (DQ-10a): <c>no_visible_outsiders(a, b)</c> — true iff both agents exist and share a non-null location and
    /// no visibly present (non-concealed) agent at that location is outside their open encounter's inner circle. When
    /// both <paramref name="a"/> and <paramref name="b"/> belong to the same open encounter, the inner circle is all
    /// active participants of that encounter plus the husband when the encounter's latest <c>encounter-frame</c> records
    /// him as <see cref="EncounterHusbandRole.Participant"/> or <see cref="EncounterHusbandRole.KnownWatcher"/>;
    /// otherwise the inner circle is <c>{a, b}</c>. Concealed observers do not count as visible outsiders.
    /// </summary>
    public static bool NoVisibleOutsiders(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        if (!state.HasAgent(a))
        {
            throw RuntimeError($"no_visible_outsiders: agent '{a}' does not exist.");
        }

        if (!state.HasAgent(b))
        {
            throw RuntimeError($"no_visible_outsiders: agent '{b}' does not exist.");
        }

        var locationA = state.LocationOf(a);
        if (locationA is null)
        {
            return false;
        }

        var locationB = state.LocationOf(b);
        if (locationB is null || !string.Equals(locationA, locationB, StringComparison.Ordinal))
        {
            return false;
        }

        var facts = state.AllFacts();
        var innerCircle = InnerCircleForPair(state, facts, a, b);
        var concealment = ConcealmentState.InForce(facts);
        foreach (var present in state.PresentAt(locationA))
        {
            if (innerCircle.Contains(present))
            {
                continue;
            }

            if (!concealment.IsConcealed(present))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// D-527: <c>encounter_participants_count(agent)</c> — active participant count of the open encounter containing
    /// <paramref name="agentId"/>, or <c>0</c> when the agent is not in an open encounter.
    /// </summary>
    public static decimal EncounterParticipantsCount(ICelState state, string agentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!state.HasAgent(agentId))
        {
            throw RuntimeError($"encounter_participants_count: agent '{agentId}' does not exist.");
        }

        var open = FindOpenEncounterForAgent(state.AllFacts(), agentId);
        if (open is null)
        {
            return 0m;
        }

        return open.ActiveParticipants.Count;
    }

    /// <summary>
    /// D-527: <c>in_encounter(agent)</c> — true iff <paramref name="agentId"/> is an active participant in an open
    /// encounter derived from committed facts.
    /// </summary>
    public static bool InEncounter(ICelState state, string agentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!state.HasAgent(agentId))
        {
            throw RuntimeError($"in_encounter: agent '{agentId}' does not exist.");
        }

        return FindOpenEncounterForAgent(state.AllFacts(), agentId) is not null;
    }

    /// <summary>
    /// D-527: <c>participant_finished(agent)</c> — true iff <paramref name="agentId"/> is an active participant in an
    /// open encounter and a terminal <c>finish</c> fact exists in that open encounter (matching its durable
    /// <c>encounter</c> id or <c>scene</c> number, at or after the encounter's opening step) naming the agent as
    /// <c>b</c>, <c>a</c>, or <c>agent</c>.
    /// </summary>
    public static bool ParticipantFinished(ICelState state, string agentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!state.HasAgent(agentId))
        {
            throw RuntimeError($"participant_finished: agent '{agentId}' does not exist.");
        }

        var facts = state.AllFacts();
        var open = FindOpenEncounterForAgent(facts, agentId);
        if (open is null)
        {
            return false;
        }

        foreach (var fact in facts)
        {
            if (!fact.Truth
                || !string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                || FinishTerminal.IsInAct(fact)
                || fact.StepIndex < open.OpenedAtStep)
            {
                continue;
            }

            if (!MatchesFinishEncounter(fact, open))
            {
                continue;
            }

            if (FinishNamesAgent(fact, agentId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Display-owned audience predicate for explicit nudity: the wife and the other man can show themselves to each
    /// other and to her own husband, but not to any other visible bystander. Deliberately separate from the encounter
    /// exposure cap and route; a concealed watcher is not a visible audience.
    /// </summary>
    public static bool DisplaySafeAudience(ICelState state, string wife, string other)
        => DisplayAudience.Safe(state, wife, other);

    /// <summary>
    /// <c>unobservable(a, b)</c> - the pair are at the same place and NO third party outside their open encounter's
    /// inner circle can perceive either of them. Active co-participants inside the same open encounter (plus the husband
    /// when recorded as <see cref="EncounterHusbandRole.Participant"/> or <see cref="EncounterHusbandRole.KnownWatcher"/>)
    /// do not count as outsiders; any visible outsider (guest or uninvolved other man) still makes the pair observable.
    /// When no open encounter contains both <paramref name="a"/> and <paramref name="b"/>, the inner circle is
    /// <c>{a, b}</c>, preserving exact dyad behavior.
    /// </summary>
    public static bool Unobservable(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        if (!Together(state, a, b))
        {
            return false;
        }

        var location = state.LocationOf(a);
        if (location is null)
        {
            return false;
        }

        var facts = state.AllFacts();
        var innerCircle = InnerCircleForPair(state, facts, a, b);
        var concealment = ConcealmentState.InForce(facts);
        foreach (var third in state.PresentAt(location))
        {
            if (innerCircle.Contains(third))
            {
                continue;
            }

            // A concealed third party is not a bystander: they can perceive the pair only if they share the pair's
            // own cover. Unobservable's existing Perceives logic covers that case.
            if (concealment.Perceives(third, a) || concealment.Perceives(third, b))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// <c>finish_unobservable(a, b)</c> — the FINISH family's own observability rule. The operator's watcher path
    /// (2026-12-14, session 4f7e9d76 step 13) requires the pair to be able to finish while her concealed husband watches:
    /// the watcher is the auditor, not an interruption, and he is released only after the scene closes. Therefore a
    /// concealed third party does not block the finish, and active co-participants inside the same open encounter (plus
    /// a husband recorded as <see cref="EncounterHusbandRole.Participant"/> or
    /// <see cref="EncounterHusbandRole.KnownWatcher"/>) do not block it. A VISIBLE outsider still does, exactly as
    /// <see cref="Unobservable"/> requires.
    /// </summary>
    public static bool FinishUnobservable(ICelState state, string a, string b)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(a);
        ArgumentException.ThrowIfNullOrWhiteSpace(b);

        if (!Together(state, a, b))
        {
            return false;
        }

        var location = state.LocationOf(a);
        if (location is null)
        {
            return false;
        }

        var facts = state.AllFacts();
        var innerCircle = InnerCircleForPair(state, facts, a, b);
        var concealment = ConcealmentState.InForce(facts);
        foreach (var third in state.PresentAt(location))
        {
            if (innerCircle.Contains(third))
            {
                continue;
            }

            // THE WATCHER PATH (operator ruling 2026-12-14): a third party hiding from the pair is not an interruption
            // they can perceive. He remains concealed, and his release/return is still governed by scene-close.
            if (concealment.IsConcealed(third))
            {
                continue;
            }

            if (concealment.Perceives(third, a) || concealment.Perceives(third, b))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// <c>sees(observer, subject)</c> - ONE-WAY perception at a shared place. It used to be an alias for
    /// <c>together</c>; after D-340 made `together` require MUTUAL perception, that alias silently turned "he sees her"
    /// into "they see each other" (the D-351 consumer audit). Same place and the subject is not concealed from the
    /// observer is the predicate the old alias meant.
    /// </summary>
    public static bool Sees(ICelState state, string observer, string subject)
        => CoLocated(state, observer, subject)
            && ConcealmentState.InForce(state.AllFacts()).Perceives(observer, subject);

    /// <summary>
    /// <c>hidden(agent)</c> - the agent's IN-FORCE concealment (S4b, 2026-11-20), read from the same
    /// <see cref="ConcealmentState"/> the sighting writer and the watcher pass read. It is the fact-true predicate for
    /// "he is still hidden", which <c>exists(fact('concealed', {agent, cover: 'dark'}))</c> cannot answer: the existence
    /// query stays true after a later <c>cover: 'none'</c> release, because the fact store is append-only and only the
    /// newest fact wins. A concealed watcher's follow beat gates on this, so a man who has stepped out of the dark cannot
    /// silently keep following unseen.
    /// </summary>
    public static bool Hidden(ICelState state, string agentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (!state.HasAgent(agentId))
        {
            throw RuntimeError($"hidden: agent '{agentId}' does not exist.");
        }

        return ConcealmentState.InForce(state.AllFacts()).IsConcealed(agentId);
    }

    public static bool Present(ICelState state, string agentId)
        => state.IsPresent(agentId);

    public static string Spouse(ICelState state, string agentId)
    {
        var spouse = state.SpouseOf(agentId);
        if (spouse is null)
        {
            throw RuntimeError($"agent '{agentId}' has no spouse.");
        }

        return spouse;
    }

    public static bool Married(ICelState state, string agentId)
        => state.SpouseOf(agentId) is not null;

    public static decimal Overlap(IReadOnlyList<object> first, IReadOnlyList<object> second)
    {
        var count = 0;
        foreach (var item in first)
        {
            if (second.Contains(item))
            {
                count++;
            }
        }

        return count;
    }

    public static bool Has(IReadOnlyList<object> list, string tag)
    {
        foreach (var item in list)
        {
            if (item is string text && string.Equals(text, tag, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>DATA-MODEL 5.6: builds a proposition key <c>&lt;factTypeId&gt;(&lt;arg&gt;=&lt;value&gt;,...)</c> with args in ordinal name order.</summary>
    public static string PropositionKey(string factTypeId, SortedDictionary<string, object> args)
    {
        var parts = new List<string>(args.Count);
        foreach (var pair in args)
        {
            parts.Add($"{pair.Key}={FormatArg(pair.Value)}");
        }

        return $"{factTypeId}({string.Join(',', parts)})";
    }

    private static string FormatArg(object value)
    {
        switch (value)
        {
            case string text:
                return text;
            case decimal number:
                return number.ToString(CultureInfo.InvariantCulture);
            case bool boolean:
                return boolean ? "true" : "false";
            default:
                throw RuntimeError($"fact pattern args must be string, number, or bool; found {value.GetType().Name}.");
        }
    }

    private static DramaConfigurationException RuntimeError(string message)
        => new("DRAMA-CEL-003", message);

    private sealed class OpenEncounter
    {
        public OpenEncounter(
            string? encounterId,
            int? sceneNumber,
            int openedAtStep,
            HashSet<string> activeParticipants)
        {
            EncounterId = encounterId;
            SceneNumber = sceneNumber;
            OpenedAtStep = openedAtStep;
            ActiveParticipants = activeParticipants;
            EverParticipants = new HashSet<string>(activeParticipants, StringComparer.Ordinal);
        }

        public string? EncounterId { get; }

        public int? SceneNumber { get; }

        public int OpenedAtStep { get; }

        public HashSet<string> ActiveParticipants { get; }

        public HashSet<string> EverParticipants { get; }

        public bool IsOpen { get; set; } = true;
    }

    private static List<OpenEncounter> DeriveOpenEncounters(IReadOnlyList<Fact> facts)
    {
        var ordered = new List<(Fact Fact, int AppendIndex)>();
        for (var i = 0; i < facts.Count; i++)
        {
            var fact = facts[i];
            if (!fact.Truth)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
            {
                ordered.Add((fact, i));
            }
        }

        if (ordered.Count == 0)
        {
            return [];
        }

        ordered.Sort((left, right) =>
        {
            var stepCompare = left.Fact.StepIndex.CompareTo(right.Fact.StepIndex);
            if (stepCompare != 0)
            {
                return stepCompare;
            }

            return left.AppendIndex.CompareTo(right.AppendIndex);
        });

        var encounters = new List<OpenEncounter>();
        foreach (var item in ordered)
        {
            var fact = item.Fact;
            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                var participants = ReadParticipants(fact);
                if (participants.Count < 2)
                {
                    continue;
                }

                encounters.Add(new OpenEncounter(
                    ReadDurableEncounterId(fact),
                    ReadSceneNumber(fact),
                    fact.StepIndex,
                    participants));
                continue;
            }

            if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal))
            {
                var open = FindMatchingOpenEncounter(encounters, fact, allowParticipantCloseMatch: false);
                if (open is not null && TryReadAgentArg(fact, "agent", out var joiningAgent))
                {
                    open.ActiveParticipants.Add(joiningAgent);
                    open.EverParticipants.Add(joiningAgent);
                }

                continue;
            }

            if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal))
            {
                var open = FindMatchingOpenEncounter(encounters, fact, allowParticipantCloseMatch: false);
                if (open is not null && TryReadAgentArg(fact, "agent", out var leavingAgent))
                {
                    open.ActiveParticipants.Remove(leavingAgent);
                }

                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
            {
                var open = FindMatchingOpenEncounter(encounters, fact, allowParticipantCloseMatch: true);
                if (open is not null)
                {
                    open.IsOpen = false;
                }
            }
        }

        var openEncounters = new List<OpenEncounter>();
        foreach (var encounter in encounters)
        {
            if (encounter.IsOpen && encounter.ActiveParticipants.Count > 0)
            {
                openEncounters.Add(encounter);
            }
        }

        return openEncounters;
    }

    private static OpenEncounter? FindOpenEncounterForAgent(IReadOnlyList<Fact> facts, string agentId)
    {
        var openEncounters = DeriveOpenEncounters(facts);
        for (var i = openEncounters.Count - 1; i >= 0; i--)
        {
            if (openEncounters[i].ActiveParticipants.Contains(agentId))
            {
                return openEncounters[i];
            }
        }

        return null;
    }

    private static HashSet<string> InnerCircleForPair(
        ICelState state,
        IReadOnlyList<Fact> facts,
        string a,
        string b)
    {
        var openEncounters = DeriveOpenEncounters(facts);
        OpenEncounter? shared = null;
        for (var i = openEncounters.Count - 1; i >= 0; i--)
        {
            var candidate = openEncounters[i];
            if (candidate.ActiveParticipants.Contains(a) && candidate.ActiveParticipants.Contains(b))
            {
                shared = candidate;
                break;
            }
        }

        if (shared is null)
        {
            return new HashSet<string>(StringComparer.Ordinal) { a, b };
        }

        var innerCircle = new HashSet<string>(shared.ActiveParticipants, StringComparer.Ordinal);
        var husbandRole = ReadLatestHusbandRole(facts, shared);
        if (husbandRole is EncounterHusbandRole.Participant or EncounterHusbandRole.KnownWatcher)
        {
            foreach (var participant in shared.ActiveParticipants)
            {
                var spouse = state.SpouseOf(participant);
                if (spouse is not null)
                {
                    innerCircle.Add(spouse);
                }
            }
        }

        return innerCircle;
    }

    private static OpenEncounter? FindMatchingOpenEncounter(
        List<OpenEncounter> encounters,
        Fact fact,
        bool allowParticipantCloseMatch)
    {
        var durableId = ReadDurableEncounterId(fact);
        if (durableId is not null)
        {
            for (var i = encounters.Count - 1; i >= 0; i--)
            {
                if (encounters[i].IsOpen
                    && string.Equals(encounters[i].EncounterId, durableId, StringComparison.Ordinal))
                {
                    return encounters[i];
                }
            }

            return null;
        }

        var sceneNumber = ReadSceneNumber(fact);
        if (sceneNumber is not null)
        {
            for (var i = encounters.Count - 1; i >= 0; i--)
            {
                if (encounters[i].IsOpen
                    && encounters[i].EncounterId is null
                    && encounters[i].SceneNumber == sceneNumber)
                {
                    return encounters[i];
                }
            }

            for (var i = encounters.Count - 1; i >= 0; i--)
            {
                if (encounters[i].IsOpen && encounters[i].SceneNumber == sceneNumber)
                {
                    return encounters[i];
                }
            }

            return null;
        }

        if (!allowParticipantCloseMatch)
        {
            return null;
        }

        var closeParticipants = ReadParticipants(fact);
        if (closeParticipants.Count < 2)
        {
            return null;
        }

        for (var i = encounters.Count - 1; i >= 0; i--)
        {
            if (encounters[i].IsOpen && closeParticipants.IsSubsetOf(encounters[i].EverParticipants))
            {
                return encounters[i];
            }
        }

        return null;
    }

    private static EncounterHusbandRole? ReadLatestHusbandRole(IReadOnlyList<Fact> facts, OpenEncounter encounter)
    {
        Fact? latestFact = null;
        int? latestSeq = null;
        var latestStep = int.MinValue;
        var latestAppendIndex = -1;

        for (var i = 0; i < facts.Count; i++)
        {
            var fact = facts[i];
            if (!fact.Truth || !string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!MatchesFrameEncounter(fact, encounter))
            {
                continue;
            }

            var seq = ReadNonNegativeInt(fact, EncounterFrame.Args.MaterialChangeSeq);
            if (IsNewerFrame(latestFact, latestSeq, latestStep, latestAppendIndex, seq, fact.StepIndex, i))
            {
                latestFact = fact;
                latestSeq = seq;
                latestStep = fact.StepIndex;
                latestAppendIndex = i;
            }
        }

        if (latestFact is null)
        {
            return null;
        }

        if (latestFact.Args.TryGetValue("husbandRole", out var rawRole)
            && rawRole is string roleText
            && Enum.TryParse<EncounterHusbandRole>(roleText, ignoreCase: true, out var parsed)
            && Enum.IsDefined(parsed))
        {
            return parsed;
        }

        return null;
    }

    private static bool MatchesFrameEncounter(Fact fact, OpenEncounter encounter)
    {
        var frameEncounterId = ReadDurableEncounterId(fact);
        if (frameEncounterId is not null)
        {
            return encounter.EncounterId is not null
                && string.Equals(frameEncounterId, encounter.EncounterId, StringComparison.Ordinal);
        }

        if (encounter.EncounterId is not null)
        {
            return false;
        }

        var frameScene = ReadSceneNumber(fact);
        return encounter.SceneNumber is not null
            && frameScene is not null
            && frameScene.Value == encounter.SceneNumber.Value;
    }

    private static bool IsNewerFrame(
        Fact? latestFact,
        int? latestSeq,
        int latestStep,
        int latestAppendIndex,
        int? candidateSeq,
        int candidateStep,
        int candidateAppendIndex)
    {
        if (latestFact is null)
        {
            return true;
        }

        if (candidateSeq is not null && latestSeq is not null && candidateSeq.Value != latestSeq.Value)
        {
            return candidateSeq.Value > latestSeq.Value;
        }

        if (candidateStep != latestStep)
        {
            return candidateStep > latestStep;
        }

        return candidateAppendIndex > latestAppendIndex;
    }

    private static bool MatchesFinishEncounter(Fact fact, OpenEncounter encounter)
    {
        var factEncounterId = ReadDurableEncounterId(fact);
        if (factEncounterId is not null)
        {
            return encounter.EncounterId is not null
                && string.Equals(factEncounterId, encounter.EncounterId, StringComparison.Ordinal);
        }

        var factScene = ReadSceneNumber(fact);
        if (encounter.SceneNumber is not null)
        {
            return factScene is not null && factScene.Value == encounter.SceneNumber.Value;
        }

        return encounter.EncounterId is null && factScene is null;
    }

    private static bool FinishNamesAgent(Fact fact, string agentId)
        => TryReadAgentArg(fact, "a", out var finisher)
            && string.Equals(finisher, agentId, StringComparison.Ordinal);

    private static HashSet<string> ReadParticipants(Fact fact)
    {
        var participants = new HashSet<string>(StringComparer.Ordinal);
        if (fact.Args.TryGetValue("participants", out var rawParticipants) && rawParticipants is string text)
        {
            var split = text.Split(';');
            foreach (var item in split)
            {
                if (!string.IsNullOrWhiteSpace(item))
                {
                    participants.Add(item);
                }
            }

            return participants;
        }

        for (var code = (int)'a'; code <= (int)'z'; code++)
        {
            var key = ((char)code).ToString();
            if (fact.Args.TryGetValue(key, out var value)
                && value is string agentId
                && !string.IsNullOrWhiteSpace(agentId))
            {
                participants.Add(agentId);
            }
        }

        return participants;
    }

    private static string? ReadDurableEncounterId(Fact fact)
    {
        if (fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var value)
            && value is string text
            && !string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        return null;
    }

    private static int? ReadSceneNumber(Fact fact)
    {
        if (fact.Args.TryGetValue(EncounterFrame.Args.Scene, out var value)
            && value is decimal number
            && number >= 1m
            && number == decimal.Truncate(number)
            && number <= int.MaxValue)
        {
            return (int)number;
        }

        return null;
    }

    private static int? ReadNonNegativeInt(Fact fact, string key)
    {
        if (fact.Args.TryGetValue(key, out var value)
            && value is decimal number
            && number >= 0m
            && number == decimal.Truncate(number)
            && number <= int.MaxValue)
        {
            return (int)number;
        }

        return null;
    }

    private static bool TryReadAgentArg(Fact fact, string key, out string agentId)
    {
        if (fact.Args.TryGetValue(key, out var value)
            && value is string text
            && !string.IsNullOrWhiteSpace(text))
        {
            agentId = text;
            return true;
        }

        agentId = string.Empty;
        return false;
    }
}
