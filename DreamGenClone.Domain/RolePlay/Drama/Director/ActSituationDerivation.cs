using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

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
    bool HusbandPresent);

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
    /// <summary>The kind this beat is in. Never null, never a default: <see cref="ActSituationKind.Open"/> is the complement.</summary>
    public static ActSituationKind Derive(ActSituationTable table, ActSituationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(facts);

        // 1. BRIEF: the pair have made a window for themselves.
        if (facts.CoverInForce || facts.SlippedAway)
        {
            return ActSituationKind.Brief;
        }

        // 2. PRIVATE: a private place with only the two of them in it.
        if (facts.LocationPrivacy >= table.Private.PrivacyFloor && facts.NobodyElsePresent)
        {
            return ActSituationKind.Private;
        }

        // 3. FACADE: he is in the room, so what happens happens in front of him.
        if (facts.HusbandPresent)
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
