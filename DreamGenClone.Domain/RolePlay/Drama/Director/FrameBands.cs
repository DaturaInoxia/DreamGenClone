using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>How far a place lets the pair undress (S2 place affordance).</summary>
public enum UndressLimit
{
    Full,
    Partial,
    None,
}

/// <summary>How far a sound travels from the place (S2 place affordance, the three-band vocabulary).</summary>
public enum SoundBand
{
    Quiet,
    Muffled,
    Carries,
}

/// <summary>
/// The window band: how much time the pair have before the world comes back into the room (SCENE-FRAMING A.3). Four
/// bands, not the engine's usual three, because "a few minutes" and "an hour" are different scenes; the edges are
/// 0-24 / 25-49 / 50-79 / 80-100 and are asserted against the <c>frame-opportunity-bands</c> vocabulary by a test.
/// </summary>
public enum OpportunityBand
{
    Brief,
    Some,
    Long,
    Open,
}

/// <summary>Who might arrive (S2 environment declaration).</summary>
public enum TrafficBand
{
    None,
    Low,
    High,
}

/// <summary>Whether being seen matters (S2 environment declaration).</summary>
public enum DiscretionLevel
{
    Relaxed,
    Normal,
    Critical,
}

/// <summary>How pressed the pair are, derived from the window and the world around it (never from the clock).</summary>
public enum UrgencyBand
{
    None,
    Soft,
    Pressing,
    Now,
}

/// <summary>How likely an interruption is (a description, never a probability).</summary>
public enum InterruptionBand
{
    Low,
    Moderate,
    High,
    Imminent,
}

/// <summary>What a look would see.</summary>
public enum ExposureBand
{
    Safe,
    Glimpsed,
    Seen,
}

/// <summary>How far a chosen cover lifts the place's undress limit.</summary>
public enum CoverLift
{
    None,
    Partial,
    Full,
}

/// <summary>
/// The concealment state band (S3, SCENE-FRAMING DESIGN A.3/E.2): the engine's ONE three-band partition applied to
/// <c>dyad.concealment</c> — exposed &lt;=33, partly 34-66, hidden &gt;=67. The band, not the number, is what the brief
/// prints and what the undress lift, the exposure odds and the interruption odds read.
/// </summary>
public enum ConcealmentBand
{
    Exposed,
    Partly,
    Hidden,
}

/// <summary>The vocabulary of the scene frame and the pure readings over it.</summary>
/// <remarks>
/// <para>
/// Everything here is authored ONCE and validated at load. The band names in a payload are lower-case strings
/// (<c>full</c>, <c>carries</c>, <c>brief</c>); this class is the only place that maps them to the typed values the
/// brief reads, so a payload typo is a named load failure rather than a silently different reading.
/// </para>
/// <para>
/// <b>The one partition rule.</b> The engine's three-band partition (<c>&lt;=33 / 34-66 / &gt;=67</c>) is reused for every
/// three-band reading here; opportunity is the one four-band vocabulary, authored once. Nothing in this file reads a
/// clock, a duration or randomness — the frame is a pure function of authored data and committed state.
/// </para>
/// </remarks>
public static class FrameBands
{
    // ── The authored surface and facility vocabularies ────────────────────────────────────────────────────────

    /// <summary>Every surface tag a place may declare. A tag outside this set is a load error.</summary>
    public static readonly IReadOnlyList<string> KnownSurfaces =
    [
        "wall", "floor", "bed", "seat", "table", "counter", "ledge", "bench", "sand", "grass", "water", "tree",
    ];

    /// <summary>Every facility a place may declare. A tag outside this set is a load error.</summary>
    public static readonly IReadOnlyList<string> KnownFacilities =
    [
        "water", "shower", "mirror", "blind", "lock",
    ];

    // ── The band names ────────────────────────────────────────────────────────────────────────────────────────

    public static bool TryParseUndress(string? value, out UndressLimit limit) => TryParse(value, out limit);

    public static bool TryParseSound(string? value, out SoundBand sound) => TryParse(value, out sound);

    public static bool TryParseOpportunity(string? value, out OpportunityBand band) => TryParse(value, out band);

    public static bool TryParseTraffic(string? value, out TrafficBand traffic) => TryParse(value, out traffic);

    public static bool TryParseDiscretion(string? value, out DiscretionLevel discretion) => TryParse(value, out discretion);

    private static bool TryParse<T>(string? value, out T parsed)
        where T : struct, Enum
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        // Case-insensitive enum-name match: the authored names are the payload strings ("full", "carries", "brief").
        return Enum.TryParse(value.Trim(), ignoreCase: true, out parsed) && Enum.IsDefined(parsed);
    }

    /// <summary>The payload string of a band value (the authored spelling, lower-case).</summary>
    public static string Name<T>(T value)
        where T : struct, Enum
        => value.ToString().ToLowerInvariant();

    public static string Name(UrgencyBand value) => value.ToString().ToLowerInvariant();

    public static string Name(InterruptionBand value) => value.ToString().ToLowerInvariant();

    public static string Name(ExposureBand value) => value.ToString().ToLowerInvariant();

    // ── Opportunity: the one four-band reading (A.3) ────────────────────────────────────────────────────────

    /// <summary>The four opportunity edges: the band a 0-100 window reading falls in.</summary>
    public static OpportunityBand Opportunity(decimal reading)
    {
        if (reading <= 24m)
        {
            return OpportunityBand.Brief;
        }

        if (reading <= 49m)
        {
            return OpportunityBand.Some;
        }

        return reading <= 79m ? OpportunityBand.Long : OpportunityBand.Open;
    }

    /// <summary>The lower edge of a band (its place on the 0-100 axis).</summary>
    public static decimal Floor(OpportunityBand band) => band switch
    {
        OpportunityBand.Brief => 0m,
        OpportunityBand.Some => 25m,
        OpportunityBand.Long => 50m,
        OpportunityBand.Open => 80m,
        _ => 0m,
    };

    public static OpportunityBand Narrower(OpportunityBand a, OpportunityBand b)
        => (int)a <= (int)b ? a : b;

    /// <summary>
    /// The most beats a window permits, whatever the pacing asks for. This is the ONLY place the opportunity band changes
    /// a budget, and it can only NARROW it: <c>brief</c> is the hallway (1-2 beats at any pacing), <c>some</c> still lets
    /// Normal reach its own 4-8, <c>long</c>/<c>open</c> never cap the pacing at all (32 stays reachable, so "32 beats"
    /// is a pacing claim and a 30-minute encounter is still 30 minutes).
    /// </summary>
    public static int BeatCeiling(OpportunityBand band) => band switch
    {
        OpportunityBand.Brief => 2,
        OpportunityBand.Some => 8,
        OpportunityBand.Long => 32,
        OpportunityBand.Open => 32,
        _ => 32,
    };

    /// <summary>
    /// D-226 (2026-12-07, operator: "a 2 budget is meant to be a 'quickie' urgent ... a 6 or 8 budget may start at lower
    /// rung have more slower progression"; "it short 2, medium 4, long 8"): the ACT budget the window permits. It is the
    /// primary input for the act budget - the authored ActSituation budget is the fallback when no window resolves - and
    /// it is what makes a brief a quickie and a long window a slow encounter. The acts themselves are still the state's
    /// choice (D-226 retires the band gate with it); this only bounds how many act beats the encounter may play.
    /// </summary>
    public static int ActBudget(OpportunityBand band) => band switch
    {
        OpportunityBand.Brief => 2,
        OpportunityBand.Some => 4,
        OpportunityBand.Long => 8,
        OpportunityBand.Open => 8,
        _ => 8,
    };

    // ── The cover vocabulary (8 kinds) and the lift each grants ─────────────────────────────────────────────

    /// <summary>
    /// The eight cover kinds and how far each lifts a place's undress limit. The keys and their lifts are authored here
    /// once and asserted against the pack's <c>frame-covers</c> vocabulary ("Lifts: ...") by a test, so the two cannot
    /// drift. Content writes a cover kind on a <c>cover</c> fact (S1b's <c>cover.pair.take</c> writes <c>table</c>).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, CoverLift> CoverLifts =
        new SortedDictionary<string, CoverLift>(StringComparer.Ordinal)
        {
            ["table"] = CoverLift.Partial,
            ["blanket"] = CoverLift.Partial,
            ["water"] = CoverLift.Partial,
            ["counter"] = CoverLift.Partial,
            ["curtain"] = CoverLift.Full,
            ["dark"] = CoverLift.Full,
            ["crowd"] = CoverLift.Full,
            // D-463: a room-graph pergola over the garden bench. The room graph says the path still sees the bench, so its
            // lift is partial (it is a real pair cover, not a full one).
            ["pergola"] = CoverLift.Partial,
            // D-521: a room-graph sofa/couch back. The graph's cover zone hides the lap/lower body from the room side;
            // it is a real pair cover like the pergola, not a full one.
            ["sofa"] = CoverLift.Partial,
            ["none"] = CoverLift.None,
        };

    // ── S3: the three dyad dimensions and their bands ──────────────────────────────────────────────────────────

    /// <summary>The three writable dyad state dimensions S3 adds (SCENE-FRAMING DESIGN E.2). All symmetric.</summary>
    public static readonly IReadOnlyList<string> StateDimensions =
    [
        "opportunity", "concealment", "noise",
    ];

    /// <summary>
    /// The concealment band: the engine's one three-band partition (&lt;=33 / 34-66 / &gt;=67), reused rather than
    /// re-defined (FSD §B.6, decision 2).
    /// </summary>
    public static ConcealmentBand Concealment(decimal reading)
        => reading <= 33m ? ConcealmentBand.Exposed
            : reading <= 66m ? ConcealmentBand.Partly
            : ConcealmentBand.Hidden;

    /// <summary>
    /// The noise band: the SAME three-band partition, mapped onto the place-sound vocabulary. A quiet dyad in a room
    /// that carries still reads <c>carries</c>: the place's authored sound is the floor, because a sound cannot be
    /// quieter than the room it is made in (SCENE-FRAMING DESIGN A.3).
    /// </summary>
    public static SoundBand Noise(decimal reading)
        => reading <= 33m ? SoundBand.Quiet
            : reading <= 66m ? SoundBand.Muffled
            : SoundBand.Carries;

    /// <summary>The floor reading: the louder of the dyad's noise and the place's authored sound band.</summary>
    public static SoundBand Louder(SoundBand a, SoundBand b) => (SoundBand)Math.Max((int)a, (int)b);

    /// <summary>The undress lift the concealment BAND grants: exposed lifts nothing, partly one step, hidden all the way.</summary>
    public static CoverLift LiftOf(ConcealmentBand band) => band switch
    {
        ConcealmentBand.Exposed => CoverLift.None,
        ConcealmentBand.Partly => CoverLift.Partial,
        _ => CoverLift.Full,
    };

    /// <summary>The concealment band a chosen cover kind stands for (the pre-S3 fallback reading).</summary>
    public static ConcealmentBand BandOf(CoverLift lift) => lift switch
    {
        CoverLift.None => ConcealmentBand.Exposed,
        CoverLift.Partial => ConcealmentBand.Partly,
        _ => ConcealmentBand.Hidden,
    };

    /// <summary>The lift a recorded cover kind grants; an unknown kind lifts nothing (and the vocabulary test says so).</summary>
    public static CoverLift LiftOf(string? coverKind)
        => coverKind is not null && CoverLifts.TryGetValue(coverKind, out var lift) ? lift : CoverLift.None;

    /// <summary>The undress limit after the cover's lift. A cover can only ever raise it, never lower it.</summary>
    public static UndressLimit Lift(UndressLimit limit, CoverLift lift)
    {
        var value = (int)limit;
        return (UndressLimit)Math.Clamp(value - (int)lift, (int)UndressLimit.Full, (int)UndressLimit.None);
    }

    // ── Audibility ───────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Audibility is the place's sound band shifted one step louder by a loud beat (rung 4+). S2 has no
    /// <c>dyad.noise</c> dimension (that is S3), so this is the static half of the reading and is stated as such in the
    /// brief; the ambient shift (a loud room HIDES sound) has no shipped place to be exercised in yet.
    /// </summary>
    public static SoundBand Audibility(SoundBand place, int rung)
    {
        if (rung < 4)
        {
            return place;
        }

        return place == SoundBand.Quiet ? SoundBand.Muffled
            : place == SoundBand.Muffled ? SoundBand.Carries
            : SoundBand.Carries;
    }

    /// <summary>
    /// S3: audibility is the dyad's noise band floored by the place's authored sound — a loud room HIDES sound, and a
    /// quiet room cannot hide the noise the pair themselves make. When the dimension is absent (a legacy session, a
    /// fixture, a pair that was never seeded) the S2 reading is kept exactly: the place shifted one band by a hot beat.
    /// </summary>
    public static SoundBand Audibility(SoundBand place, decimal? noiseReading, int rung)
        => noiseReading is { } noise ? Louder(place, Noise(noise)) : Audibility(place, rung);

    /// <summary>The three-band partition, ranked: quiet 0, muffled 1, carries 2.</summary>
    public static int Rank(SoundBand band) => (int)band;

    // ── Act, position and finish hosting ─────────────────────────────────────────────────────────────────────

    /// <summary>The five act families the finish system models (FINISH-SYSTEM-DESIGN B.2).</summary>
    public static readonly IReadOnlyList<string> ActFamilies =
    [
        "clothed", "grinding", "manual", "oral", "penetrative",
    ];

    /// <summary>
    /// Whether the place can host an act. The clothed/grinding/manual/oral families need no furniture, which is why the
    /// operator's hallway handjob is possible in a corridor; penetrative needs something to be against or on AND an
    /// undress limit that permits it.
    /// </summary>
    public static bool Hosts(LocationDefinition place, UndressLimit limit, string actFamily)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentException.ThrowIfNullOrWhiteSpace(actFamily);

        if (string.Equals(actFamily, "penetrative", StringComparison.Ordinal))
        {
            return limit != UndressLimit.None && HasAny(place.Surfaces, PenetrativeSurfaces);
        }

        return ActFamilies.Contains(actFamily, StringComparer.Ordinal);
    }

    private static readonly string[] PenetrativeSurfaces =
    [
        "bed", "wall", "seat", "ledge", "floor", "table", "counter", "bench",
    ];

    /// <summary>
    /// One position's surface requirement, the acts it hosts, who drives it and the short phrase the act contract prints
    /// (2026-12-02, THE STAGING IS DATA). The acts are the pack's own; the surfaces, the control and the phrase are
    /// authored here, because the pack states where the body has to be for the finish system but not for an act beat.
    /// </summary>
    public sealed record PositionRule(
        string Key,
        IReadOnlyList<string> HostedActs,
        IReadOnlyList<string> Surfaces,
        /// <summary><c>her</c>, <c>him</c> or <c>either</c> — who sets the rhythm in this position.</summary>
        string Control,
        /// <summary>The phrase a beat contract prints ("astride him, facing him").</summary>
        string Hint,
        /// <summary>
        /// The intimacy CODES this position is honest for, when the family is too coarse to tell them apart. Null means
        /// every code in <see cref="HostedActs"/>. D-293 (2026-12-10, session <c>b7ed8b7b</c> step 18): the oral family
        /// (5a/5b/6a) is three different contacts, and the table used to stage a MUTUAL oral act (6a) in "Seated Braced"
        /// — him in front of her, one mouth only — because the position merely listed the family "oral". The writer
        /// followed the act's own body ("both of them on their sides"), the hard Staged: clause refused it for three
        /// attempts and the step failed. 6a is only honest in the one mutual position; 5a (him on her) is one-way.
        /// </summary>
        IReadOnlyList<string>? HostedCodes = null,
        /// <summary>
        /// Whether this row is one of the pack's 25 finish positions. D-285 added "Seated Braced" for an ACT's own body
        /// variant ("on her back or braced against him"); it is a staging position, not a finish move, so it is not in
        /// the pack's <c>finish-positions</c> vocabulary. D-293 makes that exception explicit: the pin checks the 25
        /// finish positions against the pack, and a staging-only row must carry <see cref="HostedCodes"/>.
        /// </summary>
        bool FinishPosition = true);

    /// <summary>
    /// The 25 positions and what the body needs to be on or against for each. The ACTS are the pack's own
    /// (<c>FinishOptionMetadata</c> -&gt; the <c>finish-positions</c> vocabulary); the SURFACES are authored here because
    /// no shipped entry states where a position can happen. A test asserts the key set and every act list against the
    /// pack's vocabulary, so a new position cannot be added to the pack without this table being updated.
    /// </summary>
    public static readonly IReadOnlyList<PositionRule> Positions =
    [
        new("Missionary", ["penetrative", "manual", "grinding"], ["bed", "floor", "seat"], "either",
            "on her back, him over her or beside her"),
        // D-285 (2026-12-09, session a3290526 step 9): the manual act's own body says "on her back OR braced against
        // him"; the staging only offered the bed version and the writer staged the bench (she sits braced, he kneels in
        // front) - a valid reading of the act that the hard Staged: clause then refused for three attempts. The bench
        // version is a position of its own: it is chosen only where the place has a bench and the act's body names the
        // braced variant.
        new("Seated Braced", ["manual", "oral"], ["bench"], "either",
            "seated and braced back on the bench, him in front of her between her knees",
            HostedCodes: ["3b"],
            FinishPosition: false),
        new("At His Hip", ["manual"], ["bed", "floor", "seat", "bench"], "her",
            "she sits or kneels at his hip",
            HostedCodes: ["3a"],
            FinishPosition: false),
        new("Standing Close", ["manual"], ["wall", "floor", "counter", "bar", "table"], "her",
            "standing close beside him behind the cover, her hand low between them",
            HostedCodes: ["3a"],
            FinishPosition: false),
        new("Doggy Style", ["penetrative", "manual"], ["bed", "floor"], "him", "on her hands and knees"),
        new("Cowgirl", ["penetrative", "grinding"], ["bed", "seat", "floor"], "her", "astride him, facing him"),
        new("Reverse Cowgirl", ["penetrative"], ["bed", "seat"], "her", "astride him with her back to him"),
        new("Spooning", ["penetrative", "manual", "grinding"], ["bed", "floor"], "either",
            "on their sides, him behind her"),
        new("Lotus", ["penetrative", "grinding"], ["seat", "bed", "floor"], "either",
            "in his lap, face to face, her legs around him"),
        new("Standing", ["penetrative", "grinding", "manual"], ["wall", "floor"], "him",
            "standing, one of them against something solid"),
        new("Scissors", ["penetrative", "grinding", "manual"], ["bed", "floor"], "either",
            "on their sides, legs scissored together"),
        new("Piledriver", ["penetrative"], ["bed"], "him", "legs folded back over her"),
        // D-527 (session f17bcda1 step 8, 2026-12-23): act.oral.her's own body says "she is on her back, her hips
        // lifted to his mouth, her knees over his shoulders"; with only Face-Sitting ("seated over his mouth") hosting
        // 5a, ActStaging contradicted the act's mechanics.
        new("On Her Back (Oral)", ["oral"], ["bed", "seat", "floor"], "him",
            "on her back, her hips lifted to his mouth, her knees over his shoulders",
            HostedCodes: ["5a"],
            FinishPosition: false),
        new("Face-Sitting", ["oral"], ["bed", "seat", "floor"], "her", "seated over his mouth",
            HostedCodes: ["5a"]),
        new("Side-by-Side (Face to Face)", ["penetrative", "manual", "grinding"], ["bed", "floor"], "either",
            "face to face on their sides"),
        new("Seated Lap", ["penetrative", "grinding", "manual"], ["seat"], "her",
            "in his lap in the chair, facing him"),
        new("Against the Wall", ["penetrative", "grinding", "manual"], ["wall"], "him", "pressed against the wall"),
        new("Over the Edge", ["penetrative", "manual"], ["bed", "table", "counter", "ledge"], "him",
            "bent over the edge of the furniture"),
        new("Butterfly (Legs Raised)", ["penetrative"], ["bed"], "him", "legs up at the edge of the bed"),
        new("Bridge", ["penetrative"], ["bed"], "him", "arched up off the surface"),
        new("Prone Bone", ["penetrative"], ["bed", "floor"], "him", "flat on her front under his weight"),
        new("Wheelbarrow", ["penetrative"], ["floor"], "him", "held up on her hands"),
        new("Amazon", ["penetrative", "grinding"], ["bed", "floor"], "her", "above him over his raised knees"),
        new("Chair Straddle", ["penetrative", "grinding", "manual"], ["seat"], "her",
            "straddling him in the chair, facing him or facing away"),
        new("Kneeling Behind", ["penetrative", "manual"], ["bed", "floor"], "him",
            "kneeling, her back against his chest"),
        new("Standing Rear Entry", ["penetrative", "manual"], ["wall", "floor"], "him",
            "standing, bent forward for him"),
        new("Cradle", ["penetrative", "manual"], ["bed", "seat"], "him", "hips lifted into his lap"),
        new("69 (Mutual Oral)", ["oral"], ["bed", "floor", "seat"], "either", "reversed, mouth to mouth",
            HostedCodes: ["6a"]),
        new("Suspended (Lifted)", ["penetrative"], ["floor", "wall"], "him", "lifted off her feet, legs around him"),
    ];

    /// <summary>
    /// The finish locations that land INSIDE her body (his <c>Creampie</c> and her <c>Inside Her</c>).
    /// <para>
    /// THE AFTERMATH IS PART OF THE EROTICISM (2026-11-30, operator: *"that is part of erotism"*). This class used to be
    /// refused in a place with no water and privacy &lt; 67, on the argument that there is no way to clean up afterwards.
    /// That is a taste rule masquerading as a physical one, and it removed the single most charged version of the moment
    /// — the risky, improvised inside finish in a public place. The place now refuses an inside finish only when NOTHING
    /// can come off there (<see cref="UndressLimit.None"/>), which is a fact about the room, not about taste.
    /// </para>
    /// </summary>
    public static readonly IReadOnlyList<string> InsideFinishLocations =
    [
        "Creampie", "Inside Her",
    ];

    /// <summary>The finish locations that land on bare skin the place's undress limit must permit.</summary>
    public static readonly IReadOnlyList<string> SkinFinishLocations =
    [
        "On Pussy", "On Thighs", "On Ass", "On Stomach", "On Tits",
    ];

    /// <summary>
    /// Whether the place can host a finish location, and why not when it cannot.
    /// <para>
    /// THE PLACE ONLY KNOWS ABOUT POSTURE (2026-11-30, operator: *"no reason why needs to be undressed either, can have pants
    /// down, dress hiked up, i am not seeing the correlation"*). Earlier rules — "an inside finish needs water or privacy",
    /// then "an inside finish needs her undressed" — were taste and a garment count, not physics: a creampie needs ACCESS,
    /// and the act that leads to it already has it (pants down, a dress hiked up, nothing taken off). The rule now says only
    /// what a room can actually refuse: a landing that needs her LYING DOWN needs somewhere to lie. Everything else is the
    /// act's own doing, her limits, and his.
    /// </para>
    /// </summary>
    public static bool HostsFinish(LocationDefinition place, UndressLimit limit, string location, out string? reason)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);

        _ = limit;     // the undress limit drives the NUDITY clause; it never decides a landing.
        _ = location;  // no landing is refused here — see the summary below.

        // THE PLACE DOES NOT DECIDE WHERE HE COMES (2026-11-30, operator: *"she could just pull her shirt down and say 'come
        // on my tits' totally in bounds, i dont want to restrict the creativity"*). Every rule this method used to carry was
        // a taste or a garment count dressed as physics: water/privacy for an inside finish, "undressed" for one on her skin,
        // a surface for one on her back. None of them survives the fiction — a shirt pulled down, a skirt hiked up, a wall, a
        // counter, the floor. What makes a landing plausible is the ACT that leads to it (a mouth, a hand, penetration), her
        // limits, and his control; the place contributes NUDITY, SOUND and SIGHTLINE to the writer, and nothing to the choice.
        reason = null;
        return true;
    }



    public static bool HasAny(IReadOnlyList<string>? values, IReadOnlyList<string> wanted)
    {
        if (values is null)
        {
            return false;
        }

        foreach (var value in values)
        {
            if (wanted.Contains(value, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The word a set of allowed values is rendered with in the writer's language.</summary>
    public static string List(IReadOnlyList<string> values, string whenEmpty)
        => values.Count == 0 ? whenEmpty : string.Join(", ", values);
}
