using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-7 (G): the <c>DimensionDefinition</c> entries (CONTENT-S2 section 3.9) for every writable number in the S2
/// dimension registry (B-170 DATA-MODEL 5.1, B-193 section 3). Each is 0-100, precision 2, clamped, writable by effects,
/// drift and genesis. The label and help are what the guided editor shows beside the value.
/// </summary>
public static class DimensionDefinitionConverter
{
    private static readonly string[] AgentDims =
    [
        "need.attention", "need.intimacy", "need.sexual", "need.validation", "need.novelty", "need.security",
        "disposition.warmth", "disposition.impulseControl", "disposition.assertiveness", "disposition.selfRegard",
        "disposition.conscience", "disposition.guiltProneness", "disposition.discretion", "disposition.riskTolerance",
        "disposition.attentiveness", "disposition.perceptiveness", "disposition.jealousy", "disposition.exhibitionism",
        "disposition.voyeurism", "disposition.compersion", "disposition.receptivity", "disposition.boundaryFirmness",
        "disposition.attachment", "disposition.possessiveness", "disposition.sociability", "disposition.manipulativeness",
        // HUSBAND-DISPOSITION (2026-11-21): the two husband-side readings of an arrangement he enables. The labels and
        // the band help are what the guided editor shows beside the sampled value (HusbandHelp below).
        "disposition.humiliation", "disposition.encouragement",
        // HUSBAND-KNOWLEDGE (2026-11-23): the acceptance ladder. Effect-only (the commit-stage pass is its only writer,
        // genesis seeds 0); its seven bands are stated in AcceptanceHelp below.
        "disposition.acceptance",
        // AWAKENING COMPLETE (2026-11-23): theme 5's three missing dimensions. Genesis samples them from the wife presets,
        // the commit-stage AwakeningDrift pass moves them permanently, and the wife-reawakening acts gate on them. Their
        // three-band readings are stated in AwakeningHelp below, exactly as the acts read them.
        "disposition.standards", "need.climax", "need.toGive",
        "drive.pursuit", "drive.persistence", "sex.libido",
        // ARCHITECTURE-V2 10.1: how attractive the character is to others; a personality preset authors the range and
        // the directional attraction seed reads it as the target of every dyad.
        "appeal",
        "affect.arousal", "affect.guilt", "affect.thrill", "affect.tension", "affect.jealousy", "affect.intoxication",
        "affect.confidence", "circ.financialDependence", "circ.workLoad",
        // FINISH-SYSTEM-DESIGN B.1 / H.2: the body and technique attributes, the state that makes her stop, and the
        // one-number memory of the last finish. See BodyDims / StateDims below for their write sets.
        "sex.stamina", "sex.recovery", "sex.ejaculationIntensity", "sex.sensitivity", "sex.lubrication",
        "sex.orgasmicCapacity", "sex.endowmentLength", "sex.endowmentGirth", "sex.oralSkill",
        "sex.sexualConfidence", "sex.vaginocervicalResponsiveness",
        "affect.oversensitivity",
        "memory.lastFinishIntensity",
        // REFUSAL-WEAR / NEGLECT-CRACK (2026-11-22): the two engine bookkeeping numbers. They are EFFECT-ONLY (the
        // beat bookkeeping pass is their only writer — genesis seeds the 0 start), so no content effect, drift rule or
        // genesis sampling can move them behind the mechanism's back.
        "need.attentionDeficit", "refusalBump",
        // THE CHEATING GRADIENT (2026-11-23): the highest betrayal weight she has committed. EFFECT-ONLY — the commit-stage
        // BetrayalPass is its only writer (genesis seeds the 0 start), so no content effect or drift can lower or raise
        // what the night has established behind the confession's back.
        "betrayalGravity",
    ];

    private static readonly string[] DyadDims =
    [
        "trust", "closeness", "attraction", "resentment", "power", "commitment", "love", "respect", "rivalry",
        "familiarity", "access", "friction", "stakes",
        "peakFinishIntensity",
        // SCENE-FRAMING-DESIGN E.2 (S3): the frame's dynamic half. Three symmetric 0-100 state dimensions, written by
        // the frame.* beats (and, for noise only, by a drift rule).
        "opportunity", "concealment", "noise",
        // REFUSAL-WEAR (2026-11-22): the pair's wear, written only by the beat bookkeeping pass (effect-only).
        "refusalWear",
    ];

    /// <summary>
    /// The dimensions that are BODY PROPERTIES rather than moods: genesis is their only writer (FINISH-SYSTEM-DESIGN B.1's
    /// "writableBy: ["Genesis"] only for the body attributes is load-bearing"). A future effect or drift that could move
    /// one would stop the number describing the string the writer reads (G.5), so the payload refuses it by declaration.
    /// </summary>
    private static readonly HashSet<string> GenesisOnly = new(StringComparer.Ordinal)
    {
        "sex.stamina", "sex.recovery", "sex.ejaculationIntensity", "sex.sensitivity", "sex.lubrication",
        "sex.orgasmicCapacity", "sex.endowmentLength", "sex.endowmentGirth", "sex.oralSkill",
        "sex.sexualConfidence", "sex.vaginocervicalResponsiveness",
    };

    /// <summary>
    /// The derived memory numbers: the finish effect is their only writer (decision 17 — no drift, no summary job).
    /// </summary>
    private static readonly HashSet<string> EffectOnly = new(StringComparer.Ordinal)
    {
        "memory.lastFinishIntensity", "peakFinishIntensity",
        // REFUSAL-WEAR / NEGLECT-CRACK (2026-11-22): written by the beat bookkeeping pass, never by content, drift or
        // genesis sampling. Genesis writes the 0 start through the state builder's seed defaults, so the write set here
        // is Effect only and the guided editor says so.
        "need.attentionDeficit", "refusalBump", "refusalWear",
        // HUSBAND-KNOWLEDGE (2026-11-23): the ladder is engine bookkeeping — the commit-stage acceptance pass is its only
        // writer (genesis seeds the 0 start), so no content effect or drift can move what he knows.
        "disposition.acceptance",
        // THE CHEATING GRADIENT (2026-11-23): the highest betrayal weight she has committed, written only by the
        // commit-stage BetrayalPass (genesis seeds 0). The self-justification threshold, the confession and the discovery
        // read it, so nothing else may move it.
        "betrayalGravity",
    };

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(AgentDims.Length + DyadDims.Length + 6);
        foreach (var path in AgentDims)
        {
            entries.Add(Definition("agent." + path, path, DimensionOwner.Agent, symmetric: false));
        }

        foreach (var path in DyadDims)
        {
            // S3 (SCENE-FRAMING DESIGN E.2): the three frame dimensions ARE symmetric — a window or a cover belongs to the
            // pair, not to one direction of it — so the payload says so. The five older dyad entries whose payload still
            // says symmetric:false are left untouched: their canonicalisation has always come from
            // DimensionRegistry.SymmetricDyadDimensions, not from this informational field, and rewriting them would be
            // diff noise outside this task.
            var symmetric = path is "opportunity" or "concealment" or "noise"
                // REFUSAL-WEAR (2026-11-22): the wear is the pair's, so the payload agrees with the registry's
                // symmetric list (a read and a write must land on the same ordinal-sorted key).
                or "refusalWear";
            entries.Add(Definition("dyad." + path, path, DimensionOwner.Dyad, symmetric));
        }

        foreach (var path in new[] { "intimacy.frequency", "intimacy.variety", "intimacy.initiativeBalance", "intimacy.satisfaction" })
        {
            entries.Add(Definition("couple." + path, path, DimensionOwner.Couple, symmetric: true));
        }

        entries.Add(Definition("location.privacy", "privacy", DimensionOwner.Location, symmetric: false));
        foreach (var path in new[] { "clock.minute", "clock.hour", "clock.day" })
        {
            entries.Add(Definition("world." + path, path, DimensionOwner.World, symmetric: false));
        }

        foreach (var path in new[] { "crossingPropensityScale", "tendencyInfluence" })
        {
            entries.Add(Definition("session." + path, path, DimensionOwner.Session, symmetric: true));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Definition(string fullPath, string path, DimensionOwner owner, bool symmetric)
    {
        var frameLabel = FrameLabel(path);
        var husbandLabel = HusbandLabel(path);
        var bookkeepingLabel = BookkeepingLabel(path);
        var awakeningLabel = AwakeningLabel(path);
        // No `??` chain: the architecture guard (RolePlayNoFallbackGuardTests) forbids fallbacks in the Drama folders, and
        // a label precedence is an explicit choice, not a silent default.
        string label;
        if (frameLabel is not null)
        {
            label = frameLabel;
        }
        else if (husbandLabel is not null)
        {
            label = husbandLabel;
        }
        else if (bookkeepingLabel is not null)
        {
            label = bookkeepingLabel;
        }
        else if (awakeningLabel is not null)
        {
            label = awakeningLabel;
        }
        else
        {
            label = Humanize(path);
        }
        // ARCHITECTURE-V2 10.1(i): appeal is fixed at genesis; no drift rule may write it. Every other number keeps the
        // standard Effect/Drift/Genesis write set, except the body attributes (genesis only, FINISH-SYSTEM-DESIGN B.1)
        // and the two derived memory numbers (the finish effect only, decision 17).
        // S3 (SCENE-FRAMING-DESIGN E.2): the frame dimensions are EFFECT-ONLY, except noise which also drifts. Opportunity
        // and concealment must not drift — a window that moved on its own would be a timer, and a cover that faded without
        // an event would relieve the pair of the failure the design exists to make survivable.
        var writable = string.Equals(fullPath, "agent.appeal", StringComparison.Ordinal)
            ? new[] { WriteContext.Effect, WriteContext.Genesis }
            : GenesisOnly.Contains(path)
                ? new[] { WriteContext.Genesis }
                : EffectOnly.Contains(path)
                    ? new[] { WriteContext.Effect }
                    : owner == DimensionOwner.Dyad && string.Equals(path, "opportunity", StringComparison.Ordinal)
                        ? new[] { WriteContext.Effect }
                        : owner == DimensionOwner.Dyad && string.Equals(path, "concealment", StringComparison.Ordinal)
                            ? new[] { WriteContext.Effect }
                            : owner == DimensionOwner.Dyad && string.Equals(path, "noise", StringComparison.Ordinal)
                                ? new[] { WriteContext.Effect, WriteContext.Drift }
                                : new[] { WriteContext.Effect, WriteContext.Drift, WriteContext.Genesis };
        var frameHelp = FrameHelp(path);
        var husbandHelp = HusbandHelp(path);
        var bookkeepingHelp = BookkeepingHelp(path);
        var awakeningHelp = AwakeningHelp(path);
        string help;
        if (frameHelp is not null)
        {
            help = frameHelp;
        }
        else if (husbandHelp is not null)
        {
            help = husbandHelp;
        }
        else if (bookkeepingHelp is not null)
        {
            help = bookkeepingHelp;
        }
        else if (awakeningHelp is not null)
        {
            help = awakeningHelp;
        }
        else
        {
            help = $"How much {label.ToLowerInvariant()} is in play, from 0 (not at all) to 100 (as much as it gets).";
        }
        var payload = new DimensionDefinition(
            Path: fullPath,
            Owner: owner,
            Type: DimensionType.Number,
            Min: 0m,
            Max: 100m,
            Precision: 2,
            EnumValues: null,
            Symmetric: symmetric,
            Overflow: Overflow.Clamp,
            WritableBy: writable,
            Label: label,
            Help: help,
            Example: "50");

        return new ContentPackEntry(
            CatalogKinds.DimensionDefinition,
            fullPath,
            "Global",
            label,
            $"The {owner} dimension '{fullPath}'.",
            MigrationCommon.Source(new SourceItem("generated", "DATA-MODEL.md", "section 5.1 " + fullPath)),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>The three frame dimensions read better by their own names than by the generic humanised path.</summary>
    private static string? FrameLabel(string path) => path switch
    {
        "opportunity" => "The window",
        "concealment" => "Cover",
        "noise" => "Noise",
        _ => null,
    };

    /// <summary>REFUSAL-WEAR / NEGLECT-CRACK (2026-11-22): the bookkeeping numbers read by their own names.</summary>
    private static string? BookkeepingLabel(string path) => path switch
    {
        "refusalWear" => "Wear",
        "need.attentionDeficit" => "Attention deficit",
        "refusalBump" => "Refusal afterglow",
        "betrayalGravity" => "Betrayal gravity",
        _ => null,
    };

    /// <summary>The two husband-disposition dimensions read better by their own names than by the humanised path.</summary>
    private static string? HusbandLabel(string path) => path switch
    {
        "disposition.humiliation" => "Humiliation",
        "disposition.encouragement" => "Encouragement",
        "disposition.acceptance" => "Acceptance",
        _ => null,
    };

    /// <summary>
    /// AWAKENING COMPLETE (2026-11-23): theme 5's three missing readings by their own names. "Standards" is her
    /// selectivity, not a moral judgement, and the two needs say whose pleasure they are for.
    /// </summary>
    private static string? AwakeningLabel(string path) => path switch
    {
        "disposition.standards" => "Standards",
        "need.climax" => "Need to come",
        "need.toGive" => "Need to make him come",
        _ => null,
    };

    /// <summary>
    /// AWAKENING COMPLETE (2026-11-23): the band readings stated in the editor exactly as the wife-reawakening acts read
    /// them, so an author who sets 40 sees which act it opens and why. The three-band partition is the engine's one
    /// partition (&#8804;33 / 34-66 / &#8805;67), used here rather than a fourth scale.
    /// </summary>
    private static string? AwakeningHelp(string path) => path switch
    {
        "disposition.standards" =>
            "How selective she is in a partner: <=33 anyone, 34-66 a certain kind of man, >=67 only certain men. The "
            + "awakening drift lowers it, so a man she would have refused becomes acceptable.",
        "need.climax" =>
            "How much she needs her own orgasm: <=33 rarely, 34-66 often, >=67 she needs it. The awakening drift raises "
            + "it; the wife-reawakening acts read it when she asks for what she wants and directs him to come.",
        "need.toGive" =>
            "How much she needs to make a man come: <=33 rarely, 34-66 she wants to, >=67 it is its own appetite. The "
            + "awakening drift raises it; the wife-reawakening acts read it when she offers instead of waiting to be asked.",
        _ => null,
    };

    /// <summary>
    /// HUSBAND-DISPOSITION (2026-11-21): the band readings stated in the editor exactly as the converter and the content
    /// use them, so an author who sets 60 sees which register the beats will pick and why.
    /// </summary>
    private static string? HusbandHelp(string path) => path switch
    {
        "disposition.humiliation" =>
            "How much being degraded arouses him: 0-25 none, 26-55 mild (compared, teased, told), 56-100 extreme "
            + "(degradation, denial, being made to serve). Genesis samples it from the husband preset; a humiliation "
            + "beat reads the band and can raise it, so a mild night can become an extreme one.",
        "disposition.encouragement" =>
            "How actively he wants it to happen, rather than merely not minding: 0-25 he does not, 26-55 he leaves a "
            + "door open, 56-100 he makes it happen. Genesis samples it from the husband preset; the facilitate.* beats "
            + "are his and are gated on it.",
        "disposition.acceptance" =>
            "How far he has travelled from not knowing to arranging it: 0-14 unaware, 15-24 suspects, 25-44 knows "
            + "(shocked), 45-64 tolerates, 65-79 accepts, 80-94 encourages, 95-100 arranges. Evidence moves him (+15 a "
            + "near miss, +30 a discovery, +5 a beat once he knows); his jealousy caps how far (>=70 stops at suspects, "
            + "40-69 at knows, 20-39 at tolerates) and compersion (>=40) lets him reach arranges. Effect-only: the "
            + "commit-stage acceptance pass writes it.",
        _ => null,
    };

    /// <summary>
    /// REFUSAL-WEAR / NEGLECT-CRACK (2026-11-22): the three engine bookkeeping numbers, stated in the editor with the
    /// exact arithmetic the beat bookkeeping pass applies, so a reviewer reading the catalog sees the mechanism and not
    /// a mystery number.
    /// </summary>
    private static string? BookkeepingHelp(string path) => path switch
    {
        "refusalWear" =>
            "How far persistence has worn her down: +6 on every advance she refuses, x0.85 on every beat that refuses "
            + "nothing (floor 0). The crossing gate adds min(wear / 100 x 0.5, +0.45), so ten refusals open it by about "
            + "+0.30 and it can never open past 0.95 on wear alone.",
        "need.attentionDeficit" =>
            "How long she has been present while the man who should be attending to her was not: +5 per unattended beat "
            + "(watchful, socialize, drinking, the phone, away, or otherwise not with her), x0.8 when he attends "
            + "(couple-time, a check-in, a conversation with her), floor 0. The crossing gate adds "
            + "min(deficit / 100 x 0.2, +0.20).",
        "refusalBump" =>
            "The afterglow of the last refusal: the part of the +4 tension / +3 thrill / +2 arousal bump that has not "
            + "been given back yet. It decays x0.85 on every beat that refuses nothing and the decay is subtracted from "
            + "those three stats in the same 4:3:2 ratio, so her base affect is never permanently eroded.",
        "betrayalGravity" =>
            "How much of a betrayal her night has reached, 0-100: a touch through clothes 10, undressing 15, her hand on "
            + "him or his on her 25, fingering 35, a handjob 40, oral 45-50, intercourse 80, any group act 85-95. Below 80 "
            + "her self-justification is available ('it is not like we had sex') and damps the guilt to a quarter; at 80+ "
            + "it is unavailable and the guilt lands in full. Her confession and his discovery read it instead of the "
            + "binary 'cheated'. Effect-only: the commit-stage BetrayalPass writes it.",
        _ => null,
    };

    /// <summary>
    /// The S3 state dimensions' band readings, stated in the editor's help exactly as the brief reads them (the one
    /// partition ≤33 / 34-66 / ≥67, and the four-band window), so an author setting 70 sees why it reads what it reads.
    /// </summary>
    private static string? FrameHelp(string path) => path switch
    {
        "opportunity" =>
            "How long the pair have before the world comes back: 0-24 brief, 25-49 some, 50-79 long, 80-100 open. "
            + "Written by events (a message, a last guest leaving, someone coming), never by a clock or a drift.",
        "concealment" =>
            "How hidden the pair are: <=33 exposed, 34-66 partly, >=67 hidden. Lifts the place's undress limit "
            + "(partly one step, hidden all the way) and lowers the odds of being walked in on.",
        "noise" =>
            "How far the pair's own noise carries: <=33 quiet, 34-66 muffled, >=67 carries. Floored by the place's "
            + "authored sound; decays on its own so waiting and listening is a real beat.",
        _ => null,
    };

    private static string Humanize(string path)
    {
        var text = string.Join(' ', path.Split('.'));
        return char.ToUpperInvariant(text[0]) + text[1..];
    }
}
