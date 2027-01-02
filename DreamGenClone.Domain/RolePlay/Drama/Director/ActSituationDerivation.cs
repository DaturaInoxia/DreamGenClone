using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-142 spec v2 §2: the FOUR readings the scene-kind derivation is allowed to see, all of them journal facts or the
/// committed cast — never a cached kind, never a roll, never a clock.
/// <para>
/// <see cref="CoverInForce"/> is the pair's own cover (<c>cover{a,b,kind≠none}</c>, the same reading the brief already
/// makes for its concealment band), <see cref="SlippedAway"/> is the recorded <c>slipped-away{a: wife}</c> that the return
/// has not yet superseded (<c>returned-composed</c>), <see cref="LocationPrivacy"/> is the authored place's privacy (the
/// number <c>location(agent).privacy</c> reads), <see cref="NobodyElsePresent"/> says the pair are the only two in the
/// place, and <see cref="HusbandPresent"/> says her husband is in it.
/// </para>
/// </summary>
public sealed record ActSituationFacts(
    bool CoverInForce,
    bool SlippedAway,
    decimal LocationPrivacy,
    bool NobodyElsePresent,
    bool HusbandPresent,
    /// <summary>
    /// D-549: the open encounter's frozen frame is Public + Covered. A covered public act is a facade even when the
    /// husband is absent or concealed; the visible-cast husband reading alone cannot express it (the concealed husband
    /// is deliberately not an audience, and the pair may not have taken their cover fact yet on the opening beat).
    /// </summary>
    bool PublicCovered);

/// <summary>
/// D-142 spec v2 §2/§7: the four authored <see cref="ActSituation"/> rows, one per kind, with a fail-fast lookup. The
/// table is built once from the pinned catalog; a missing kind is a configuration error, never a code default.
/// </summary>
public sealed record ActSituationTable(
    ActSituation Facade,
    ActSituation Brief,
    ActSituation Private,
    ActSituation Open)
{
    /// <summary>The row for a kind.</summary>
    public ActSituation Of(ActSituationKind kind) => kind switch
    {
        ActSituationKind.Facade => Facade,
        ActSituationKind.Brief => Brief,
        ActSituationKind.Private => Private,
        ActSituationKind.Open => Open,
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Kind='ActSituation': '{kind}' is not a scene kind (facade, brief, private, open)."),
    };

    /// <summary>
    /// Builds the table from the pinned catalog map (entry id → payload). Every kind must be present, and the entry's
    /// payload kind must match the id it was stored under: the table is read by kind, so a mismatch would silently put one
    /// row in another row's place.
    /// </summary>
    public static ActSituationTable From(IReadOnlyDictionary<string, ActSituation> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var byKind = new Dictionary<ActSituationKind, ActSituation>();
        foreach (var pair in entries)
        {
            var expectedId = ActSituation.EntryIdOf(pair.Value.Kind);
            if (!string.Equals(expectedId, pair.Key, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='ActSituation', EntryId='{pair.Key}': the payload declares kind '{pair.Value.Kind}', which is "
                    + $"the entry '{expectedId}'. The id and the kind cannot disagree.");
            }

            byKind[pair.Value.Kind] = pair.Value;
        }

        ActSituation Require(ActSituationKind kind)
        {
            if (!byKind.TryGetValue(kind, out var row))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Required catalog entry is missing: Kind='ActSituation', EntryId='{ActSituation.EntryIdOf(kind)}'. "
                    + "Every scene kind needs its authored row; the derivation has no code default.");
            }

            return row;
        }

        return new ActSituationTable(
            Require(ActSituationKind.Facade),
            Require(ActSituationKind.Brief),
            Require(ActSituationKind.Private),
            Require(ActSituationKind.Open));
    }
}

/// <summary>
/// D-142 spec v2 §2: THE PER-BEAT SCENE KIND. A pure function of the four readings above, exhaustive by construction and
/// ordered by precedence (spec §2's table, verbatim):
/// <list type="number">
/// <item><b>brief</b> — a cover is in force for the pair, or she has slipped away and not yet returned;</item>
/// <item><b>private</b> — the place is at or above the private row's <see cref="ActSituation.PrivacyFloor"/> AND nobody
/// else is present;</item>
/// <item><b>facade</b> — her husband is present in the scene;</item>
/// <item><b>open</b> — everything else, which is what makes the four kinds a total function.</item>
/// </list>
/// <para>
/// <b>Why precedence, not six independent rows.</b> A scene can satisfy more than one reading (a covered pair whose
/// husband is across the room is both brief and facade). The order is the design's: the narrower window wins, because a
/// cover or a slip-away is a deliberate act of concealment and it decides what the scene IS; a private place is the
/// place's own reading; the husband's presence decides the display mode only when nothing narrower is in force. That is
/// also what makes a mid-scene change a NEW KIND on the next beat — the function is re-derived every beat from the facts,
/// never cached (spec §2).
/// </para>
/// </summary>
public static class ActSituationDerivation
{
    /// <summary>
    /// D-291 (2026-12-09, session <c>a3290526</c>): THE RETURN ENDS THE SLIP, not a beat that may never play. The slip was
    /// a durable fact whose only exit was <c>returned-composed</c> - written by the composure beat, which needs its own
    /// cover check and a beat to run in. In the session the pair returned at step 13 (<c>aftermath {kind: 'return'}</c>)
    /// and the slip stayed live for the rest of the night, so every later scene kept deriving <c>brief</c> (hot tub,
    /// bunkie). The physical return is the end of the brief: this reading treats the return aftermath as the superseding
    /// fact, and keeps <c>returned-composed</c> for the composure/read. Newest fact wins, so a later slip re-opens it.
    /// </summary>
    public static bool SlipIsLive(IReadOnlyList<Fact> facts, string? wifeId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (wifeId is null)
        {
            return false;
        }

        var live = false;
        foreach (var fact in facts)
        {
            if (!fact.Args.TryGetValue("a", out var subject)
                || subject is not string who
                || !string.Equals(who, wifeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, "slipped-away", StringComparison.Ordinal))
            {
                var talk = fact.Args.TryGetValue("how", out var how)
                    && how is string howText
                    && string.Equals(howText, "talk", StringComparison.Ordinal);
                if (!talk)
                {
                    live = true;
                }
            }
            else if (string.Equals(fact.FactTypeId, "scene-close", StringComparison.Ordinal))
            {
                live = false;
            }
            else if (string.Equals(fact.FactTypeId, "returned-composed", StringComparison.Ordinal)
                || (string.Equals(fact.FactTypeId, "aftermath", StringComparison.Ordinal)
                    && fact.Args.TryGetValue("kind", out var kind)
                    && kind is string returnKind
                    && string.Equals(returnKind, "return", StringComparison.Ordinal)))
            {
                live = false;
            }
        }

        return live;
    }

    /// <summary>
    /// D-317 (operator 2026-12-11: "the actors have a belief of where others are, this may not be actually where they
    /// are"): builds the four readings from the cast and the concealment in force, using the **visible** cast. A
    /// concealed agent (the husband behind the curtain) is at the place but is not perceived by anyone outside his own
    /// cover, so he is not "an audience" and he is not "in the room" for the pair: the pair believe they are alone, and
    /// the derivation reads their side, not the truth. The pair themselves always count — the scene is theirs even when
    /// they are the ones under a cover.
    /// </summary>
    /// <param name="wifeId">The wife's agent id, or null when the cast has none.</param>
    /// <param name="otherId">The other man's agent id, or null when the cast has none.</param>
    /// <param name="husbandId">The husband's agent id, or null when the cast has none.</param>
    /// <param name="presence">The beat's presence entries (present at the scene, and concealed from whom).</param>
    /// <param name="concealment">The concealment in force at the beat.</param>
    /// <param name="locationPrivacy">The authored place's privacy (the number <c>location(agent).privacy</c> reads).</param>
    /// <param name="coverInForce">The pair share a dyad <c>cover</c> that is not <c>none</c>.</param>
    /// <param name="slippedAway">The recorded slip-away the return has not superseded.</param>
    /// <param name="publicCovered">The open encounter's frame is Public + Covered (D-549).</param>
    public static ActSituationFacts Facts(
        string? wifeId,
        string? otherId,
        string? husbandId,
        IReadOnlyList<Verification.AgentPresence> presence,
        ConcealmentState concealment,
        decimal locationPrivacy,
        bool coverInForce,
        bool slippedAway,
        bool publicCovered)
    {
        ArgumentNullException.ThrowIfNull(presence);
        ArgumentNullException.ThrowIfNull(concealment);

        var visible = new List<string>(presence.Count);
        foreach (var person in presence)
        {
            if (!person.Present)
            {
                continue;
            }

            var isParticipant = string.Equals(person.AgentId, wifeId, StringComparison.Ordinal)
                || string.Equals(person.AgentId, otherId, StringComparison.Ordinal);
            if (isParticipant || !concealment.IsConcealed(person.AgentId))
            {
                visible.Add(person.AgentId);
            }
        }

        var pairPresent = wifeId is not null
            && otherId is not null
            && visible.Contains(wifeId, StringComparer.Ordinal)
            && visible.Contains(otherId, StringComparer.Ordinal);
        var nobodyElse = pairPresent && visible.Count == 2;

        // He counts as in the room only when he is not hiding: a concealed husband is physically there but is not part
        // of the cast anyone (least of all the pair) perceives.
        var husbandPresent = husbandId is not null
            && presence.Any(person => person.Present && string.Equals(person.AgentId, husbandId, StringComparison.Ordinal))
            && !concealment.IsConcealed(husbandId);

        return new ActSituationFacts(
            CoverInForce: coverInForce,
            SlippedAway: slippedAway,
            LocationPrivacy: locationPrivacy,
            NobodyElsePresent: nobodyElse,
            HusbandPresent: husbandPresent,
            PublicCovered: publicCovered);
    }

    /// <summary>
    /// D-317: "the pair alone at their place" — the circumstance reading that makes a place Hidden, so its undress limit
    /// lifts. It is the pair's BELIEF, so only a **visible** third party at that place breaks it: a concealed watcher in
    /// the room does not, and counting him made the pair's brief read "exposed" because he was hiding in it.
    /// </summary>
    /// <param name="state">The state whose committed locations are read.</param>
    /// <param name="first">One of the pair.</param>
    /// <param name="second">The other of the pair.</param>
    public static bool PairAlone(
        DramaState state,
        string first,
        string second)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(first);
        ArgumentException.ThrowIfNullOrWhiteSpace(second);

        if (!state.Agents.TryGetValue(first, out var firstAgent)
            || !state.Agents.TryGetValue(second, out var secondAgent)
            || firstAgent.LocationId is not { } place
            || !string.Equals(firstAgent.LocationId, secondAgent.LocationId, StringComparison.Ordinal))
        {
            return false;
        }

        var inForce = ConcealmentState.InForce(state);
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.AgentId, first, StringComparison.Ordinal)
                || string.Equals(agent.AgentId, second, StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(agent.LocationId, place, StringComparison.Ordinal) && !inForce.IsConcealed(agent.AgentId))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The kind this beat is in. Never null, never a default: <see cref="ActSituationKind.Open"/> is the complement.</summary>
    public static ActSituationKind Derive(ActSituationTable table, ActSituationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(facts);

        // 1. BRIEF: the pair have made a window for themselves. A slipped-away IS the brief encounter (operator
        // 2026-12-13: "slipped-away IS BRIEF ENCOUNTER"), whether or not the room is private - the window is the point.
        if (facts.CoverInForce || facts.SlippedAway)
        {
            return ActSituationKind.Brief;
        }

        // 2. PRIVATE: a private place with only the two of them in it.
        if (facts.LocationPrivacy >= table.Private.PrivacyFloor && facts.NobodyElsePresent)
        {
            return ActSituationKind.Private;
        }

        // 3. FACADE: he is in the room, or the frozen frame is Public + Covered (D-549: a public covered act is a
        //    facade even when the husband is absent/concealed and the pair have not taken their cover fact yet).
        if (facts.HusbandPresent || facts.PublicCovered)
        {
            return ActSituationKind.Facade;
        }

        // 4. OPEN: the complement. Two people in a public place with nobody in particular watching.
        return ActSituationKind.Open;
    }

    /// <summary>The row the kind names (<see cref="ActSituationTable.Of"/>), so a caller reads the budget and the finish flag from one place.</summary>
    public static ActSituation Resolve(ActSituationTable table, ActSituationFacts facts)
        => table.Of(Derive(table, facts));
}
