using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// One theme family's bridge into the arc recognizers (THEME-ARC, 2026-11-21): the arc the family belongs to, the
/// milestone(s) its own acts write, the milestones that mean the family has been overtaken by that arc, and the husband
/// state a sanctioned family needs before it may ignite.
/// </summary>
/// <param name="Family">The <c>theme:&lt;family&gt;</c> family name.</param>
/// <param name="Arc">The arc recognizer id the family belongs to (<c>arc.affair</c>, <c>arc.discovery</c>, <c>arc.sanctioned</c>).</param>
/// <param name="Milestones">The milestone ids a drawn act of this family writes (engine effects on the beat's commit).</param>
/// <param name="PastMilestones">Milestones that, once recorded on the family's arc, mean the family is over: it can no longer ignite and a live one releases its slot.</param>
/// <param name="RequiredDimension">The husband dimension a sanctioned family needs (null for the affair/discovery families).</param>
/// <param name="RequiredMinimum">The minimum value of <paramref name="RequiredDimension"/> (0 when none).</param>
/// <param name="StateCel">
/// A second, optional condition on the husband's state, as CEL, evaluated with the <c>husband</c> role bound. It exists
/// for the boundary a single dimension-and-minimum cannot state: theme 7 requires humiliation DOMINANT over compersion
/// (<c>humiliation &gt;= compersion</c>), which is a comparison between two dimensions and not a floor on one. Null for
/// every family whose gate is the single floor (the default, so the record stays a floor-plus-optional-extra).
/// </param>
/// <param name="StateCelLabel">The named refusal the journal records when <paramref name="StateCel"/> fails (null when
/// there is no such condition).</param>
public sealed record ThemeArcRule(
    string Family,
    string Arc,
    IReadOnlyList<string> Milestones,
    IReadOnlyList<string> PastMilestones,
    string? RequiredDimension,
    decimal RequiredMinimum,
    string? StateCel = null,
    string? StateCelLabel = null)
{
    /// <summary>The reason a spark of this family is refused when the husband's state does not support it.</summary>
    public string StateGateLabel => "arc-gate:state:" + RequiredDimension;
}

/// <summary>
/// THEME-ARC (2026-11-21): the one table that ties a theme family to the arc it moves. It has three consumers and no
/// content edit: the ignition pass reads <see cref="CanIgnite"/> (an arc that has moved past its theme refuses the
/// spark, and a sanctioned family needs the husband's state), the selector reads <see cref="MilestoneEffects"/> (a
/// drawn act commits its family's milestone with the beat, through the existing <c>milestone()</c> effect), and
/// completion reads <see cref="ArcOf"/> (the closing is preferred from the live dominant theme's arc).
/// <para>
/// <b>Why a milestone, not a fact.</b> The milestone ids (<c>suspicion</c>, <c>evidence</c>, <c>husband-allows</c>) are
/// the recognizers' own vocabulary and some of their fact patterns are predicates over state (<c>compersion &gt;= 60</c>),
/// which no act can write as a fact. The engine's <c>milestone(recognizer, id)</c> effect is the declared way to record
/// one explicitly (DATA-MODEL 5.5), so the mapping is engine code and the pack is untouched.
/// </para>
/// <para>
/// <b>Why the retired chain still has a table.</b> Every family the pack can ignite is listed even where the family's own
/// acts are new or where the chain has been retired: the table is the report of what each family would move, and the
/// ignition gate (part 4) applies to every family regardless. A family with no act simply never reaches the milestone
/// effect. THEME-MODEL MIGRATION (2026-11-24): the table is the families that are still THEMES (five of them map to an arc;
/// the four new themes map to none, which means no arc gate and no engine milestone); the discovery branch has no rule at
/// all, because its acts are the arc's facts.
/// </para>
/// </summary>
public static class ThemeArc
{
    /// <summary>The named failure the selector records for the retired theme chain (D-06).</summary>
    public const string ChainRetiredFailure = "theme:chain-retired";

    /// <summary>The tag the retired theme-chain entries carry; a non-stage <c>theme:&lt;family&gt;</c> beat does not.</summary>
    public const string StageTag = "content:theme";

    /// <summary>The tag prefix a theme family is named by.</summary>
    public const string FamilyTagPrefix = "theme:";

    /// <summary>The failure a reserved beat records on every candidate that is not the reserving theme's act.</summary>
    public static string ReservedFailure(string family) => "theme:reserved:" + family;

    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): the two live SLOTS. This is a CONCURRENCY limit — at most the dominant and the
    /// secondary theme are live at once, one dominant — and no longer a per-session ignition budget:
    /// <see cref="ThemeIgnition.Plan"/> no longer refuses a spark <c>ignition-cap</c> once two themes have ignited, so a
    /// night may ignite a theme early, lose it (a dud or its arc moving past it) and ignite a different one later. It
    /// replaces the retired <c>MaxIgnitionsPerSession = 2</c>, which made the measured nights unable to change character
    /// after the second ignition: a higher-scoring family was re-scored and refused every beat.
    /// </summary>
    public const int MaxLiveThemes = 2;

    /// <summary>
    /// LIVENESS (2026-11-22): the act reservation re-arms every beat, and the first armed beat is the ignition beat
    /// itself. The retired rule opened the window <c>3</c> beats after ignition and let it expire <c>3</c> beats later:
    /// measured over five-seed sweeps at 1.6.4-1.6.7, a live theme whose act was not eligible in exactly those three
    /// beats never got another chance, and the whole night committed one theme act. There is now no wait and no expiry —
    /// the window is open on every beat the theme is live and has not acted, until <see cref="DudBeats"/> releases it.
    /// </summary>
    public const int ReservationEveryBeats = 1;

    /// <summary>
    /// LIVENESS (2026-11-22, sliding since 2026-11-24): the dud deadline. A theme that has had no act of its family for
    /// this many beats is released with the named reason <c>dud</c>, its slot is freed and the normal per-theme cooldown
    /// starts. The deadline is <c>max(ignition, last act) + DudBeats</c>: a theme that never acts is released at
    /// <c>ignition + DudBeats</c>, and a theme that acted at step A is released at <c>A + DudBeats</c> if it goes silent.
    /// The old fixed <c>[ignition, ignition + DudBeats - 1]</c> window treated one early act as permanently satisfying the
    /// deadline, so a theme that acted once and then stalled never released (measured session 35d34bd0: stag-vixen
    /// ignited at 3, acted at 3 and 7, no act 8..24, dud empty every beat). The release is derived from the committed
    /// facts and the beat index (no stored flag), so replay agrees with the original pass.
    /// </summary>
    public const int DudBeats = 6;

    /// <summary>The named reason a live theme is released when it never lands an act.</summary>
    public const string DudReason = "dud";

    /// <summary>
    /// EXHAUSTION (2026-11-24): a theme that has said what it has to say hands the slot back. A live family that has
    /// committed at least this many acts and whose scene has closed (or that has gone
    /// <see cref="ExhaustedIdleBeats"/> beats without an act) is released with the named reason
    /// <see cref="ExhaustedReason"/>: the slot frees, the normal <c>CooldownBeats</c> starts, and the family cannot
    /// immediately re-ignite. Four is the measured bar: the fling's seven-act night held the dominant slot for the whole
    /// night and starved competition with <c>slots-full</c> on nearly every beat; four acts is the point where the
    /// family's own chain has said the thing it exists to say, without requiring the full seven.
    /// </summary>
    public const int ExhaustedActs = 4;

    /// <summary>
    /// EXHAUSTION fallback: a family with at least <see cref="ExhaustedActs"/> acts that has not acted for this many
    /// beats is released even if the scene-close fact cannot be read (a theme whose acts are outside a scene, or a
    /// journal row written before the scene pair). It is the "it has stopped saying anything" half of the rule.
    /// </summary>
    public const int ExhaustedIdleBeats = 3;

    /// <summary>The named reason a live theme is released when it has said what it has to say.</summary>
    public const string ExhaustedReason = "exhausted";

    private static readonly IReadOnlyList<ThemeArcRule> Rules =
    [
        // The affair family: the first flirt is its opening milestone; a confession or a recommitment means the affair
        // line has been decided and the family cannot ignite again. THEME-MODEL MIGRATION (2026-11-24): the legacy
        // `brief-disappearance` rule is gone — that family is a mode of theme 2, and its acts are tagged public-facade.
        new("wife-reawakening", "arc.affair", ["first-flirt"], ["confession", "recommitment"], null, 0m),

        // The two discovery-facing themes: the display is what makes the husband's world suspect something, so it moves
        // the discovery arc's `suspicion`. A discovery/confrontation (or the confronted/pretends basin) is past them.
        new("exhibitionism", "arc.discovery", ["suspicion"], ["discovery", "confrontation"], null, 0m),
        // PUBLIC-FACADE-ACTS (2026-11-23): NO milestone. The family's whole definition is that the husband does not see
        // the act, so a public-facade beat cannot record the discovery arc's `evidence` (whose pattern is
        // `evidence-found(husband, wife)` — something the husband found). The old `["evidence"]` mapping was inherited
        // from the four `display.*` acts that carried the family tag while the family had no acts of its own; those acts
        // also carry `theme:exhibitionism`, so they still record `suspicion` through the exhibitionism rule. An unperceived
        // facade moves the discovery arc only through the discovery side's own facts.
        // THEME-MODEL MIGRATION (2026-11-24): `public-facade-exhibition` and `public-discovery` are not themes, so neither
        // has a rule. Discovery is the BRANCH, and the branch acts write the discovery arc's own facts (`noticed`,
        // `evidence-found`, `near-discovery`, `asked`), which the recognizer's milestone patterns read directly. A branch
        // act has no family, so it commits no engine milestone mapping — the fact IS the evidence.
        new("public-facade", "arc.discovery", [], ["discovery", "confrontation"], null, 0m),

        // The sanctioned families: facilitation is the husband allowing it; a humiliation act is the sting he takes.
        // Both need his state to support it before ignition (compersion / humiliation), and they are past once he joins.
        // CUCKOLD COMPLETE (2026-11-23) adds the second clause theme 7 needs and a floor cannot state: his humiliation must
        // DOMINATE his compersion, exactly the negation of the stag acts' boundary
        // (`humiliation < compersion`). With it, a compersive husband is refused by name before any roll, and the two
        // themes cannot both be the night's reason: one state cannot satisfy both gates.
        new("stag-vixen", "arc.sanctioned", ["husband-allows"], ["husband-joins"], "disposition.compersion", 40m),
        new("threesome-exclusion", "arc.sanctioned", ["husband-humiliated"], ["husband-joins"], "disposition.humiliation",
            25m,
            "agent(husband).disposition.humiliation >= agent(husband).disposition.compersion",
            "arc-gate:dominance:disposition.humiliation"),
    ];

    private static readonly IReadOnlyDictionary<string, ThemeArcRule> ByFamily =
        BuildByFamily();

    /// <summary>The family's rule, or null for a theme the table does not name.</summary>
    public static ThemeArcRule? RuleFor(string? family)
        => family is not null && ByFamily.TryGetValue(family, out var rule) ? rule : null;

    /// <summary>The arc a family belongs to, or null.</summary>
    public static string? ArcOf(string? family) => RuleFor(family)?.Arc;

    /// <summary>The families a storylet belongs to: every <c>theme:&lt;family&gt;</c> tag, in authored order, deduplicated.</summary>
    public static IReadOnlyList<string> FamiliesOf(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var families = new List<string>(2);
        foreach (var tag in storylet.Tags)
        {
            if (!tag.StartsWith(FamilyTagPrefix, StringComparison.Ordinal) || tag.Length <= FamilyTagPrefix.Length)
            {
                continue;
            }

            var family = tag[FamilyTagPrefix.Length..];
            if (!families.Contains(family, StringComparer.Ordinal))
            {
                families.Add(family);
            }
        }

        return families;
    }

    /// <summary>
    /// True for the retired theme machine: a stage entry carries <c>content:theme</c> (and a <c>themeStage</c>). Every
    /// one of the 40 <c>theme.&lt;family&gt;.{spark,pattern,risk,peak,after}</c> entries is such an entry; the family's
    /// focus acts (display / facilitate / humiliate) are not.
    /// </summary>
    public static bool IsChainEntry(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Tags.Contains(StageTag, StringComparer.Ordinal) || storylet.ThemeStage is not null;
    }

    /// <summary>A theme-tagged beat that is not a chain entry: the family's act (the reservation's candidates).</summary>
    public static bool IsAct(Storylet storylet)
        => !IsChainEntry(storylet) && FamiliesOf(storylet).Count > 0;

    /// <summary>
    /// True when the family's arc has moved past it: an instance of the family's arc rests in a basin, or it records one
    /// of the family's <see cref="ThemeArcRule.PastMilestones"/>.
    /// </summary>
    public static bool Past(string family, IReadOnlyList<ArcInstance>? arcs)
    {
        var rule = RuleFor(family);
        if (rule is null || arcs is null || arcs.Count == 0)
        {
            return false;
        }

        foreach (var instance in arcs)
        {
            if (!string.Equals(instance.RecognizerId, rule.Arc, StringComparison.Ordinal))
            {
                continue;
            }

            if (instance.Basin is not null)
            {
                return true;
            }

            foreach (var milestone in rule.PastMilestones)
            {
                if (instance.Milestones.ContainsKey(milestone))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The ignition predicate per family: not past (§4a) and, for a sanctioned family, the husband's state supports it
    /// (§4b). Returns the blocking reason, or null when the spark may ignite.
    /// </summary>
    public static string? IgnitionBlock(string family, IReadOnlyList<ArcInstance>? arcs, string? husbandAgentId, ICelState view)
    {
        ArgumentNullException.ThrowIfNull(view);

        var rule = RuleFor(family);
        if (rule is null)
        {
            return null;
        }

        if (Past(family, arcs))
        {
            return "arc-gate:" + rule.Arc + ":past";
        }

        if (rule.RequiredDimension is null)
        {
            return null;
        }

        if (husbandAgentId is null)
        {
            // No bound husband: the sanctioned family's condition is about his state, so without him there is nothing
            // to support it. Refused by name instead of guessed.
            return rule.StateGateLabel + ":no-husband";
        }

        var value = view.AgentDimension(husbandAgentId, rule.RequiredDimension);
        if (value < rule.RequiredMinimum)
        {
            return rule.StateGateLabel;
        }

        // The optional second clause: a boundary between two of his numbers that a floor cannot state (theme 7's
        // humiliation-dominant requirement). A missing dimension throws here, exactly as it would in a spark formula: a
        // fixture without the husband's numbers is a broken fixture, not a silent pass.
        if (rule.StateCel is not null)
        {
            var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["husband"] = husbandAgentId,
            };
            var supported = CelEvaluator.Evaluate(ParseCel(rule.StateCel), view, bindings) is true;
            if (!supported)
            {
                if (rule.StateCelLabel is null)
                {
                    return rule.StateGateLabel;
                }

                return rule.StateCelLabel;
            }
        }

        return null;
    }

    /// <summary>
    /// The parsed form of every gate expression this static helper has seen. It is CONCURRENT because a selection is not
    /// the only caller in the process: the Web app plays sessions side by side, and the whole test suite runs in
    /// parallel, so two beats can reach this cache at once. A plain Dictionary here was measured corrupting itself
    /// ("Operations that change non-concurrent collections must have exclusive access", 2026-11-25) inside
    /// <c>SparkFormula.Evaluate</c>, which aborted a selection in the middle of a night.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, CelExpression> ParsedGates =
        new(StringComparer.Ordinal);

    private static CelExpression ParseCel(string cel) => ParsedGates.GetOrAdd(cel, CelParser.Parse);

    /// <summary>
    /// The engine effects a drawn act commits: one <c>milestone()</c> per mapped milestone of every family the act is
    /// tagged with. Empty for a non-act or an unmapped family.
    /// </summary>
    public static IReadOnlyList<string> MilestoneEffects(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        if (IsChainEntry(storylet))
        {
            return [];
        }

        var effects = new List<string>(2);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var family in FamiliesOf(storylet))
        {
            var rule = RuleFor(family);
            if (rule is null)
            {
                continue;
            }

            foreach (var milestone in rule.Milestones)
            {
                var key = rule.Arc + ":" + milestone;
                if (seen.Add(key))
                {
                    effects.Add($"milestone('{rule.Arc}', '{milestone}')");
                }
            }
        }

        return effects;
    }

    /// <summary>Every mapping, for the report and the tests: family, arc, milestones, past milestones, state gate.</summary>
    public static IReadOnlyList<ThemeArcRule> Table() => Rules;

    private static IReadOnlyDictionary<string, ThemeArcRule> BuildByFamily()
    {
        var byFamily = new SortedDictionary<string, ThemeArcRule>(StringComparer.Ordinal);
        foreach (var rule in Rules)
        {
            if (!byFamily.TryAdd(rule.Family, rule))
            {
                throw new DramaConfigurationException("DRAMA-CFG-002", $"theme family '{rule.Family}' is mapped twice.");
            }
        }

        return byFamily;
    }
}
