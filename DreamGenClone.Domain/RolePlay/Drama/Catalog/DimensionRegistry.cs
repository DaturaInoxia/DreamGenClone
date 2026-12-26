namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>What an <c>add</c>/<c>set</c> effect does at a dimension bound (DATA-MODEL 3.2 <c>DimensionDefinition.overflow</c>).</summary>
public enum Overflow
{
    Clamp,
    Reject,
}

/// <summary>B-170 DATA-MODEL 3.2: the numeric contract of one dimension (bounds, commit precision, overflow behavior).</summary>
public sealed record NumericSpec(decimal Min, decimal Max, int Precision, Overflow Overflow);

/// <summary>B-170 DATA-MODEL section 5.1 / B-193 section 3: the S2 dimension registry (path -> type + rights).</summary>
public static class DimensionRegistry
{
    // Agent dimensions (all Number).
    private static readonly HashSet<string> AgentDims = new(StringComparer.Ordinal)
    {
        "need.attention", "need.intimacy", "need.sexual", "need.validation", "need.novelty", "need.security",
        "disposition.warmth", "disposition.impulseControl", "disposition.assertiveness", "disposition.selfRegard",
        "disposition.conscience", "disposition.guiltProneness", "disposition.discretion", "disposition.riskTolerance",
        "disposition.attentiveness", "disposition.perceptiveness", "disposition.jealousy", "disposition.exhibitionism",
        "disposition.voyeurism", "disposition.compersion", "disposition.receptivity", "disposition.boundaryFirmness",
        "disposition.attachment", "disposition.possessiveness", "disposition.sociability", "disposition.manipulativeness",
        // HUSBAND-DISPOSITION (2026-11-21): the two husband-side readings of an arrangement he enables. `humiliation` is
        // how much being degraded arouses him (0-25 none, 26-55 mild, 56-100 extreme); `encouragement` is how actively
        // he wants it to happen rather than merely not minding. Both are ordinary 0-100 dispositions: genesis samples
        // them from the husband presets, and the facilitate/humiliate beats read them and can move them.
        "disposition.humiliation", "disposition.encouragement",
        // HUSBAND-KNOWLEDGE (2026-11-23): the acceptance ladder's number. Effect-only: the commit-stage pass moves it along
        // evidence (unaware -> suspects -> knows-shocked -> tolerates -> accepts -> encourages -> arranges), capped by his
        // jealousy/compersion. Genesis seeds 0; no content effect or drift moves it behind the mechanism's back.
        "disposition.acceptance",
        // AWAKENING COMPLETE (2026-11-23): theme 5's three missing readings. `standards` is her SELECTIVITY in a partner
        // (high = only certain men, low = anyone); `need.climax` is her need to come; `need.toGive` is her need to make a
        // man come. All three are ordinary 0-100 numbers: genesis samples them from the wife presets (the transformation
        // has somewhere to go), and the awakening drift and the wife-reawakening acts read and move them. They do not
        // drift: the permanent move is the commit-stage AwakeningDrift pass, not a time-based rate.
        "disposition.standards", "need.climax", "need.toGive",
        "drive.pursuit", "drive.persistence", "sex.libido",
        // FINISH-SYSTEM-DESIGN B.1 / H.2: the body and technique attributes. Ten are the numeric twins of the
        // descriptive physical-attribute fields (one mapping, PhysicalAttributesMapping); oversensitivity is written by
        // effects and drift (it is a state, not a body property); lastFinishIntensity is the one-number memory of the
        // last finish (decision 17). The body ten are genesis-only by content policy (see DimensionDefinitionConverter).
        "sex.stamina", "sex.recovery", "sex.ejaculationIntensity", "sex.sensitivity", "sex.lubrication",
        "sex.orgasmicCapacity", "sex.endowmentLength", "sex.endowmentGirth", "sex.oralSkill",
        "sex.sexualConfidence", "sex.vaginocervicalResponsiveness",
        "memory.lastFinishIntensity",
        "appeal",
        "affect.arousal", "affect.guilt", "affect.thrill", "affect.tension", "affect.jealousy", "affect.intoxication", "affect.confidence",
        "affect.oversensitivity",
        // D-583: the pull toward the risky, out-of-sight moment. cover.pair.take's interest reads it; the wife presets
        // range it (the uninhibited wife high), so the beat is character-driven rather than a passive stat read.
        "affect.venturesome",
        "circ.financialDependence", "circ.workLoad",
        // NEGLECT-CRACK (2026-11-22): the running measure of how long she has been present while the man who is supposed
        // to be with her attended to something else. It is NOT a disposition: it accrues in the beat, decays when he
        // attends, and the crossing gate reads it (see BeatBookkeeping and the resistance gate). Seeded 0 by genesis.
        "need.attentionDeficit",
        // REFUSAL-WEAR (2026-11-22): the afterglow of an advance she refused — the part of the tension/thrill/arousal
        // bump that has not decayed yet. It is a bookkeeping number, not a mood: genesis seeds it 0, BeatBookkeeping
        // raises it by the amount the refusal actually added (clamp-aware) and gives exactly that amount back over the
        // following beats, so a bad night cannot permanently erode her base affect.
        "refusalBump",
        // THE CHEATING GRADIENT (2026-11-23): the highest betrayal weight she has actually committed, 0-100, maintained by
        // the commit-stage BetrayalPass. It is the one number her self-justification threshold, her confession, his
        // discovery and the arc's consummation milestone read. Effect-only: no content, drift rule or genesis seed moves
        // it behind the mechanism's back (genesis writes the 0 start).
        "betrayalGravity",
    };

    // Dyad dimensions (all Number).
    private static readonly HashSet<string> DyadDims = new(StringComparer.Ordinal)
    {
        "trust", "closeness", "attraction", "resentment", "power", "commitment", "love", "respect", "rivalry",
        "familiarity", "access", "friction", "stakes",
        "peakFinishIntensity",
        // SCENE-FRAMING-DESIGN E.2 (S3): the frame's dynamic half. Three per-pair state readings, all symmetric:
        // the window, the cover and the sound the pair themselves make.
        "opportunity", "concealment", "noise",
        // REFUSAL-WEAR (2026-11-22): the pair's accumulated "she has refused him and he kept coming back". +6 on every
        // refused advance, x0.85 on every beat that refuses nothing, and the crossing gate adds up to +0.45 of it.
        // Symmetric because it describes the pair, not a direction of the pair.
        "refusalWear",
    };

    /// <summary>
    /// DATA-MODEL 4.2: the symmetric dyad dimensions. They are stored under the ordinal-sorted pair key, so a
    /// read must resolve them by that key rather than by the requested direction (<c>StateCelView.DyadDimension</c>),
    /// and a WRITE must canonicalize to that key too (<c>CelEffects.ResolveTarget</c>) or a finish with `a` sorting after
    /// `b` writes a value the ordered-first read never sees (FINISH-SYSTEM-DESIGN B.1.2's symmetric write rule).
    /// This is the one list; <c>GenesisDimensions.SymmetricDyadDimensions</c> aliases it.
    /// </summary>
    public static readonly IReadOnlyList<string> SymmetricDyadDimensions = new[]
    {
        "familiarity", "access", "friction", "stakes", "peakFinishIntensity",
        // S3 (SCENE-FRAMING DESIGN E.2): the three frame dimensions are symmetric — a window or a cover belongs to the
        // PAIR, not to one direction of the pair, so both reads and writes canonicalise to the ordinal-sorted key.
        "opportunity", "concealment", "noise",
        // REFUSAL-WEAR (2026-11-22): the wear belongs to the pair (her refusals of HIM), so both reads and writes
        // canonicalise to the ordinal-sorted key; a per-direction value would make the gate read a stale mirror.
        "refusalWear",
    };

    /// <summary>True when <paramref name="dimension"/> is a symmetric dyad dimension (DATA-MODEL 4.2).</summary>
    public static bool IsSymmetricDyadDimension(string dimension)
        => SymmetricDyadDimensions.Contains(dimension, StringComparer.Ordinal);

    /// <summary>Roots whose paths are read-only (world.clock.*, session.*) — V-010.</summary>
    public static bool IsReadOnlyRoot(string root)
        => root is "world" or "session";

    /// <summary>Roots that are only valid inside Storylet interest — V-003.</summary>
    public static bool IsInterestOnlyRoot(string root) => root == "recent";

    /// <summary>Roots that are only valid inside arc recognizers and closing storylets — V-003.</summary>
    public static bool IsRecognizerOnlyRoot(string root) => root == "arc";

    /// <summary>Resolves a root + dimension path to its type, or returns null when the path is unknown (V-001).</summary>
    public static CelType? Resolve(string root, IReadOnlyList<string> members)
    {
        var path = string.Join('.', members);
        return root switch
        {
            "agent" => AgentDims.Contains(path) ? CelType.Number : null,
            "dyad" => DyadDims.Contains(path) ? CelType.Number : null,
            "couple" => path == "intimacy.type" ? CelType.Enum : path is "intimacy.frequency" or "intimacy.variety" or "intimacy.initiativeBalance" or "intimacy.satisfaction" ? CelType.Number : null,
            "reason" => path is "progress" ? CelType.Number : path is "active" ? CelType.Bool : null,
            "belief" => path is "confidence" or "level" ? CelType.Number : path is "value" ? CelType.Bool : null,
            "location" => path == "privacy" ? CelType.Number : path == "water" ? CelType.Bool : null,
            // FINISH-SYSTEM-DESIGN B.1.1 (decision 10): the scene identity is DERIVED, not stored —
            // world.scene.number is count(fact('scene-open')) evaluated at read time by CelEvaluator.EvaluateWorld.
            // It is listed here so V-001 accepts the path under the read-only `world` root; it has no
            // DimensionDefinition payload, no DramaState field and no delta case, so nothing can desynchronise.
            "world" => path is "clock.minute" or "clock.hour" or "clock.day" or "scene.number" ? CelType.Number : null,
            "session" => path is "crossingPropensityScale" or "tendencyInfluence" ? CelType.Number : null,
            "cast" => path == "role" ? CelType.Object : null,
            "recent" => path == "tension" ? CelType.Number : path == "tag" ? CelType.Bool : null,
            "arc" => path == "milestone.achieved" ? CelType.Bool : null,
            _ => null,
        };
    }

    /// <summary>
    /// The numeric contract for a path that an <c>set</c>/<c>add</c> effect may write, or null when the path is not a
    /// writable number (V-010 read-only roots, and non-numeric paths, resolve to null). S2 seeds every writable number
    /// to 0-100, precision 2, overflow Clamp.
    /// </summary>
    public static NumericSpec? ResolveNumericSpec(string root, IReadOnlyList<string> members)
    {
        var path = string.Join('.', members);
        var writable = root switch
        {
            "agent" => AgentDims.Contains(path),
            "dyad" => DyadDims.Contains(path),
            "couple" => path is "intimacy.frequency" or "intimacy.variety" or "intimacy.initiativeBalance" or "intimacy.satisfaction",
            "reason" => path == "progress",
            "location" => path == "privacy",
            _ => false,
        };

        return writable ? new NumericSpec(0m, 100m, 2, Overflow.Clamp) : null;
    }
}

/// <summary>The type of a resolved CEL path or literal.</summary>
public enum CelType
{
    Number,
    Bool,
    String,
    Enum,
    List,
    Object,
}
