using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The three theme classes (THEMES-IGNITE, operator-approved): how a theme is allowed to enter a scene.</summary>
public enum ThemeClass
{
    /// <summary>Opens a scene: only ignites when no scene is open (<c>brief-disappearance</c>).</summary>
    SceneOpening,

    /// <summary>Transforms a scene: may ignite mid-scene at a beat boundary, adding a condition (not replacing the contract).</summary>
    SceneTransforming,

    /// <summary>Ambient: ignites between scenes only (<c>wife-reawakening</c>).</summary>
    Ambient,
}

/// <summary>Which of the two live slots a theme holds.</summary>
public enum ThemeSlot
{
    Dominant,
    Secondary,
}

/// <summary>One live theme and the stage it has committed (derived from facts; never stored in a flag).</summary>
public sealed record LiveTheme(
    string Theme,
    ThemeSlot Slot,
    string ThemeClass,
    int IgnitedStep,
    string Stage,
    int LastStageStep);

/// <summary>
/// The derived theme state of one beat: the two live slots, the per-theme cooldown head, the themes whose arc has moved
/// past them, how many ignitions the session has spent, and when each theme's act last landed. It is a pure read of
/// committed facts (<see cref="ThemeIgnition.Read"/>), so replay and a fresh run agree without a new persisted field.
/// </summary>
public sealed record ThemeState(
    IReadOnlyList<LiveTheme> Live,
    IReadOnlyDictionary<string, int> CooldownUntil,
    IReadOnlyList<string> Decayed,
    int StepIndex)
{
    /// <summary>
    /// THEME-ARC (2026-11-21): how many <c>theme-ignited</c> facts the session has committed. SECONDARY-THEMES
    /// (2026-11-23): it is an OBSERVATION, not a budget — the two slots limit how many themes are live AT ONCE
    /// (<see cref="ThemeArc.MaxLiveThemes"/>), not how many may ignite in a night. A session may ignite a theme, lose it
    /// to a dud or an arc-past, and ignite another later.
    /// </summary>
    public int IgnitionCount { get; init; }

    /// <summary>
    /// THEME-ARC (2026-11-21): for each theme whose act has been drawn, the step it landed on, read from the
    /// <c>theme-window</c> fact the selector commits with <c>reservation: 'honoured'</c>. The act reservation is
    /// fulfilled by it; never a stored flag.
    /// </summary>
    public IReadOnlyDictionary<string, int> LastActStep { get; init; } =
        new SortedDictionary<string, int>(StringComparer.Ordinal);

    /// <summary>
    /// LIVENESS (2026-11-22, sliding since 2026-11-24): the families released <c>dud</c> on THIS read — a theme that has
    /// had no act of its family for <see cref="ThemeArc.DudBeats"/> beats, i.e. at <c>max(ignition, last act) +
    /// DudBeats</c>, so a theme that acted once and then stalled still releases. The slot is handed back and the normal
    /// cooldown starts. The release itself is derived (the theme is no longer live and is on cooldown from that beat), so
    /// a read after the deadline releases it again without re-listing the event; this list is what the beat journals and
    /// the counters add, so the operator can see the slot come back exactly once. Empty on every beat that is not a dud
    /// deadline.
    /// </summary>
    public IReadOnlyList<string> DudReleases { get; init; } = [];

    /// <summary>
    /// EXHAUSTION (2026-11-24): the families released <c>exhausted</c> on THIS read — a theme that had committed at
    /// least <see cref="ThemeArc.ExhaustedActs"/> acts and whose scene had closed (or that had not acted for
    /// <see cref="ThemeArc.ExhaustedIdleBeats"/> beats). The slot is freed and the normal cooldown starts from this read;
    /// the release is idempotent because the theme is no longer live. This list is the one-beat journal event.
    /// </summary>
    public IReadOnlyList<string> ExhaustedReleases { get; init; } = [];

    /// <summary>
    /// LIVENESS (2026-11-22): the session's theme counters as of the PREVIOUS committed beat, supplied by the caller from
    /// the last journaled plan (<see cref="ThemeCounters.ReadFromPlan"/>). The selector adds this beat's deltas, so every
    /// journaled ignition report carries the running per-session totals. A refusal writes no fact (it is not a state
    /// change), so the refusal count is threaded through the journal rather than re-derived from committed state.
    /// </summary>
    public ThemeCounters Counters { get; init; } = ThemeCounters.None;

    /// <summary>No theme state (fixtures, previews): nothing live, nothing cooling down, no ignition spent.</summary>
    public static readonly ThemeState None = new([], new SortedDictionary<string, int>(StringComparer.Ordinal), [], 0);

    public LiveTheme? Dominant
    {
        get
        {
            foreach (var theme in Live)
            {
                if (theme.Slot == ThemeSlot.Dominant)
                {
                    return theme;
                }
            }

            return null;
        }
    }

    public LiveTheme? Secondary
    {
        get
        {
            foreach (var theme in Live)
            {
                if (theme.Slot == ThemeSlot.Secondary)
                {
                    return theme;
                }
            }

            return null;
        }
    }
}

/// <summary>
/// LIVENESS (2026-11-22): the per-session theme counters the operator measures a night with — how many themes ignited,
/// how many sparks were refused because their family had no act, how many themes were released <c>dud</c>, and how many
/// theme acts were committed, by family. They are journaled with every beat's ignition report (cumulative) and printed in
/// the transcript header, <c>run.json</c> and the session analyser, so "the theme ignited and then did nothing" is a
/// number on the page instead of an inference from five nights.
/// <para>
/// <b>Where each count comes from.</b> <see cref="Ignitions"/>, <see cref="ActsByFamily"/> and <see cref="Duds"/> are
/// events the engine journals or commits; <see cref="NoActRefusals"/> counts spark tests the selector refused with
/// <see cref="ThemeIgnition.NoActFailure"/>. All four are additive per beat: the selector receives the previous beat's
/// counters through <see cref="ThemeState.Counters"/> and adds this beat's deltas, so a resumed session continues the
/// chain from its last committed plan instead of restarting at zero.
/// </para>
/// </summary>
/// <param name="Ignitions">Themes that took a slot this session (concurrency-limited to two live at once, not to two a night).</param>
/// <param name="NoActRefusals">Spark tests refused <c>no-act-available</c> (the capability gate).</param>
/// <param name="Duds">Themes released <c>dud</c> because no act of their family landed in time.</param>
/// <param name="ActsByFamily">Theme acts committed while their family was live, per family.</param>
public sealed record ThemeCounters(
    int Ignitions,
    int NoActRefusals,
    int Duds,
    IReadOnlyDictionary<string, int> ActsByFamily)
{
    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): how many of the committed theme acts belonged to the SECONDARY slot. The operator
    /// asked for "dominant vs secondary acts" as a number on the page, because the measured defect was invisible in a
    /// total that only said "6 acts": which slot they came from is the thing that was wrong. Dominant acts are
    /// <see cref="Acts"/> minus this count.
    /// </summary>
    public int SecondaryActs { get; init; }

    /// <summary>The zero counter (a session that has not run a beat yet).</summary>
    public static readonly ThemeCounters None =
        new(0, 0, 0, new SortedDictionary<string, int>(StringComparer.Ordinal));

    /// <summary>Every theme act committed, over all families.</summary>
    public int Acts
    {
        get
        {
            var total = 0;
            foreach (var pair in ActsByFamily)
            {
                total += pair.Value;
            }

            return total;
        }
    }

    /// <summary>This beat's deltas added to the running totals, with the family counts kept ordinal and stable.</summary>
    /// <param name="secondaryActs">How many of <paramref name="actFamilies"/> were the secondary slot's acts.</param>
    public ThemeCounters Add(
        int ignitions,
        int noActRefusals,
        int duds,
        IEnumerable<string> actFamilies,
        int secondaryActs = 0)
    {
        ArgumentNullException.ThrowIfNull(actFamilies);

        var byFamily = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in ActsByFamily)
        {
            byFamily[pair.Key] = pair.Value;
        }

        foreach (var family in actFamilies)
        {
            byFamily.TryGetValue(family, out var current);
            byFamily[family] = current + 1;
        }

        return new ThemeCounters(
            Ignitions + ignitions,
            NoActRefusals + noActRefusals,
            Duds + duds,
            byFamily)
        {
            SecondaryActs = SecondaryActs + secondaryActs,
        };
    }

    /// <summary>The one-line form the journal, the transcript and the analyser print.</summary>
    public string Summary()
    {
        var acts = new List<string>(ActsByFamily.Count);
        foreach (var pair in ActsByFamily)
        {
            acts.Add(pair.Key + "=" + pair.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return "ignitions=" + Ignitions.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " acts=" + Acts.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + (acts.Count == 0 ? string.Empty : " (" + string.Join(",", acts) + ")")
            + " duds=" + Duds.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " no-act=" + NoActRefusals.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " secondary=" + SecondaryActs.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// LIVENESS: the counters as the previous beat journaled them, read from one committed step's <c>PlanJson</c> at
    /// <c>ignition.counters</c>. Null when the plan carries no ignition report (a prologue, a fixture, or a journal row
    /// written before the counters existed) — an absence, not a fallback: the caller continues from
    /// <see cref="None"/>. A plan that is present but unreadable is a corrupt journal row and throws (the same rule the
    /// orchestrator's own plan reads follow), rather than silently zeroing a night's counters. This is the one place a
    /// resumed session picks its running totals up, and it reads a small JSON subtree rather than the whole plan.
    /// </summary>
    public static ThemeCounters? ReadFromPlan(string? planJson)
    {
        if (string.IsNullOrWhiteSpace(planJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(planJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("ignition", out var ignition)
            || ignition.ValueKind != JsonValueKind.Object
            || !ignition.TryGetProperty("counters", out var counters)
            || counters.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var byFamily = new SortedDictionary<string, int>(StringComparer.Ordinal);
        if (counters.TryGetProperty("actsByFamily", out var acts) && acts.ValueKind == JsonValueKind.Object)
        {
            foreach (var family in acts.EnumerateObject())
            {
                if (family.Value.ValueKind != JsonValueKind.Number)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-JRN-001",
                        $"the journaled theme counters carry '{family.Name}' as a {family.Value.ValueKind} act count; "
                        + "a committed ignition report states every family count as a number.");
                }

                byFamily[family.Name] = family.Value.GetInt32();
            }
        }

        // SECONDARY-THEMES (2026-11-23): `secondaryActs` is the one counter a journal row written before it may not carry.
        // That absence is an older row, not a corrupt one, and it means zero secondary acts (there was no such count), so
        // it reads as 0 while the three older counters keep the fail-fast rule below.
        var secondaryActs = 0;
        if (counters.TryGetProperty("secondaryActs", out var secondary) && secondary.ValueKind == JsonValueKind.Number)
        {
            secondaryActs = secondary.GetInt32();
        }

        return new ThemeCounters(
            Number(counters, "ignitions"),
            Number(counters, "noActRefusals"),
            Number(counters, "duds"),
            byFamily)
        {
            SecondaryActs = secondaryActs,
        };
    }

    /// <summary>
    /// One required counter field. The ignition report writes all three on every beat, so an object that is missing one is
    /// a corrupt journal row (fail fast with the journal code), not a zero to guess.
    /// </summary>
    private static int Number(JsonElement counters, string property)
    {
        if (!counters.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.Number)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"the journaled theme counters have no numeric '{property}'; a committed ignition report writes "
                + "ignitions, noActRefusals and duds on every beat.");
        }

        return value.GetInt32();
    }
}

/// <summary>
/// One spark's ignition roll and the reason it did or did not catch (journaled per beat). EMERGENT-SELECTION
/// (2026-11-23): the line carries the two halves the probability was built from — <see cref="WifeScore"/>,
/// <see cref="HusbandScore"/> and their <see cref="Product"/> — so a sweep can say WHY a theme emerged (or did not)
/// without re-deriving the formula. <see cref="Dominant"/> is the limiting side of the product ("wife", "husband",
/// "neither"), which is the ignition journal's one-word answer to "what held it back".
/// </summary>
public sealed record SparkIgnition(
    string SparkId,
    string Theme,
    decimal Probability,
    decimal Roll,
    bool Caught,
    string Dominant,
    string? Blocked,
    decimal WifeScore = 0m,
    decimal HusbandScore = 0m,
    decimal Product = 0m,
    string? WifeCel = null,
    string? HusbandCel = null,
    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): true when the spark took its slot on the strength of an act that is EXPECTED to
    /// become eligible (its only unmet condition is the scene/place/tableau state) rather than one that is already
    /// playable. The journal prints it as <c>act=expected</c> on the spark line, which is the "why" a sweep needs when a
    /// theme the gate used to refuse now ignites a beat or two before its tableau.
    /// </summary>
    bool ActExpected = false);

/// <summary>
/// One live theme's advance reading for the beat: the stage it holds and the stage the selector must make eligible next,
/// plus whether the deadline has expired.
/// </summary>
public sealed record ThemeAdvance(string Theme, ThemeSlot Slot, string Stage, string NextStage, bool DeadlineExpired);

/// <summary>
/// SECONDARY-THEMES (2026-11-23): WHY a theme's act owned the beat. The operator asked for every dominant/secondary act
/// to be journaled with its reason, so a sweep can say which of the three happened instead of inferring it from the
/// family name.
/// </summary>
public static class ThemeActReason
{
    /// <summary>The dominant theme's own act: the dominant keeps first refusal on the reservation.</summary>
    public const string Dominant = "dominant";

    /// <summary>
    /// A live secondary theme's act, while the dominant had ALREADY acted this scene (its reservation was fulfilled), so
    /// the beat was the secondary's by hand-off rather than by the dominant's failure.
    /// </summary>
    public const string Secondary = "secondary";

    /// <summary>
    /// A live secondary theme's act selected because the live dominant had NO eligible act of its family on this beat.
    /// This is the measured starvation case: the secondary is what the night got instead of an idle dominant.
    /// </summary>
    public const string NoDominantActEligible = "no-dominant-act-eligible";

    /// <summary>The one journal token for one act: <c>theme-act:&lt;reason&gt;:&lt;family&gt;</c>.</summary>
    public static string Label(string reason, string family) => "theme-act:" + reason + ":" + family;

    public static bool IsReason(string value)
        => string.Equals(value, Dominant, StringComparison.Ordinal)
            || string.Equals(value, Secondary, StringComparison.Ordinal)
            || string.Equals(value, NoDominantActEligible, StringComparison.Ordinal);
}

/// <summary>
/// SECONDARY-THEMES (2026-11-23): one theme act the beat committed, with the slot it came from and the reason it was
/// allowed. The journal prints it as <see cref="Label"/> (<c>theme-act:secondary:wife-reawakening</c>), and the
/// counter counts the secondary ones, so "which slot acted, and why" is a fact on the page rather than an inference from
/// the family name.
/// </summary>
/// <param name="Family">The live theme family whose act the draw chose.</param>
/// <param name="Slot">The slot that family held: <see cref="ThemeSlot.Dominant"/> or <see cref="ThemeSlot.Secondary"/>.</param>
/// <param name="Reason">One of the three <see cref="ThemeActReason"/> values.</param>
public sealed record ThemeActRecord(string Family, ThemeSlot Slot, string Reason)
{
    /// <summary>The journal token: <c>theme-act:&lt;reason&gt;:&lt;family&gt;</c>.</summary>
    public string Label => ThemeActReason.Label(Reason, Family);

    /// <summary>True when this act came from the secondary slot (what the secondary counter counts).</summary>
    public bool IsSecondary => Slot == ThemeSlot.Secondary;
}

/// <summary>
/// THEME-ARC (2026-11-21): one beat's act-reservation reading. While a theme is live, one beat slot is reserved for one of
/// its acts (a storylet tagged <c>theme:&lt;family&gt;</c> that is not a retired chain entry).
/// <para>
/// SECONDARY-THEMES (2026-11-23): the reservation now serves BOTH live slots. The dominant theme keeps first refusal —
/// while it has an eligible act, only its acts are reserved and a secondary act can never displace it. When the dominant
/// has no eligible act on the beat, or has already acted this scene, the live secondary's eligible act may take the
/// reservation instead (<see cref="ActSlot"/>, <see cref="ActReason"/>). That is the operator's decision: both themes'
/// acts can happen, the dominant just goes first.
/// </para>
/// <para>
/// LIVENESS (2026-11-22, sliding since 2026-11-24): the window is ARMED FROM THE IGNITION BEAT (<see cref="WindowOpens"/>
/// is the ignition step) and re-arms every beat for as long as the theme is live and has not acted; its last possible beat
/// is the one before the sliding dud deadline (<see cref="WindowEnds"/> = max(ignition, last act) +
/// <see cref="ThemeArc.DudBeats"/> - 1). It no longer opens three beats late and no longer expires after three beats of
/// ineligibility. <see cref="Decision"/> is the journaled outcome:
/// <c>honoured</c> (this beat is a reserved act beat), <c>open</c> (the window is armed but no act was eligible, so the
/// beat is ordinary), <c>fulfilled</c> (an act already landed, so the reservation is done), or <c>dud</c> (the deadline
/// passed with no act: the theme is released and the slot is free — journaled on the report as
/// <see cref="ThemeIgnitionReport.DudReleases"/>, never as a reservation of a live theme). <c>waiting</c> and
/// <c>expired</c> are RETIRED: they appear only in journals written before liveness.
/// </para>
/// </summary>
public sealed record ThemeReservation(
    string Theme,
    string? Arc,
    int WindowOpens,
    int WindowEnds,
    string Decision,
    IReadOnlyList<string> ActIds)
{
    /// <summary>True when this beat's draw was restricted to the theme's acts.</summary>
    public bool Honoured => string.Equals(Decision, ThemeReservationDecision.Honoured, StringComparison.Ordinal);

    /// <summary>
    /// LIVENESS (2026-11-22): set when this beat's slot was ALSO one the escalation reservation would have claimed (an
    /// open scene, the pair together, the every-third-beat cadence, the ladder below its band ceiling, an eligible
    /// escalation beat). The value is <see cref="ThemeIgnition.OverEscalation"/>: the theme act outranked the ladder.
    /// </summary>
    public string? Precedence { get; init; }

    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): the slot <see cref="Theme"/> held on this beat — <c>dominant</c> or
    /// <c>secondary</c> — or null when the decision is not a reserved act beat (<c>open</c>/<c>fulfilled</c>).
    /// </summary>
    public string? ActSlot { get; init; }

    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): WHY this family's act owned the beat, one of <see cref="ThemeActReason"/>:
    /// <c>dominant</c>, <c>secondary</c> (the dominant had already acted) or <c>no-dominant-act-eligible</c> (the
    /// dominant was live and idle). Null when nothing was reserved.
    /// </summary>
    public string? ActReason { get; init; }

    /// <summary>
    /// TABLEAU-REACH (2026-11-23): the clauses that kept the reserving theme's acts off this beat, named by
    /// <see cref="SceneTableau.FailingClauses"/> (<c>fact:at-table</c>, <c>location(wife).privacy</c>, …). Empty when the
    /// reservation was honoured or when no act of the family failed on its preconditions. The reservation line prints it
    /// as <c>why=[…]</c>, so "a live theme with nothing to play" is visible in a transcript without a dig.
    /// </summary>
    public IReadOnlyList<string> Ineligible { get; init; } = [];

    /// <summary>One journal line.</summary>
    public string Summary()
        => $"reservation[{Theme}{(Arc is null ? string.Empty : " -> " + Arc)} window {WindowOpens}..{WindowEnds}]: "
            + Decision
            + (ActIds.Count == 0 ? string.Empty : " acts=" + string.Join(",", ActIds))
            + (ActSlot is null ? string.Empty : " slot=" + ActSlot)
            + (ActReason is null ? string.Empty : " reason=" + ActReason)
            + (Ineligible.Count == 0 ? string.Empty : " why=[" + string.Join(",", Ineligible) + "]")
            + (Precedence is null ? string.Empty : " precedence=" + Precedence);
}

/// <summary>The reservation decisions the selector journals.</summary>
public static class ThemeReservationDecision
{
    /// <summary>RETIRED by LIVENESS: the window is armed from the ignition beat, so no beat is journaled as waiting. A
    /// pre-liveness journal may still carry it.</summary>
    public const string Waiting = "waiting";

    public const string Honoured = "honoured";

    public const string Open = "open";

    /// <summary>RETIRED by LIVENESS: the window never expires; the theme is released <c>dud</c> instead
    /// (<see cref="ThemeArc.DudReason"/>). A pre-liveness journal may still carry it.</summary>
    public const string Expired = "expired";

    public const string Fulfilled = "fulfilled";
}

/// <summary>
/// The per-beat ignition journal: every spark that was tested (id, probability, roll, caught/not and the term that
/// dominated), the one that took a slot, the live themes' advance readings, the expiries, and the mid-scene condition a
/// <see cref="ThemeClass.SceneTransforming"/> ignition added to the brief.
/// </summary>
public sealed record ThemeIgnitionReport(
    int StepIndex,
    IReadOnlyList<SparkIgnition> Sparks,
    string? IgnitedTheme,
    ThemeSlot? IgnitedSlot,
    string? SceneCondition,
    IReadOnlyList<ThemeAdvance> Advances,
    IReadOnlyList<string> Decayed)
{
    /// <summary>THEME-ARC: this beat's act-reservation reading, or null when the caller does not run the theme model.</summary>
    public ThemeReservation? Reservation { get; init; }

    /// <summary>
    /// LIVENESS (2026-11-22, sliding since 2026-11-24): the families released <c>dud</c> on this beat — no act of theirs
    /// landed for <see cref="ThemeArc.DudBeats"/> beats after the last act (or after ignition when they never acted), so
    /// the slot is handed back and the normal cooldown starts. The theme is journaled with the named reason
    /// <see cref="ThemeArc.DudReason"/>.
    /// </summary>
    public IReadOnlyList<string> DudReleases { get; init; } = [];

    /// <summary>
    /// EXHAUSTION (2026-11-24): the families released <c>exhausted</c> on this beat — the theme had committed at least
    /// <see cref="ThemeArc.ExhaustedActs"/> acts and its scene had closed (or it had not acted for
    /// <see cref="ThemeArc.ExhaustedIdleBeats"/> beats), so the slot is handed back and the normal cooldown starts. The
    /// theme is journaled with the named reason <see cref="ThemeArc.ExhaustedReason"/>.
    /// </summary>
    public IReadOnlyList<string> ExhaustedReleases { get; init; } = [];

    /// <summary>
    /// LIVENESS: the families whose act the draw chose on this beat, while the family was live. It is what the arm of the
    /// counter that says a theme ACTED reads; the <c>theme-window</c> fact with <c>reservation: 'honoured'</c> is the
    /// committed record of the same beat.
    /// </summary>
    public IReadOnlyList<string> ActFamilies { get; init; } = [];

    /// <summary>
    /// SECONDARY-THEMES (2026-11-23): the same acts as <see cref="ActFamilies"/>, each with the slot it came from and the
    /// reason it was allowed (<see cref="ThemeActRecord"/>). The journal prints one <c>theme-act:&lt;reason&gt;:&lt;family&gt;</c>
    /// token per act, and the secondary counter reads the <see cref="ThemeActRecord.IsSecondary"/> arm. Empty on a journal
    /// row written before the field existed (the older <see cref="ActFamilies"/> list is then what a reader has).
    /// </summary>
    public IReadOnlyList<ThemeActRecord> ActRecords { get; init; } = [];

    /// <summary>LIVENESS: the running per-session counters (this beat's deltas already added).</summary>
    public ThemeCounters Counters { get; init; } = ThemeCounters.None;

    /// <summary>The report as one journal line (the transcript and the harness print it).</summary>
    public string Summary()
    {
        var sparks = new List<string>(Sparks.Count);
        foreach (var spark in Sparks)
        {
            sparks.Add(
                $"{spark.SparkId} p={spark.Probability:F3} wife={spark.WifeScore:F3} husband={spark.HusbandScore:F3} "
                + $"product={spark.Product:F3} roll={spark.Roll:F3} "
                + (spark.Caught ? "caught" : "not") + (spark.Blocked is null ? string.Empty : $" ({spark.Blocked})")
                + (spark.ActExpected ? " act=expected" : string.Empty)
                + $" why={spark.Dominant}");
        }

        var ignored = IgnitedTheme is null
            ? "none"
            : $"{IgnitedTheme} -> {IgnitedSlot}";

        // SECONDARY-THEMES (2026-11-23): one `theme-act:<reason>:<family>` token per act, so the journal says which slot
        // acted and why. A journal row written before the records existed still prints its family list.
        var acts = new List<string>(ActFamilies.Count);
        if (ActRecords.Count > 0)
        {
            foreach (var record in ActRecords)
            {
                acts.Add(record.Label);
            }
        }
        else
        {
            foreach (var family in ActFamilies)
            {
                acts.Add(family);
            }
        }

        return $"ignition beat {StepIndex}: tested {Sparks.Count} spark(s) [{string.Join("; ", sparks)}]; ignited {ignored}"
            + (SceneCondition is null ? string.Empty : $"; scene condition: {SceneCondition}")
            + (DudReleases.Count == 0
                ? string.Empty
                : "; released " + ThemeArc.DudReason + ": " + string.Join(",", DudReleases))
            + (ExhaustedReleases.Count == 0
                ? string.Empty
                : "; released " + ThemeArc.ExhaustedReason + ": " + string.Join(",", ExhaustedReleases))
            + (acts.Count == 0
                ? string.Empty
                : "; act " + string.Join(",", acts))
            + (Reservation is null ? string.Empty : "; " + Reservation.Summary())
            + "; " + Counters.Summary();
    }
}

/// <summary>
/// SECONDARY-THEMES (2026-11-23): the capability gate's three answers for one family on one beat.
/// <list type="bullet">
/// <item><see cref="None"/> — no act of the family is playable or expected to become playable (no act in the pool, or
/// its only unmet conditions are cast-state readings). The spark is refused <c>no-act-available</c>.</item>
/// <item><see cref="Expected"/> — an act of the family is ineligible NOW, but its only unmet condition is the
/// scene/place/tableau state, so a later beat can make it playable (<see cref="SceneTableau.MaySatisfy"/>). The spark may
/// take the slot; the journal marks it <c>act=expected</c>. D-108 (2026-12-04): a bound role away from the beat's place
/// is CAST, not tableau — <c>presence:&lt;role&gt;</c> disqualifies the act, so the family answers <see cref="None"/>.</item>
/// <item><see cref="Now"/> — an act of the family is eligible and drawable on this beat (counting the ignition fact the
/// spark itself writes). The spark may take the slot.</item>
/// </list>
/// </summary>
public enum ActCapability
{
    None,
    Expected,
    Now,
}

/// <summary>A candidate spark the selector evaluated, with the eligibility it already computed.</summary>
public sealed record SparkCandidate(
    StoryletEntry Storylet,
    string Theme,
    string ThemeClass,
    string? Condition,
    bool Eligible,
    string? Failed,
    string? WifeAgentId,
    string? OtherAgentId,
    string? HusbandAgentId = null,
    /// <summary>
    /// LIVENESS (2026-11-22): the capability answer for the spark's family on this beat, computed by the selector from the
    /// beat's own evaluated acts (<c>StoryletSelector.FamilyActCapability</c>). A spark whose family has no act it can play
    /// — now or by a scene/tableau change — is refused with the named failure <see cref="ThemeIgnition.NoActFailure"/>.
    /// It defaults to <see cref="ActCapability.Now"/> so a fixture that predates liveness keeps measuring the gate it was
    /// written for; the real selector always supplies the computed value.
    /// </summary>
    ActCapability ActCapability = ActCapability.Now,
    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): the SECOND pool slot's agent id (<c>other2</c>) when the spark's beat bound one.
    /// A competition spark reads both men's dyads, so the pass binds both and scores 0 when either is missing. Defaults to
    /// null so every caller that predates the pool keeps its exact behaviour.
    /// </summary>
    string? Other2AgentId = null);

/// <summary>The plan of one beat's ignition pass: the journal, the draws on the separate streams, and the commitment.</summary>
public sealed record ThemeIgnitionPlan(
    ThemeIgnitionReport Report,
    IReadOnlyList<RngDraw> Draws,
    IReadOnlyList<string> ExtraEffects);

/// <summary>
/// THEMES-IGNITE (operator-approved 2026-11-21): themes leave the selection draw and ignite from state. Every beat every
/// eligible spark is tested against a probability read from state on its own stream
/// (<c>select.ignite.&lt;beat&gt;.&lt;sparkId&gt;</c>), the survivors are ranked, and at most one takes a free slot.
/// <para>
/// <b>Two slots, arc-paced life (THEME-ARC 2026-11-21; cap retired 2026-11-23).</b> At most
/// <see cref="ThemeArc.MaxLiveThemes"/> themes are live AT ONCE: the dominant and the secondary slot. A live theme holds
/// its slot until its own arc has moved past it (<see cref="ThemeArc.Past"/>, read from the committed arc instances), it
/// duds (<see cref="ThemeArc.DudBeats"/>), or the night ends: there is no beat deadline for theme life any more, because
/// the chain that used to advance a theme was retired (D-06) and a short clock would kill a theme the night has no way to
/// advance. A released theme still enters a per-theme cooldown of <see cref="CooldownBeats"/> beats.
/// </para>
/// <para>
/// <b>The cap retired (SECONDARY-THEMES, 2026-11-23).</b> The old <c>MaxIgnitionsPerSession = 2</c> made the two slots a
/// session BUDGET as well as a concurrency limit, so once the dominant and the secondary had ignited the night could not
/// change character: the operator's sweep re-scored a higher-probability family every beat and refused it
/// <c>ignition-cap</c> every beat. The slots now limit only how many are live at once; whenever one frees — a dud, an
/// arc-past release, or the night's own pacing — another eligible spark may take it, however late. One dominant at a
/// time, and no third theme live.
/// </para>
/// <para>
/// <b>Class gates.</b> <see cref="ThemeClass.SceneOpening"/> themes ignite only when no scene is open;
/// <see cref="ThemeClass.Ambient"/> themes ignite between scenes; <see cref="ThemeClass.SceneTransforming"/> themes may
/// ignite mid-scene, and then their authored condition is added to the scene brief and the beat's contract without
/// replacing the scene's own contract.
/// </para>
/// <para>
/// <b>Emergent selection (2026-11-23).</b> The pool is every theme bundle: one <c>spark</c> per family in the pack, tested
/// on every beat whatever the session's tendency list contains. Each probability is the family's wife score multiplied by
/// its husband score (<see cref="SparkFormula"/>); the tendency table (<see cref="ThemeWeights"/>) is only a ±15% nudge on
/// that product. An empty tendency list gives the factor 1 and changes nothing else, so the Party's lean can no longer be
/// the reason a theme is absent. The live theme's beats keep the 40% tendency bias they have always had.
/// </para>
/// <para>
/// <b>Arc gates.</b> A spark whose family's arc has moved past it cannot ignite
/// (<c>arc-gate:&lt;arc&gt;:past</c>), and a sanctioned family needs the husband's state before it may ignite
/// (<see cref="ThemeArc.IgnitionBlock"/>).
/// </para>
/// <para>
/// <b>Act reservation.</b> The selector owns it (<see cref="ThemeReservation"/>): one beat slot is reserved for a live
/// theme's act, armed from the ignition beat and re-armed every beat for as long as the theme is live and has not acted
/// (<see cref="ThemeArc.ReservationEveryBeats"/> = 1; the retired window opened three beats late and expired after three
/// beats, which is the measured reason a live theme never acted). A landed act is recorded by the
/// <c>theme-window</c> fact with <c>reservation: 'honoured'</c>, which is what frees the reservation.
/// SECONDARY-THEMES (2026-11-23): the dominant theme keeps first refusal; when it has no eligible act on the beat, or has
/// already acted this scene, the live secondary's eligible act takes the reservation instead, and the beat is journaled
/// with the act's <see cref="ThemeActReason"/>.
/// </para>
/// <para>
/// <b>Liveness (2026-11-22): act, or give the slot back.</b> Two rules make ignition expensive and the slot honest:
/// <list type="number">
/// <item><b>Capability gate at ignition.</b> A spark may take a slot only when at least one act of its family is eligible
/// on that beat, counting the ignition fact the spark would write. A spark whose family cannot act is refused with the
/// named failure <see cref="NoActFailure"/> (<c>no-act-available</c>), journaled on its <see cref="SparkIgnition"/> line,
/// and the slot stays free. It is the engine-side answer to the four families that historically had no acts at all: they
/// can no longer hold a slot they cannot use. SECONDARY-THEMES (2026-11-23): the gate no longer demands that the act be
/// eligible NOW — an act whose only unmet condition is the scene/place/tableau state counts as
/// <see cref="ActCapability.Expected"/> and lets the spark take the slot (journaled <c>act=expected</c>), because a
/// higher-scoring theme must not lose to a lower-scoring one just because its tableau is one beat later.
/// <see cref="SceneTableau"/> is the feasibility read. <b>D-108 (2026-12-04):</b> a CAST reading is not tableau — an act
/// whose family needs a bound role who is in another room is not expected, so a theme can no longer ignite into a scene
/// it has nobody to play with (the measured <c>fling</c> with the other man absent and <c>public-facade</c> with the
/// husband in the kitchen).</item>
/// <item><b>Dud release.</b> If no act of the family lands within <see cref="ThemeArc.DudBeats"/> beats of going live, the
/// theme is released with the named reason <see cref="ThemeArc.DudReason"/> (<c>dud</c>), the slot is freed and the normal
/// per-theme cooldown (<see cref="CooldownBeats"/>) starts from the deadline beat.</item>
/// </list>
/// The two slots still limit concurrency: a dud gives a slot back, and another theme may take it, but never a third at once.
/// </para>
/// <para>
/// <b>Precedence.</b> A live theme's eligible act outranks the escalation reservation: the theme reservation is applied
/// first, so on a beat the ladder's every-third-beat reservation would claim, the theme act takes the slot and every other
/// candidate — the ladder included — is excluded with <c>theme:reserved:&lt;family&gt;</c>. The selector journals the
/// interaction as <see cref="ThemeIgnition.OverEscalation"/> on the reservation line, and the escalation pass stands
/// down explicitly on an honoured theme beat.
/// </para>
/// </summary>
public static class ThemeIgnition
{
    /// <summary>Per-theme cooldown after a theme releases (its after stage, its arc moving past it, or a dud).</summary>
    public const int CooldownBeats = 4;

    /// <summary>
    /// LIVENESS (2026-11-22): the named ignition failure a spark carries when its family has no act eligible on this beat
    /// (counting the ignition fact it would write). The slot stays free and the refusal is journaled on the spark line.
    /// </summary>
    public const string NoActFailure = "no-act-available";

    /// <summary>
    /// LIVENESS (2026-11-22): the journaled precedence value on a theme beat the escalation reservation would otherwise
    /// have claimed — the theme act is drawn and the ladder stands down for that beat.
    /// </summary>
    public const string OverEscalation = "theme-act-over-escalation";

    /// <summary>The <c>theme-window</c> argument that records the reservation decision; <c>honoured</c> means an act landed.</summary>
    public const string ReservationArg = "reservation";

    /// <summary>The reservation value the window fact carries on the beat a theme act was drawn.</summary>
    public const string ReservationHonoured = "honoured";

    /// <summary>
    /// The per-live-theme window fact: whether the theme's next-stage beat was eligible on this beat
    /// (<c>window: 'active'</c>) or not (<c>window: 'paused'</c>). It is the committed record the pause reads.
    /// </summary>
    public const string WindowFactType = "theme-window";

    /// <summary>The window value that says the theme could have acted this beat.</summary>
    public const string WindowActive = "active";

    /// <summary>The window value that says the theme's next-stage beat was ineligible this beat.</summary>
    public const string WindowPaused = "paused";

    /// <summary>The five stage codes in order; the next stage is the following one.</summary>
    public static readonly IReadOnlyList<string> StageCodes = ["spark", "pattern", "risk", "peak", "after"];

    /// <summary>
    /// The stage a theme holds between ignition and its first <c>theme-step</c>: the spark itself is the first beat the
    /// theme plays, so an ignited theme's next stage is <c>spark</c> (not the stage after it).
    /// </summary>
    public const string IgnitedStage = "ignited";

    /// <summary>How strongly a live theme's next-stage beat is pushed by the selection bias.</summary>
    public const decimal DominantAdvanceBias = 2.0m;

    /// <summary>The secondary slot's advance bias (weaker: the dominant theme is the night's spine).</summary>
    public const decimal SecondaryAdvanceBias = 1.5m;

    /// <summary>
    /// EMERGENT-SELECTION (2026-11-23): the scale that turns the wife x husband product into a probability. 0.75 keeps a
    /// perfect pair at 0.75 before the tendency nudge (0.8625 at most), so a theme is likely but never certain, and the
    /// old 0.92 ceiling is never reached by the product itself.
    /// </summary>
    public const decimal SparkProductScale = 0.75m;

    /// <summary>
    /// The most a session's tendency list can move a spark: <c>1 + 0.15 * T</c>, so a promoted family is at most 15% more
    /// likely and a discouraged one at most 15% less. This is the "small optional nudge" the emergent-selection rule
    /// keeps; the list no longer gates which families are tested.
    /// </summary>
    public const decimal SparkTendencyNudge = 0.15m;

    /// <summary>The hard ceiling of a spark's probability (a product of two 0..1 halves scaled by 0.75 and at most 1.15).</summary>
    public const decimal SparkProbabilityCeiling = 0.92m;

    /// <summary>The share of the tendency weight the live theme's beats read. Ignition no longer reads this share; it
    /// reads the same table through <see cref="SparkTendencyNudge"/>.</summary>
    public const decimal LiveTendencyShare = 0.40m;

    /// <summary>The tag prefix that names a theme family.</summary>
    public const string ThemeTagPrefix = "theme:";

    /// <summary>The fact type the ignition engine writes; it is content, so a fact type exists for it.</summary>
    public const string IgnitedFactType = "theme-ignited";

    /// <summary>The fact type the theme storylets write when a stage resolves.</summary>
    public const string StepFactType = "theme-step";

    /// <summary>
    /// The compatibility table: an unordered allowlist of theme pairs that may hold the two slots together. A pair not
    /// listed is NOT compatible ("threesome-exclusion" + "public-facade" is the operator's explicit example), so the
    /// secondary slot can only be taken by a theme whose live companion is named here.
    /// </summary>
    private static readonly IReadOnlySet<string> CompatiblePairs = new HashSet<string>(StringComparer.Ordinal)
    {
        
        // D-260 (2026-12-08, operator ruling): the exhibitionism is a FACILITATOR, not a slot theme. It is exempt from
        // the slot check (see IsFacilitatorTheme) and needs no companion pair; it may display alongside any dominant and
        // its effect is to make the brief/facade/private easier to choose, never to force one.
        // The fling/brief-disappearance pairs below remain the two-theme nights where the display was the companion.
        // D-257 (2026-12-08, operator ruling): the wife-reawakening is removed from the pairings. `wife-reawakening` is
        // not a companion of the public-facade or the exhibitionism; it is its own arc, and the pairing table must not
        // offer it as a second slot.
        // D-249 (2026-12-08, operator ruling): the wife's display during a fling is coherent - the fling is the
        // situation and the exhibitionism is her display behaviour. Without this pair the fling dominant refused the
        // exhibitionism `slots-full` on a free secondary slot, so the display family lost its theme and the night
        // played one display and stopped.
        
        // D-256 (2026-12-08, session a68df937): the situation themes admit the display. D-249 named only the fling; the
        // night's dominant was `brief-disappearance` (a scene-opening theme), the exhibitionism was refused `slots-full`
        // with the second slot free, and no display appeared after the first. The wife's display during a brief
        // disappearance (the party, the cover) is the same "her display behaviour inside the situation", so the pair is
        // named for every situation theme whose night can host it.
        
        // D-270 (2026-12-09, operator): the situation labels have SLOTS. The fling is the night''s situation and the
        // facade/brief are its forms, so a form must be able to take the free secondary beside it - and the two forms
        // beside each other. (The display layer, the exhibitionism, needs none of these: it is not a slot theme.)
        Pair("brief-disappearance", "fling"),
        Pair("fling", "public-facade"),
        Pair("brief-disappearance", "public-facade"),        // THEME-MODEL MIGRATION (2026-11-24): every pair that named `public-discovery` or `public-facade-exhibition` is
        // removed with those families. Discovery is not a theme (THEME-MODEL §1 principle 4) — it is the branch where the
        // husband finds out, carried by the discovery acts rather than by a live slot — so it can never be the companion
        // of a running theme. No NEW pair is invented: the four themes the pack gained (affair, fling, competition,
        // collection) have no allowlisted companion today, and a companion is a design decision, not a migration. The
        // table stays an allowlist, so a pair nobody names is refused by `slots-full` (strict, never guessed).
    };

    /// <summary>The pairs the report shows as explicitly incompatible (the table is an allowlist; these are named for the operator).</summary>
    private static readonly IReadOnlySet<string> IncompatiblePairs = new HashSet<string>(StringComparer.Ordinal)
    {
        Pair("threesome-exclusion", "public-facade"),
        Pair("threesome-exclusion", "stag-vixen"),
        Pair("threesome-exclusion", "exhibitionism"),
        // THEME-MODEL MIGRATION (2026-11-24): the three pairs that named the deleted families are removed with them. In
        // particular `threesome-exclusion|public-discovery` is moot rather than deleted as a rule: a cuckold night's
        // husband KNOWS, and the discovery acts refuse a night where `encouragement-known` is committed, so the branch
        // cannot fire on that night even though no theme slot is involved.
        // THE AFFAIR AND THE FLING (2026-11-23): the same situation seen from different histories. `lovers-before` is
        // the one state that separates them — the Fling's acts refuse it and the Affair's acts require it — so no state
        // can satisfy both act tables, and the two sparks' preconditions are exact negations. The pair is named here for
        // the operator rather than left to the allowlist: a night cannot be both, for the same reason it cannot be both
        // histories.
        Pair("affair", "fling"),
        // THE COLLECTION (2026-11-23): competition is two men courting her and NEITHER CHOSEN; the collection is two men
        // already had and JUGGLED. The first ends at `chose` (one chosen, one left out) and the second requires a lover
        // established with each; no state can satisfy both act tables, so the pair is named rather than left to the
        // allowlist (the same treatment as affair|fling).
        Pair("competition", "collection"),
    };

    /// <summary>The full compatibility table, for the report and the tests: every allowlisted pair, ordinal.</summary>
    public static IReadOnlyList<string> CompatibleTable()
    {
        var pairs = new List<string>(CompatiblePairs);
        pairs.AddRange(CompatiblePairs);
        pairs.Sort(StringComparer.Ordinal);
        return pairs;
    }

    /// <summary>The explicitly incompatible pairs, for the report and the tests.</summary>
    public static IReadOnlyList<string> IncompatibleTable()
    {
        var pairs = new List<string>(IncompatiblePairs);
        pairs.Sort(StringComparer.Ordinal);
        return pairs;
    }

    /// <summary>True when two theme families may hold the two slots together.</summary>
    public static bool Compatible(string first, string second)
        => CompatiblePairs.Contains(Pair(first, second));

    /// <summary>The class a theme storylet declares; every theme entry must declare one (checked by the schema validator).</summary>
    public static ThemeClass ClassOf(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.ThemeClass switch
        {
            "scene-opening" => ThemeClass.SceneOpening,
            "scene-transforming" => ThemeClass.SceneTransforming,
            "ambient" => ThemeClass.Ambient,
            _ => throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"theme storylet declares themeClass '{storylet.ThemeClass}'; expected scene-opening, "
                + "scene-transforming or ambient."),
        };
    }

    /// <summary>The class label the payload carries.</summary>
    public static string ClassLabel(ThemeClass themeClass) => themeClass switch
    {
        ThemeClass.SceneOpening => "scene-opening",
        ThemeClass.SceneTransforming => "scene-transforming",
        ThemeClass.Ambient => "ambient",
        _ => throw new ArgumentOutOfRangeException(nameof(themeClass)),
    };

    /// <summary>The family a theme storylet belongs to, from its single <c>theme:</c> tag, or null for a non-theme entry.</summary>
    public static string? FamilyOf(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        foreach (var tag in storylet.Tags)
        {
            if (tag.StartsWith(ThemeTagPrefix, StringComparison.Ordinal) && tag.Length > ThemeTagPrefix.Length)
            {
                return tag[ThemeTagPrefix.Length..];
            }
        }

        return null;
    }

    /// <summary>
    /// The one tendency weight table: for each theme family, the sum of the enabled tendencies' weight for that family's
    /// <c>theme:</c> tag. Both consumers read it; the ordinary tag-sum is never used for a theme entry.
    /// </summary>
    public static IReadOnlyDictionary<string, decimal> ThemeWeights(
        IReadOnlyList<TendencyBundleEntry> tendencies,
        SessionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(tendencies);
        ArgumentNullException.ThrowIfNull(settings);

        var bundles = new SortedDictionary<string, TendencyBundleEntry>(StringComparer.Ordinal);
        foreach (var bundle in tendencies)
        {
            if (!bundles.TryAdd(bundle.Id, bundle))
            {
                throw new DramaConfigurationException("DRAMA-CFG-002", $"Kind='TendencyBundle', EntryId='{bundle.Id}': duplicate entry.");
            }
        }

        var weights = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var setting in settings.Tendencies)
        {
            if (!bundles.TryGetValue(setting.TendencyId, out var bundle))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='TendencyBundle', EntryId='{setting.TendencyId}': no resolved tendency bundle.");
            }

            // D-087: a disabled theme contributes no weight at all, so it has no family in the table - which is also what the
            // selector's spark pool uses to decide whether a family may be collected.
            if (bundle.Payload.Disabled)
            {
                continue;
            }

            foreach (var tagWeight in bundle.Payload.TagWeights)
            {
                if (!tagWeight.Tag.StartsWith(ThemeTagPrefix, StringComparison.Ordinal)
                    || tagWeight.Tag.Length == ThemeTagPrefix.Length)
                {
                    continue;
                }

                var family = tagWeight.Tag[ThemeTagPrefix.Length..];
                weights.TryGetValue(family, out var current);
                weights[family] = current + setting.Weight * tagWeight.Weight;
            }
        }

        return weights;
    }

    /// <summary>The 40% live-beat consumer: the tendency bias for a live theme's next-stage storylet.</summary>
    public static decimal LiveTendencyBias(decimal rawWeight, decimal influence)
    {
        var clamped = rawWeight;
        if (clamped < -1m)
        {
            clamped = -1m;
        }

        if (clamped > 1m)
        {
            clamped = 1m;
        }

        return 1m + influence * LiveTendencyShare * clamped;
    }

    /// <summary>
    /// EMERGENT-SELECTION (2026-11-23): the one probability expression.
    /// <c>p = clamp(SparkProductScale * W * H * (1 + SparkTendencyNudge * clamp(T, -1, 1)), 0, SparkProbabilityCeiling)</c>
    /// where W is the wife's score and H the husband's, each in 0..1 from the family's <see cref="SparkFormula"/>.
    /// <para>
    /// <b>Why a product.</b> THEME-MODEL §1 principle 3: every theme needs both a wife component and a husband component,
    /// multiplied. A zero on either side makes p exactly 0, so the tendency term can never resurrect a theme the cast
    /// does not support. The old expression was a SUM with a 0.60-wt tendency term that dominated both the hot and cold
    /// states; a family absent from the session's tendency list was therefore effectively switched off (its ignition
    /// probability collapsed to base+heat). That is the gate this release removes: the list is now a ±15% nudge on the
    /// product and nothing else.
    /// </para>
    /// </summary>
    public static decimal Probability(decimal wifeScore, decimal husbandScore, decimal tendency)
    {
        var product = Clamp01(wifeScore) * Clamp01(husbandScore);
        var nudge = TendencyNudge(tendency);
        var value = SparkProductScale * product * nudge;
        if (value < 0m)
        {
            return 0m;
        }

        return value > SparkProbabilityCeiling ? SparkProbabilityCeiling : value;
    }

    /// <summary>
    /// THE SPARK CALIBRATION (2026-11-24): the same product and nudge as <see cref="Probability"/>, multiplied by the
    /// family's <see cref="SparkFormula.Prior"/> and re-clamped to <see cref="SparkProbabilityCeiling"/>.
    /// <c>p = clamp(Prior * 0.75 * W * H * (1 + 0.15 * clamp(T, -1, 1)), 0, 0.92)</c>.
    /// <para>
    /// <b>Why a prior and not another term.</b> The matrix showed families whose terms are FLAT or zero at genesis (the
    /// affair's lying/suspicion history, the legacy discovery branch) can never be ranked by their own weights alone: a
    /// weight change would have to make the family's non-zero terms absurdly dominant, and would still not separate two
    /// casts that share the same flat seeds. The prior is a family-level scale, so it moves the family and nothing else.
    /// It cannot make a zero half non-zero (the product is still first), it is not a tendency (the session's list is still
    /// only the ±15% nudge), and it is not a cast reading — the same prior applies to every session.
    /// </para>
    /// </summary>
    public static decimal PriorProbability(
        decimal wifeScore,
        decimal husbandScore,
        decimal tendency,
        decimal prior)
    {
        var value = Probability(wifeScore, husbandScore, tendency) * prior;
        if (value < 0m)
        {
            return 0m;
        }

        return value > SparkProbabilityCeiling ? SparkProbabilityCeiling : value;
    }

    /// <summary>
    /// The small optional nudge a session's tendency list applies to the spark product: <c>1 + 0.15 * clamp(T, -1, 1)</c>,
    /// i.e. at most ±15%. The table's raw weight is the same one the live theme's beats read (see
    /// <see cref="LiveTendencyBias"/>), so the pack has one weight model; the ignition side simply reads it as a nudge
    /// instead of a term. An empty tendency list gives T = 0 and a factor of exactly 1.
    /// </summary>
    public static decimal TendencyNudge(decimal tendency)
        => 1m + SparkTendencyNudge * ClampSigned(tendency);

    /// <summary>The side of the product that limited the spark: the smaller score, "neither" when both are zero.</summary>
    public static string DominantSide(decimal wifeScore, decimal husbandScore)
    {
        if (wifeScore <= 0m && husbandScore <= 0m)
        {
            return "neither";
        }

        return wifeScore <= husbandScore ? "wife" : "husband";
    }

    /// <summary>
    /// The role bindings one spark's formula is evaluated under. Only the roles the spark actually bound are present: a
    /// formula that reads <c>agent(husband)</c> on a spark with no husband bound is skipped before evaluation (the score
    /// is 0), which is why no CEL path here can throw on a missing role.
    /// </summary>
    private static SortedDictionary<string, object> RoleBindings(SparkCandidate spark)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        if (spark.WifeAgentId is not null)
        {
            bindings["wife"] = spark.WifeAgentId;
        }

        if (spark.OtherAgentId is not null)
        {
            bindings["other"] = spark.OtherAgentId;
        }

        if (spark.Other2AgentId is not null)
        {
            bindings["other2"] = spark.Other2AgentId;
        }

        if (spark.HusbandAgentId is not null)
        {
            bindings["husband"] = spark.HusbandAgentId;
        }

        return bindings;
    }

    private static decimal ClampSigned(decimal value)
    {
        if (value < -1m)
        {
            return -1m;
        }

        if (value > 1m)
        {
            return 1m;
        }

        return value;
    }

    /// <summary>
    /// The theme-state read a beat with NO DRAW still journals (LIVENESS, 2026-11-23). A scheduled closing step runs no
    /// spark test, so before this it carried no report at all — and a live theme whose dud deadline fell on the night's
    /// last beat was never released and never journaled. Measured: the collection theme ignited on beat 48 of a 54-beat
    /// night and the 54th beat was the closing, so neither an act, a dud nor a decay was ever recorded. The release is a
    /// STATE read (the same <see cref="Read"/> the drawn beats use), never a draw, so this is the same answer on a beat
    /// that planned nothing. Null when the read releases nothing, which keeps every ordinary closing plan's shape.
    /// </summary>
    public static ThemeIgnitionReport? ReleaseReport(
        IReadOnlyList<Fact> facts,
        int stepIndex,
        IReadOnlyList<ArcInstance>? arcs = null)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var state = Read(facts, stepIndex, arcs);
        if (state.DudReleases.Count == 0 && state.Decayed.Count == 0 && state.ExhaustedReleases.Count == 0)
        {
            return null;
        }

        return new ThemeIgnitionReport(
            stepIndex,
            [],
            null,
            null,
            null,
            [],
            state.Decayed)
        {
            DudReleases = state.DudReleases,
            ExhaustedReleases = state.ExhaustedReleases,
        };
    }

    /// <summary>
    /// Reads the live theme state from committed facts. A theme is live from its <c>theme-ignited</c> fact until its
    /// <c>after</c> stage commits, its own arc has moved past it (when the caller supplies the committed arcs), or it
    /// duds, or has had no act for <see cref="ThemeArc.DudBeats"/> beats after its last act. LIVENESS (2026-11-22, sliding
    /// since 2026-11-24): a theme with no act is released with the named reason <see cref="ThemeArc.DudReason"/> at
    /// <c>max(ignition, last act) + DudBeats</c>; its slot is free from that read on and its cooldown starts at the
    /// deadline. The release is DERIVED from the same
    /// facts (never a stored flag), so a replay or a resume agrees with the original pass; the beat it happens on is
    /// reported in <see cref="ThemeState.DudReleases"/>. The cooldown head is <c>releaseStep + CooldownBeats</c>. The
    /// session's ignition count and the step each theme's act landed on are read from the same facts.
    /// </summary>
    public static ThemeState Read(IReadOnlyList<Fact> facts, int stepIndex, IReadOnlyList<ArcInstance>? arcs = null)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var live = new SortedDictionary<string, LiveTheme>(StringComparer.Ordinal);
        var cooldown = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var decayed = new List<string>();
        var lastActStep = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var actCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var themePairs = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var sceneOpenStep = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var sceneCloseStep = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var exhaustedReleases = new List<string>();
        var ignitionCount = 0;

        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, StepFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("theme", out var stepTheme)
                && stepTheme is string stepFamily
                && fact.Args.TryGetValue("code", out var code)
                && code is string stage)
            {
                // EXHAUSTION (2026-11-24): the act's dyad is captured so the release can tell whether the theme's
                // current scene has closed. A step fact is the only committed pair record the theme acts leave.
                if (fact.Args.TryGetValue("a", out var stepA)
                    && stepA is string first
                    && fact.Args.TryGetValue("b", out var stepB)
                    && stepB is string second)
                {
                    themePairs[stepFamily] = Pair(first, second);
                }

                if (live.TryGetValue(stepFamily, out var current))
                {
                    live[stepFamily] = current with { Stage = stage, LastStageStep = fact.StepIndex };
                }
            }
            else if (string.Equals(fact.FactTypeId, IgnitedFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("theme", out var ignitedTheme)
                && ignitedTheme is string family
                && fact.Args.TryGetValue("slot", out var slotValue)
                && slotValue is string slotText)
            {
                ignitionCount++;
                var themeClass = fact.Args.TryGetValue("class", out var classValue) && classValue is string classText
                    ? classText
                    : "scene-transforming";
                live[family] = new LiveTheme(
                    family,
                    string.Equals(slotText, "dominant", StringComparison.Ordinal) ? ThemeSlot.Dominant : ThemeSlot.Secondary,
                    themeClass,
                    fact.StepIndex,
                    IgnitedStage,
                    fact.StepIndex);
            }
            else if (string.Equals(fact.FactTypeId, WindowFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("theme", out var windowTheme)
                && windowTheme is string windowFamily
                && fact.Args.TryGetValue(ReservationArg, out var reservationValue)
                && reservationValue is string reservationText
                && string.Equals(reservationText, ReservationHonoured, StringComparison.Ordinal))
            {
                actCounts.TryGetValue(windowFamily, out var actCount);
                actCounts[windowFamily] = actCount + 1;
                if (!lastActStep.TryGetValue(windowFamily, out var last) || fact.StepIndex > last)
                {
                    lastActStep[windowFamily] = fact.StepIndex;
                }
            }
            else if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var openA) && openA is string openFirst
                && fact.Args.TryGetValue("b", out var openB) && openB is string openSecond)
            {
                sceneOpenStep[Pair(openFirst, openSecond)] = fact.StepIndex;
            }
            else if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("a", out var closeA) && closeA is string closeFirst
                && fact.Args.TryGetValue("b", out var closeB) && closeB is string closeSecond)
            {
                sceneCloseStep[Pair(closeFirst, closeSecond)] = fact.StepIndex;
            }
        }

        var released = new List<string>();
        var duds = new List<string>();
        foreach (var pair in live.ToList())
        {
            var theme = pair.Value;
            var resolved = string.Equals(theme.Stage, "after", StringComparison.Ordinal);
            var past = !resolved && ThemeArc.Past(theme.Theme, arcs);
            // LIVENESS / STALL (2026-11-24): the dud deadline is a SLIDING window from the last committed act, not a
            // one-shot test of "did the theme ever act in its first six beats". The old `acted` test counted an act on the
            // ignition beat (or at step 7) as forever satisfying the deadline, so a theme that acted once and then could
            // not act again stayed live until the night ended: measured session 35d34bd0 (stag-vixen ignited at 3, acts at
            // 3 and 7, no act 8..24, dud empty every beat). The deadline is now
            // `max(ignition, last act) + DudBeats`; the theme gets a full DudBeats of silence after its last act, and a
            // theme that never acts gets ignition + DudBeats exactly as before.
            var lastAct = lastActStep.TryGetValue(theme.Theme, out var knownLastAct)
                ? knownLastAct
                : theme.IgnitedStep;
            var deadline = Math.Max(theme.IgnitedStep, lastAct) + ThemeArc.DudBeats;
            var dud = !resolved && !past && stepIndex >= deadline;

            // EXHAUSTION (2026-11-24): the theme has said what it has to say. It needs at least
            // ThemeArc.ExhaustedActs committed acts AND either a closed scene (the scene-open/close pair for the theme's
            // own dyad) or ThemeArc.ExhaustedIdleBeats beats without an act. The release is derived from the same facts a
            // replay reads; it is not a stored flag. A theme with no pair/scene facts falls back to the idle clause. The
            // release STEP is deterministic (the earlier of the scene's close and the idle deadline), so the event is
            // journaled exactly once, like the dud's deadline.
            actCounts.TryGetValue(theme.Theme, out var actCount);
            var lastActForIdle = lastActStep.TryGetValue(theme.Theme, out var lastKnown) ? lastKnown : theme.IgnitedStep;
            var idleReleaseAt = lastActForIdle + ThemeArc.ExhaustedIdleBeats;
            var sceneClosedAt = int.MaxValue;
            if (themePairs.TryGetValue(theme.Theme, out var dyad))
            {
                var sceneOpen = sceneOpenStep.TryGetValue(dyad, out var openStep) ? openStep : int.MinValue;
                var sceneClose = sceneCloseStep.TryGetValue(dyad, out var closeStep) ? closeStep : int.MinValue;
                if (sceneClose >= sceneOpen)
                {
                    // A pair with no scene facts counts as "no open scene": the release lands on the act.
                    sceneClosedAt = Math.Max(lastActForIdle, sceneClose == int.MinValue ? lastActForIdle : sceneClose);
                }
            }

            var releaseAt = Math.Min(sceneClosedAt, idleReleaseAt);
            var exhausted = !resolved
                && !past
                && !dud
                && actCount >= ThemeArc.ExhaustedActs
                && stepIndex >= releaseAt;
            if (!resolved && !past && !dud && !exhausted)
            {
                continue;
            }

            live.Remove(pair.Key);
            released.Add(pair.Key);
            // The dud is the only release whose step is a deadline rather than a fact's own step: the theme went silent
            // for DudBeats after its last act (or never acted), so the cooldown starts at the sliding deadline (a fixed
            // step, so a repeat read gives the same head).
            // A theme that releases at its after stage is on cooldown from that beat; one whose arc has moved past it or
            // is exhausted is on cooldown from its deterministic release step. Two clocks cannot overlap: the theme is gone.
            cooldown[pair.Key] = (dud ? deadline : past ? stepIndex : exhausted ? releaseAt : theme.LastStageStep) + CooldownBeats;
            if (past)
            {
                decayed.Add(pair.Key);
            }

            // The release is idempotent (it is re-derived on every read after the deadline), but the EVENT is the deadline
            // beat: `DudReleases` is a one-beat record, so a counter that adds it once per beat cannot inflate. A journal
            // written on the normal consecutive beat sequence always visits that beat; a read that somehow skips it still
            // releases the theme (state stays correct) and simply does not re-date the event.
            if (dud && stepIndex == deadline)
            {
                duds.Add(pair.Key);
            }

            if (exhausted && stepIndex == releaseAt)
            {
                exhaustedReleases.Add(pair.Key);
            }
        }

        var ordered = new List<LiveTheme>(live.Values);
        ordered.Sort((left, right) =>
        {
            var slot = left.Slot.CompareTo(right.Slot);
            return slot != 0 ? slot : string.CompareOrdinal(left.Theme, right.Theme);
        });

        return new ThemeState(ordered, cooldown, decayed, stepIndex)
        {
            IgnitionCount = ignitionCount,
            LastActStep = lastActStep,
            DudReleases = duds,
            ExhaustedReleases = exhaustedReleases,
        };
    }

    /// <summary>
    /// The most recent theme that ignited into the dominant slot, live or already released, or null when none did. The
    /// completion preference reads it (THEME-ARC §5) so a dominant theme whose own arc just reached its basin — the very
    /// beat that releases it — still names the ending.
    /// </summary>
    public static string? LastDominant(IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        string? dominant = null;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, IgnitedFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("theme", out var themeValue)
                && themeValue is string theme
                && fact.Args.TryGetValue("slot", out var slotValue)
                && slotValue is string slot
                && string.Equals(slot, "dominant", StringComparison.Ordinal))
            {
                dominant = theme;
            }
        }

        return dominant;
    }

    /// <summary>
    /// Runs one beat's ignition pass. Every spark is tested on its own stream; the survivors are ranked and at most one
    /// takes a free slot (the dominant slot first, else the secondary when the dominant companion is compatible). The
    /// pass also reports every live theme's arc reading. <paramref name="arcs"/> is the committed arc state, read by the
    /// per-family arc gate (<see cref="ThemeArc.IgnitionBlock"/>); null means a caller with no arc state (a fixture),
    /// which never refuses a spark on its arc.
    /// <para>
    /// LIVENESS (2026-11-22): the gate order is not-eligible → already-live → cooldown → arc-gate → class-gate →
    /// <c>no-act-available</c> → slots-full. The capability gate sits after every gate that is about the spark's own
    /// admissibility and before the slot arithmetic, so a family that cannot act is refused by its own name rather than
    /// hidden behind "slots-full"; a spark already blocked by a real gate keeps that reason.
    /// </para>
    /// <para>
    /// SECONDARY-THEMES (2026-11-23): <c>ignition-cap</c> is GONE from that order. The two slots limit how many themes are
    /// live at once (the last check, <c>slots-full</c>), not how many may ignite in a session, so a slot freed by a dud or
    /// an arc-past release can be taken on any later beat. The capability gate accepts an act that is
    /// <see cref="ActCapability.Expected"/> as well as one that is playable now, and journals the difference as
    /// <c>act=expected</c>.
    /// </para>
    /// </summary>
    public static ThemeIgnitionPlan Plan(
        IReadOnlyList<SparkCandidate> sparks,
        ThemeState state,
        ICelState view,
        bool sceneOpen,
        IReadOnlyDictionary<string, decimal> themeWeights,
        int stepIndex,
        ulong sessionSeed,
        IReadOnlyList<ArcInstance>? arcs = null,
        string? situationTheme = null)
    {
        ArgumentNullException.ThrowIfNull(sparks);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(themeWeights);

        var draws = new List<RngDraw>();
        var journal = new List<SparkIgnition>(sparks.Count);
        var caught = new List<(SparkCandidate Spark, SparkIgnition Ignition)>();
        var live = new List<LiveTheme>(state.Live);

        foreach (var spark in sparks)
        {
            var themeClass = ParseClass(spark.ThemeClass);
            themeWeights.TryGetValue(spark.Theme, out var weight);
            // D-268 (2026-12-09, operator): the scene's own FORM is not a drawn theme. A facade scene IS the facade form
            // and a brief scene IS the brief form; the label is forced on every beat of that kind, so the form can
            // actually happen. It takes the free situation slot (D-267) and none of the spark's eligibility blocks apply:
            // a form is not a candidate, it is what the scene already is.

            // EMERGENT-SELECTION (2026-11-23): the probability is the WIFE half times the HUSBAND half, both read from
            // live state by the family's formula. No side alone can produce a theme, and the tendency weight is only the
            // small multiplicative nudge inside Probability — never a gate on which families are tested.
            // STAG COMPLETE (2026-11-23): BOTH halves need BOTH principals bound. A formula's wife half may read the
            // MARRIAGE DYAD (theme 6's "the marriage's love" does), so an unbound husband leaves the wife's expression
            // unreadable — not merely the husband's. A spark whose cast is incomplete has no probability on either half,
            // which is the same answer the product gave before (a missing husband was already a zero on his half) and
            // keeps a family whose wife half reads him from throwing on a fixture or a half-built cast.
            var formula = SparkFormulas.For(spark.Theme);
            var bindings = RoleBindings(spark);
            var wifeBound = spark.WifeAgentId is not null && bindings.ContainsKey("wife");
            var husbandBound = spark.HusbandAgentId is not null && bindings.ContainsKey("husband");
            // AWAKENING COMPLETE (2026-11-23): a half that reads `agent(other)` (theme 5's "a skilled lover") also needs the
            // other man bound. The spark's own cast normally binds him — the awakening spark's precondition is a pair
            // predicate — but a half-built candidate must score 0 rather than throw inside selection.
            var otherBound = !formula.ReadsOther || (spark.OtherAgentId is not null && bindings.ContainsKey("other"));
            var other2Bound = !formula.ReadsSecondOther
                || (spark.Other2AgentId is not null && bindings.ContainsKey("other2"));
            var wifeScore = wifeBound && husbandBound && otherBound && other2Bound
                ? formula.WifeScore(view, bindings)
                : 0m;
            var husbandScore = husbandBound
                ? formula.HusbandScore(view, bindings)
                : 0m;
            var product = wifeScore * husbandScore;
            var probability = PriorProbability(wifeScore, husbandScore, weight, formula.Prior);
            var dominant = DominantSide(wifeScore, husbandScore);

            var stream = IgnitionStream(stepIndex, spark.Storylet.Id);
            var draw = Draw(stream, sessionSeed, stepIndex, spark.Theme);
            draws.Add(draw);

            string? blocked = null;
            if (!spark.Eligible)
            {
                blocked = "not-eligible" + (spark.Failed is null ? string.Empty : ":" + spark.Failed);
            }
            else if (LiveContains(live, spark.Theme))
            {
                blocked = "already-live";
            }
            else if (state.CooldownUntil.TryGetValue(spark.Theme, out var until) && stepIndex < until)
            {
                blocked = "cooldown";
            }
            else if (ThemeArc.IgnitionBlock(spark.Theme, arcs, spark.HusbandAgentId, view) is { } arcBlock)
            {
                blocked = arcBlock;
            }
            else if (themeClass == ThemeClass.SceneOpening && sceneOpen)
            {
                blocked = "class-gate:scene-open";
            }
            else if (themeClass == ThemeClass.Ambient && sceneOpen)
            {
                blocked = "class-gate:between-scenes";
            }
            else if (spark.ActCapability == ActCapability.None)
            {
                // LIVENESS §1, SECONDARY-THEMES (2026-11-23): a spark may take a slot when at least one act of its family
                // is eligible now (counting the ignition fact the spark would write) OR is EXPECTED to become eligible by
                // a change of scene/place/tableau state. Only a family with neither — no act in the pool, or only
                // cast-state-blocked acts — is refused by name, and the slot stays free.
                blocked = NoActFailure;
            }
            else if (!CanTakeSlot(live, spark.Theme) && !IsFacilitatorTheme(spark.Theme))
            {
                // SECONDARY-THEMES (2026-11-23): the only concurrency limit left. Both slots are live (or the live
                // dominant is not compatible with this family), so the spark cannot take one now — the slot, not a
                // session budget, is what refuses it. A freed slot is retried on every later beat.
                //
                // D-246 (2026-12-08, session 2f921cd8): the SCENE'S OWN SITUATION THEME is exempt. The scene kind is
                // facade (the husband present) but the fling — the affair's label — held the dominant and its class
                // refused the public-facade spark `slots-full`; the facade acts then failed `theme-ignited` on every
                // beat and the session played display/observer/act instead. The situation's label is not a competing
                // family; it takes the free secondary and is forced on (below).
                blocked = "slots-full";
            }

            var isCaught = blocked is null && draw.Value < probability;
            var ignition = new SparkIgnition(
                spark.Storylet.Id,
                spark.Theme,
                probability,
                draw.Value,
                isCaught,
                dominant,
                blocked,
                wifeScore,
                husbandScore,
                product,
                formula.WifeCel,
                formula.HusbandCel,
                blocked is null && spark.ActCapability == ActCapability.Expected);
            journal.Add(ignition);
            if (isCaught)
            {
                caught.Add((spark, ignition));
            }
        }

        caught.Sort((left, right) =>
        {
            var probability = right.Ignition.Probability.CompareTo(left.Ignition.Probability);
            return probability != 0
                ? probability
                : string.CompareOrdinal(left.Ignition.SparkId, right.Ignition.SparkId);
        });

        string? ignitedTheme = null;
        ThemeSlot? ignitedSlot = null;
        string? sceneCondition = null;
        foreach (var survivor in caught)
        {
            // D-267 (2026-12-09, operator ruling): the scene's own SITUATION LABEL is not a competing theme - it may take
            // the free secondary slot even when the dominant is not in its pairing table, because it names where the beat
            // happens, not what the night is. The fling (the night's situation) therefore cannot starve the facade/brief.
            var slot = FreeSlot(live, survivor.Spark.Theme);
            if (slot is null)
            {
                continue;
            }

            ignitedTheme = survivor.Spark.Theme;
            ignitedSlot = slot.Value;
            live.Add(new LiveTheme(
                survivor.Spark.Theme,
                slot.Value,
                ClassLabel(ParseClass(survivor.Spark.ThemeClass)),
                stepIndex,
                IgnitedStage,
                stepIndex));
            if (slot.Value == ThemeSlot.Secondary && sceneOpen)
            {
                sceneCondition = survivor.Spark.Condition;
            }
            else if (slot.Value == ThemeSlot.Dominant && sceneOpen && ParseClass(survivor.Spark.ThemeClass) == ThemeClass.SceneTransforming)
            {
                sceneCondition = survivor.Spark.Condition;
            }

            break;
        }

        var advances = new List<ThemeAdvance>();
        foreach (var theme in live)
        {
            if (string.Equals(theme.Stage, "after", StringComparison.Ordinal))
            {
                continue;
            }

            // THEME-ARC: a live theme no longer has a beat deadline. "Expired" is the arc reading: the family is past
            // when its own arc rests in a basin or records a past milestone.
            var index = IndexOfStage(theme.Stage);
            advances.Add(new ThemeAdvance(
                theme.Theme,
                theme.Slot,
                theme.Stage,
                StageCodes[Math.Min(index + 1, StageCodes.Count - 1)],
                ThemeArc.Past(theme.Theme, arcs)));
        }

        var extraEffects = new List<string>();
        if (ignitedTheme is not null && ignitedSlot is not null)
        {
            extraEffects.Add(
                $"fact('{IgnitedFactType}', {{theme: '{ignitedTheme}', slot: '"
                + (ignitedSlot == ThemeSlot.Dominant ? "dominant" : "secondary")
                + $"', class: '{ThemeClassOf(ignitedTheme, sparks)}', step: {stepIndex}}}, channel: 'Private')");
        }

        var report = new ThemeIgnitionReport(
            stepIndex,
            journal,
            ignitedTheme,
            ignitedSlot,
            sceneCondition,
            advances,
            state.Decayed)
        {
            // LIVENESS: the slot(s) handed back on this beat because no act landed in time. The selector adds the act
            // families and the running counters once the draw has chosen the beat.
            DudReleases = state.DudReleases,
            // EXHAUSTION: the slot(s) handed back because the theme said what it had to say. The freed slot is in
            // `state` for this beat's slot arithmetic; the release event is journaled here.
            ExhaustedReleases = state.ExhaustedReleases,
        };
        return new ThemeIgnitionPlan(report, draws, extraEffects);
    }

    /// <summary>The stream name of one spark's ignition roll: <c>select.ignite.&lt;beat&gt;.&lt;sparkId&gt;</c>.</summary>
    public static string IgnitionStream(int stepIndex, string sparkId)
        => "select.ignite." + stepIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) + "." + sparkId;

    /// <summary>
    /// D-246 (2026-12-08): is this spark the SCENE'S OWN SITUATION theme (the public-facade label for a facade scene)?
    /// Such a theme is exempt from the dominant's class incompatibility and is forced on when its spark is admissible,
    /// so the scene's situation can actually label itself.
    /// </summary>
    private static bool IsSituationTheme(string theme, string? situationTheme)
        => situationTheme is not null && string.Equals(theme, situationTheme, StringComparison.Ordinal);

    /// <summary>
    /// D-260 (2026-12-08, operator ruling): THE FACILITATOR. The exhibitionism is the display layer, not a slot theme.
    /// It may display alongside any dominant, repeats across the night (once per display family), and the other man's
    /// response is part of each display. It is EXEMPT from `CanTakeSlot` but is never forced: its own spark still draws,
    /// and its effect is to make the brief/facade/private easier to choose - never to route or force the next beat.
    /// </summary>
    public static bool IsFacilitatorTheme(string theme)
        => string.Equals(theme, "exhibitionism", StringComparison.Ordinal);

    /// <summary>The next stage after a stage code, or the same code for the final stage (callers release on "after").</summary>
    public static string NextStage(string stage)
    {
        if (string.Equals(stage, IgnitedStage, StringComparison.Ordinal))
        {
            return StageCodes[0];
        }

        var index = IndexOfStage(stage);
        return StageCodes[Math.Min(index + 1, StageCodes.Count - 1)];
    }

    private static RngDraw Draw(string stream, ulong sessionSeed, int beat, string theme)
    {
        var value = RandomStreams.Uniform(RandomStreams.Draw(RandomStreams.StreamSeed(sessionSeed, stream), 0));
        return new RngDraw(stream, 0, value, "ignite:" + theme + "@" + beat.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static bool LiveContains(IReadOnlyList<LiveTheme> live, string theme)
    {
        foreach (var entry in live)
        {
            if (string.Equals(entry.Theme, theme, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The slot a theme could take now, or null: a free dominant slot always, a free secondary slot only when the live
    /// dominant theme is compatible with it.
    /// </summary>
    /// <summary>
    /// D-267: the slot a SITUATION LABEL may take - the dominant slot when nothing is live, else the free secondary.
    /// Deliberately blind to the pairing table: the label is where the beat happens, not a competing family.
    /// </summary>
    private static ThemeSlot? FreeSituationSlot(IReadOnlyList<LiveTheme> live)
    {
        var hasDominant = false;
        var hasSecondary = false;
        foreach (var entry in live)
        {
            if (IsFacilitatorTheme(entry.Theme))
            {
                continue;
            }

            if (entry.Slot == ThemeSlot.Dominant)
            {
                hasDominant = true;
            }
            else
            {
                hasSecondary = true;
            }
        }

        if (!hasDominant)
        {
            return ThemeSlot.Dominant;
        }

        return hasSecondary ? null : ThemeSlot.Secondary;
    }

    private static ThemeSlot? FreeSlot(IReadOnlyList<LiveTheme> live, string theme)
    {
        // D-270 (2026-12-09, operator: "facade, brief have slots, exhibitionism is allowed without a slot"): the DISPLAY
        // layer takes no slot - it is allowed to happen beside any dominant (Compatible returns true for it) and its own
        // draw decides, so it can never be forced by a reservation. The situation labels (facade/brief) are ordinary slot
        // themes and compete for the two slots like every other family.
        if (IsFacilitatorTheme(theme))
        {
            return null;
        }

        LiveTheme? dominant = null;
        LiveTheme? secondary = null;
        foreach (var entry in live)
        {
            if (entry.Slot == ThemeSlot.Dominant)
            {
                dominant = entry;
            }
            else
            {
                secondary = entry;
            }
        }

        if (dominant is null)
        {
            return ThemeSlot.Dominant;
        }

        if (secondary is not null)
        {
            return null;
        }

        return Compatible(dominant.Theme, theme) ? ThemeSlot.Secondary : null;
    }

    private static bool CanTakeSlot(IReadOnlyList<LiveTheme> live, string theme) => FreeSlot(live, theme) is not null;

    private static ThemeClass ParseClass(string value) => value switch
    {
        "scene-opening" => ThemeClass.SceneOpening,
        "scene-transforming" => ThemeClass.SceneTransforming,
        "ambient" => ThemeClass.Ambient,
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"theme class '{value}' is not one of scene-opening, scene-transforming, ambient."),
    };

    private static string ThemeClassOf(string theme, IReadOnlyList<SparkCandidate> sparks)
    {
        foreach (var spark in sparks)
        {
            if (string.Equals(spark.Theme, theme, StringComparison.Ordinal))
            {
                return spark.ThemeClass;
            }
        }

        return "scene-transforming";
    }

    private static int IndexOfStage(string stage)
    {
        for (var index = 0; index < StageCodes.Count; index++)
        {
            if (string.Equals(StageCodes[index], stage, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return 0;
    }

    private static decimal Clamp01(decimal value)
    {
        if (value < 0m)
        {
            return 0m;
        }

        if (value > 1m)
        {
            return 1m;
        }

        return value;
    }

    private static string Pair(string first, string second)
        => string.CompareOrdinal(first, second) <= 0
            ? first + "|" + second
            : second + "|" + first;
}
