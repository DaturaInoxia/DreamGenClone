using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The scene state selection is allowed to read (SCENE-FRAMING DESIGN §A/§B; the scene loop, 2026-11-20). It is not a
/// second willingness model and not a gate on the narrative: it answers two questions the measured default night
/// needed. <see cref="IsOpen"/> + <see cref="PairTogether"/> say whether the escalation family is inside its scene, so
/// the ordinary pool can be damped; <see cref="GapActive"/> says the previous beat closed a scene, so the escalation
/// family takes exactly one beat off before it may open the next. The gap is a STEP rule over committed facts, never a
/// clock read.
/// </summary>
public sealed record SceneSelectionContext(bool IsOpen, bool PairTogether, bool GapActive)
{
    /// <summary>No scene information (fixtures, previews that do not assemble a frame): no cap and no gap.</summary>
    public static readonly SceneSelectionContext None = new(false, false, false);

    /// <summary>
    /// COHESION STAGE 1: the derived scene number and how many committed beats the open scene has spent, counted from the
    /// opening beat as beat 1 (<see cref="SceneBoundary.PairState"/>). The escalation reservation reads the beat count; a
    /// caller that does not assemble one (a fixture, a preview) leaves both at the zero default, and the reservation's
    /// "every third beat" rule then does not fire — exactly the pre-reservation selector.
    /// </summary>
    public int SceneNumber { get; init; }

    /// <summary>The committed beats in the open scene, the opening beat counting as 1. Zero when no scene is open.</summary>
    public int BeatsInScene { get; init; }

    /// <summary>
    /// COHESION STAGE 2 (2026-11-22): how far up the escalation ladder this scene has climbed — the ordinal of the
    /// DEEPEST rung whose <c>intimacy-step</c> landed in it (the leading digit of the rung's code, 1-8; 0 when no rung
    /// landed yet). It is read from committed facts stamped with the open scene, never from a counter, and it is the
    /// number the escalation reservation compares with the permitted intensity ceiling (see
    /// <see cref="StoryletSelector.EscalationReservationCeilingReached"/>). It is the same digit
    /// <c>LadderConverter.BandOf</c> turns into the rung's content level, so "depth" and "the band the rung can render
    /// at" are one number by construction rather than two that can drift.
    /// </summary>
    public int LadderDepth { get; init; }

    /// <summary>
    /// D-158 (2026-12-01): the reason the pair's LAST scene closed (<c>separation</c>, <c>declared</c>, <c>interruption</c>,
    /// <c>satiety</c>), or null when no scene has closed. The opening gate carries the encounter's floor only across a
    /// <c>declared</c> close — a separation or an interruption is a real end, and a new encounter may start over.
    /// </summary>
    public string? LastCloseReason { get; init; }

    /// <summary>D-158: the deepest code the pair's last closed scene recorded, or null when it recorded none.</summary>
    public string? LastClosedAnchorCode { get; init; }

    /// <summary>
    /// D-158 (a): beats since HIS newest finish (the same <c>state.StepIndex - fact.StepIndex</c> the finish renderer's own
    /// refractory reads), or null when no finish names the pair. The selector compares it with
    /// <see cref="FinishRefractory.BeatsOf"/>.
    /// </summary>
    public decimal? BeatsSinceHisFinish { get; init; }

    /// <summary>D-158 (a): the man whose finish set the refractory (the finish fact's <c>a</c>), or null.</summary>
    public string? FinishedOtherId { get; init; }

    /// <summary>
    /// The finishes the OPEN scene has already committed (2026-11-21 night). The variation rule reads this list to keep
    /// the same finish variant from repeating while another admitted variant is available; an empty list is the rule's
    /// no-op, so a caller that does not assemble one (a fixture, a preview) is never silently different.
    /// </summary>
    public IReadOnlyList<SceneFinish> Finishes { get; init; } = [];

    /// <summary>
    /// D-142 (spec v2 §4/§5): the ACTS LANDED in the open scene — the count the scene kind's act budget is measured
    /// against. It is the number of <c>intimacy-step</c> facts stamped with the open scene, read by the caller from
    /// committed facts (never a counter). Zero for a caller that does not assemble one, which is the pre-budget selector:
    /// with <see cref="ActBudget"/> zero the budget never fires.
    /// </summary>
    public int ActsLanded { get; init; }

    /// <summary>
    /// D-142: the act budget of the scene kind in force (<c>ActSituation.actBudget</c>). A promotion, never a gate: it
    /// cannot make an ineligible finish eligible, and zero means the kind never promotes one.
    /// </summary>
    public int ActBudget { get; init; }

    /// <summary>D-142: whether the scene kind may promote a finish at all (<c>ActSituation.finishAllowed</c>).</summary>
    public bool ActFinishAllowed { get; init; }

    /// <summary>D-142: the scene kind in force, in the design's spelling (<c>facade</c>, <c>brief</c>, <c>private</c>, <c>open</c>).</summary>
    public string ActKind { get; init; } = "open";

    /// <summary>
    /// THE FINISH FOLLOWS THE ACT (2026-11-29): the intimacy-step code of the act the scene has OPEN (the newest
    /// <c>act-in-progress</c> the caller read from committed facts), or null when no act is recorded open. While it is set,
    /// the finish family is restricted to the finishes whose own code list ends that act — the operator's
    /// <c>act.manual.him → finish.manual.him</c>. A caller that does not assemble an act record (a fixture, a preview)
    /// leaves it null, which is the pre-act-record selector: no finish is restricted, exactly as before.
    /// </summary>
    public string? OpenActCode { get; init; }

    /// <summary>
    /// THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator: *"the engine needs to keep the next step for the finish … it
    /// needs to include the finish"*). True when the scene's act budget is spent and NO finish has landed in it, so the beat
    /// being planned is the one that must end the encounter. While it is true the selector RESERVES the beat for the his-
    /// finish that ends the open act (no theme, thread, escalation or variety competition), and the orchestrator pins the
    /// place and refuses prose-originated moves, so the finish cannot become ineligible because the pair drifted into
    /// different rooms. A caller that does not assemble a budget leaves it false (the pre-reservation selector).
    /// </summary>
    public bool FinishPending { get; init; }

    /// <summary>
    /// Derives the selector's scene context from committed facts and the cast. <paramref name="stepIndex"/> is the step
    /// being planned; the gap looks only at the IMMEDIATELY previous step, so it is a one-beat gap rather than a
    /// cooldown. Returns null when the cast has no wife/other pair (the scene loop has nothing to be about).
    /// </summary>
    public static SceneSelectionContext? For(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);

        AgentRuntime? wife = null;
        var others = new List<AgentRuntime>();
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                wife = agent;
            }
            else if (DramaRoles.IsOtherMan(agent.Role))
            {
                others.Add(agent);
            }
        }

        if (wife is null || others.Count == 0)
        {
            return null;
        }

        // MULTIPLE OTHER MEN (2026-11-23): the scene loop used to pick "the" other man by cast order. With a pool the
        // pair the scene is about is the one whose pair state is OPEN, else the man who is actually in her room, else the
        // first in ordinal id order — a deterministic choice that never depends on which suitor happened to be cast last.
        others.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));
        var head = stepIndex - 1;
        var other = others[0];
        var pair = SceneBoundary.PairState(facts, wife.AgentId, other.AgentId, head);
        foreach (var candidate in others)
        {
            var candidatePair = SceneBoundary.PairState(facts, wife.AgentId, candidate.AgentId, head);
            if (candidatePair.IsOpen && !pair.IsOpen)
            {
                other = candidate;
                pair = candidatePair;
                continue;
            }

            if (candidatePair.IsOpen == pair.IsOpen
                && !string.IsNullOrWhiteSpace(candidate.LocationId)
                && string.Equals(candidate.LocationId, wife.LocationId, StringComparison.Ordinal)
                && !string.Equals(other.LocationId, wife.LocationId, StringComparison.Ordinal))
            {
                other = candidate;
                pair = candidatePair;
            }
        }
        var gap = false;
        if (!pair.IsOpen)
        {
            foreach (var fact in facts)
            {
                if (fact.StepIndex != head)
                {
                    continue;
                }

                if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal))
                {
                    gap = true;
                    break;
                }
            }
        }

        var together = !string.IsNullOrWhiteSpace(wife.LocationId)
            && string.Equals(wife.LocationId, other.LocationId, StringComparison.Ordinal);
        var finishes = new List<SceneFinish>();
        var sceneNumber = 0;
        var beatsInScene = 0;
        var ladderDepth = 0;
        if (pair.IsOpen)
        {
            finishes.AddRange(FinishesOfScene(facts, pair.SceneNumber));
            sceneNumber = pair.SceneNumber;
            beatsInScene = pair.BeatsInScene;
            ladderDepth = LadderDepthOf(facts, pair.SceneNumber);
        }

        // D-158 (2026-12-01): what the beat that OPENS the next scene must remember from the one that just closed — the
        // close reason (a declared close keeps the encounter's floor; a separation or interruption resets it), the deepest
        // code the closed scene reached, and the beats since his finish (the finish renderer's own refractory, applied to
        // the act that would start the next encounter).
        string? lastCloseReason = null;
        string? lastClosedAnchorCode = null;
        decimal? beatsSinceHisFinish = null;
        string? finishedOtherId = null;
        if (!pair.IsOpen && pair.SceneNumber > 0)
        {
            lastCloseReason = LastCloseReasonOf(facts, wife.AgentId, other.AgentId, pair.SceneNumber);
            lastClosedAnchorCode = DeepestCodeOf(facts, pair.SceneNumber);
            if (NewestFinishOf(facts, wife.AgentId, other.AgentId) is { } newestFinish)
            {
                beatsSinceHisFinish = Math.Max(0, head - newestFinish.StepIndex);
                finishedOtherId = newestFinish.Args.TryGetValue("a", out var who) && who is string id ? id : null;
            }
        }

        return new SceneSelectionContext(pair.IsOpen, together, gap)
        {
            Finishes = finishes,
            SceneNumber = sceneNumber,
            BeatsInScene = beatsInScene,
            LadderDepth = ladderDepth,
            LastCloseReason = lastCloseReason,
            LastClosedAnchorCode = lastClosedAnchorCode,
            BeatsSinceHisFinish = beatsSinceHisFinish,
            FinishedOtherId = finishedOtherId,
        };
    }

    /// <summary>D-158: a fact's scene stamp, or null when it has none.</summary>
    private static int? SceneNumberOf(Fact fact)
        => fact.Args.TryGetValue("scene", out var value)
            && decimal.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out var scene)
                ? (int)scene
                : null;

    /// <summary>D-158: true when the finish is HIS (its <c>a</c> is not the wife).</summary>
    private static bool IsHisFinish(Fact fact, string wifeId)
        => !(fact.Args.TryGetValue("a", out var who) && who is string id && string.Equals(id, wifeId, StringComparison.Ordinal));

    /// <summary>D-158: the newest close reason recorded for the pair's scene, or null.</summary>
    private static string? LastCloseReasonOf(IReadOnlyList<Fact> facts, string a, string b, int sceneNumber)
    {
        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                || SceneNumberOf(fact) != sceneNumber
                || !NamesPair(fact, a, b))
            {
                continue;
            }

            if (newest is null || fact.StepIndex >= newest.StepIndex)
            {
                newest = fact;
            }
        }

        return newest is not null
            && newest.Args.TryGetValue("reason", out var reason)
            && reason is string text
                ? text
                : null;
    }

    /// <summary>D-158: the deepest code the pair's scene recorded, or null when it recorded none.</summary>
    private static string? DeepestCodeOf(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        string? anchor = null;
        var best = -1;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || SceneNumberOf(fact) != sceneNumber
                || !fact.Args.TryGetValue("code", out var value)
                || value is not string code)
            {
                continue;
            }

            var index = ActRungs.IndexOf(code);
            if (index > best)
            {
                best = index;
                anchor = code;
            }
        }

        return anchor;
    }

    /// <summary>D-158: the newest HIS finish naming the pair, or null.</summary>
    private static Fact? NewestFinishOf(IReadOnlyList<Fact> facts, string wifeId, string otherId)
    {
        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                || !NamesPair(fact, wifeId, otherId)
                || !IsHisFinish(fact, wifeId))
            {
                continue;
            }

            if (newest is null || fact.StepIndex > newest.StepIndex)
            {
                newest = fact;
            }
        }

        return newest;
    }

    /// <summary>True when the fact's <c>a</c>/<c>b</c> are exactly this pair (either order).</summary>
    private static bool NamesPair(Fact fact, string a, string b)
    {
        if (!fact.Args.TryGetValue("a", out var first)
            || !fact.Args.TryGetValue("b", out var second)
            || first is not string x
            || second is not string y)
        {
            return false;
        }

        return (string.Equals(x, a, StringComparison.Ordinal) && string.Equals(y, b, StringComparison.Ordinal))
            || (string.Equals(x, b, StringComparison.Ordinal) && string.Equals(y, a, StringComparison.Ordinal));
    }

    /// <summary>
    /// The deepest ladder rung that LANDED in <paramref name="sceneNumber"/>: the leading digit of the deepest
    /// <c>intimacy-step</c> code stamped with that scene (<c>'1a'</c> -&gt; 1, <c>'5a'</c> -&gt; 5), 0 when none landed.
    /// Only LANDED steps count: a refused crossing writes <c>intimacy-attempt</c>, which is progress up the chain but not
    /// a rung the scene reached, so it must not move the depth (and must not lift the reservation's ceiling gate).
    /// </summary>
    public static int LadderDepthOf(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (sceneNumber <= 0)
        {
            return 0;
        }

        var depth = 0;
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("scene", out var sceneValue)
                || sceneValue is not decimal scene
                || scene != sceneNumber
                || !fact.Args.TryGetValue("code", out var codeValue)
                || codeValue is not string code)
            {
                continue;
            }

            var rung = LadderRungOf(code);
            if (rung > depth)
            {
                depth = rung;
            }
        }

        return depth;
    }

    /// <summary>The rung ordinal a ladder code names (<c>'2c'</c> -&gt; 2); 0 for a code that names none.</summary>
    public static int LadderRungOf(string? code)
    {
        if (string.IsNullOrEmpty(code) || code[0] < '1' || code[0] > '9')
        {
            return 0;
        }

        return code[0] - '0';
    }

    /// <summary>
    /// The finish facts committed inside one derived scene, in commit order. A finish carries the derived
    /// <c>scene</c> arg (SceneBoundary stamps it), so the identity is the fact's own and never a re-count of step
    /// windows.
    /// </summary>
    public static IReadOnlyList<SceneFinish> FinishesOfScene(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var finishes = new List<SceneFinish>();
        if (sceneNumber <= 0)
        {
            return finishes;
        }

        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue("scene", out var scene)
                || scene is not decimal sceneValue
                || sceneValue != sceneNumber)
            {
                continue;
            }

            var key = FinishVariation.VariantKey(fact);
            if (key is null)
            {
                continue;
            }

            var split = key.Split('|', 2);
            finishes.Add(new SceneFinish(split[0], split[1], FinishVariation.Place(fact)));
        }

        return finishes;
    }
}

/// <summary>The inputs of one storylet selection (stage 4, ARCHITECTURE-V2 section 11 items 1-3).</summary>
/// <param name="Locations">
/// The scenario's declared places (ARCHITECTURE-V2 section 16.1). Selection resolves the beat's place once from the
/// chosen binding and the storylet's optional declared <c>location</c>, and rejects a candidate whose bound roles are not
/// co-present there (<c>presence:&lt;role&gt;</c>) instead of teleporting them into the scene.
/// </param>
public sealed record SelectionRequest(
    IReadOnlyList<StoryletEntry> Candidates,
    IReadOnlyList<AgentRuntime> Agents,
    IntentionsSnapshot Intentions,
    ICelState State,
    IReadOnlyDictionary<string, Cooldown> Cooldowns,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<TendencyBundleEntry> Tendencies,
    SessionSettings Settings,
    decimal TendencyInfluenceCap,
    IntensityWindow IntensityWindow,
    string ScenarioId,
    string? PickedStoryletId,
    int StepIndex,
    ulong SessionSeed,
    long SelectDrawIndex,
    long TiebreakDrawIndex,
    IReadOnlyList<LocationDefinition> Locations,
    /// <summary>The scene state, or null when the caller does not assemble one (fixtures, previews, legacy callers).</summary>
    SceneSelectionContext? Scene = null,
    /// <summary>
    /// The affair's ambient place-ranking state (2026-11-21): where the husband is, the world's window and traffic, and
    /// the wife's reckless-state readings. Null means the owner still ranks a place but no husband information is read
    /// (a fixture, an editor preview), which never excludes a place.
    /// </summary>
    AffairContext? Affair = null,
    /// <summary>
    /// THEMES-IGNITE (2026-11-21): the live slots and cooldown heads read from committed facts by the caller. Null means
    /// the caller does not run the ignition model (a fixture, a preview); theme entries are then left on the ordinary
    /// path exactly as they were, so old callers keep their behaviour.
    /// </summary>
    ThemeState? Themes = null,
    /// <summary>
    /// THEME-ARC (2026-11-21): the committed arc instances, read by the per-family ignition gate and by the live theme's
    /// release. Null means a caller with no arc state (a fixture); no spark is then refused on its arc.
    /// </summary>
    IReadOnlyList<ArcInstance>? Arcs = null,
    /// <summary>
    /// COHESION STAGE 1 (2026-11-22): the scene's live thread, read from committed facts by the caller
    /// (<see cref="SceneThread.Read"/>). Null means the caller does not run the thread model (a fixture, a preview);
    /// every candidate is then evaluated exactly as it was before the thread pass existed.
    /// </summary>
    SceneThreadState? Threads = null,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the scenario's activities that are LIVE at the clock the beat is
    /// planned at, read by the caller through <see cref="ArenaSchedule.LiveAt"/>. Null/empty means the scenario declares
    /// no schedule (the campground, a fixture): no arena bias is applied and nothing else changes. It is the timetable's
    /// only input to selection — what is available when — and it never gates a candidate.
    /// </summary>
    IReadOnlyList<ActivityArena>? LiveArenas = null,
    /// <summary>
    /// THE BEATS JUST PLAYED (D-048/D-049, 2026-11-26), OLDEST FIRST, read from the committed journal by the caller. This
    /// is what the alternation and principal-rotation passes read: a beat's act kind and the roles it bound. Null/empty
    /// means the caller supplies no history (a fixture, a preview, the first beat), which turns both passes off — they
    /// have no run to measure.
    /// </summary>
    IReadOnlyList<RecentBeat>? Recent = null,
    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the finishing-move catalog, so a finish-renderer beat is a candidate only
    /// when a move is permitted in this state (her limits, the act in progress, his intensity). Empty for callers that do not
    /// assemble one (fixtures, previews), which is the pre-move selector: the renderer is then offered as authored.
    /// </summary>
    IReadOnlyList<FinishMove>? FinishMoves = null)
{
    /// <summary>The scenario's declared places, the one answer existence and adjacency come from.</summary>
    public LocationMap Places { get; } = LocationMap.From(Locations);
}

/// <summary>
/// ONE COMMITTED BEAT as the director remembers it (D-048/D-049, 2026-11-26): the kind its tags declare (null for a world
/// beat) and the role names it bound. The caller builds these from the committed journal, oldest first, because the one
/// thing selection could not see was a RUN — which family had played three times, and when the husband was last on the page.
/// </summary>
public sealed record RecentBeat(string StoryletId, string? Kind, IReadOnlyList<string> Roles);

/// <summary>The chosen storylet, its role binding, the place its beat happens in, and the full eligibility report/// (journaled, DATA-MODEL 8). <see cref="ArrivedAgentIds"/> names the bound agents the beat itself brings into the scene
/// through a declared <c>move</c>/<c>move_to</c> effect (ARCHITECTURE-V2 section 16.1 rule 3): the scene's cast includes
/// them because the movement commits with the beat.</summary>
public sealed record SelectionResult(
    StoryletEntry Storylet,
    SortedDictionary<string, string> Bindings,
    decimal IntentionStrength,
    IReadOnlyList<string> BoundaryRuleIds,
    EligibilityReport Report,
    IReadOnlyList<RngDraw> Draws,
    string SceneLocationId,
    IReadOnlyList<string> ArrivedAgentIds,
    /// <summary>
    /// THEMES-IGNITE: the beat's ignition journal (every spark tested, its probability, roll, whether it caught and why,
    /// the theme that took a slot, the live themes' next stages and the expiries). Null when the caller did not run the
    /// model. It is plan data: serialized with the step and read by the transcript and the acceptance measurements.
    /// </summary>
    ThemeIgnitionReport? Ignition = null,
    /// <summary>THEMES-IGNITE: the engine effects the ignition committed this beat (the <c>theme-ignited</c> fact).</summary>
    IReadOnlyList<string>? IgnitionEffects = null,
    /// <summary>THEMES-IGNITE: the condition a mid-scene transforming ignition adds to the scene brief and contracts.</summary>
    string? SceneCondition = null,
    /// <summary>
    /// D-142 spec v2 §5/§10.10: what the scene kind's act budget did on this beat (whether it was spent, whether an
    /// eligible finish was promoted, and whether the finish was exempted from the escalation reservation). Plan data, so a
    /// replay and the analyser read the same record the draw used. Null for a pinned beat or a caller with no scene.
    /// </summary>
    BudgetPromotion? Budget = null);

/// <summary>
/// The outcome of one selection attempt: the chosen storylet and its report, or <c>null</c> plus the eligibility
/// report when nothing was selectable. The headless simulator records the report as a stall instead of throwing;
/// <see cref="StoryletSelector.Select"/> turns <c>null</c> back into <c>DRAMA-SEL-001</c>.
/// </summary>
public sealed record SelectionOutcome(SelectionResult? Result, EligibilityReport Report);

/// <summary>
/// D-142 spec v2 §4/§5/§10.10: WHAT THE ACT BUDGET DID ON THIS BEAT, journaled as plan data and emitted as the
/// <c>budget-spent</c> / <c>budget-finish-exempt</c> debug event. It records the scene kind, the kind's budget, the acts
/// already landed, and the two decisions the spec separates: whether the budget was SPENT (promotion allowed) and whether
/// an eligible finish was actually promoted (finding 2: promotion is not eligibility). Nothing here can make an
/// ineligible finish eligible.
/// </summary>
public sealed record BudgetPromotion(
    string ActKind,
    int ActBudget,
    int ActsLanded,
    bool Spent,
    bool FinishAllowed,
    bool FinishPromoted,
    bool FinishExempted);

/// <summary>
/// B-170 T-S2-31 / ARCHITECTURE-V2 section 11 items 1-3, 5, 8: the storylet selector. It gathers the candidates, binds
/// their roles, evaluates eligibility (role binding, the initiator's own intention, preconditions, hard boundaries,
/// hard limits, cooldowns), scores salience (the exact five-term product of ARCHITECTURE-V2 section 11.2: intention
/// strength x interest x intensity-envelope fit x tendency bias), and draws a WEIGHTED candidate on
/// <c>director.select</c>.
/// The weighted draw is the design's variety mechanism (ARCHITECTURE-V2 line 320); salience sets the weights, it does not
/// veto. It never reads an arc recognizer, a step count, or a turn count (I-18). When nothing is eligible — or nothing
/// eligible has positive salience — it throws <c>DRAMA-SEL-001</c> with the eligibility report.
/// </summary>
public static class StoryletSelector
{
    /// <summary>B-170 DATA-MODEL 6.2: the weighted selection stream.</summary>
    public const string SelectStream = "director.select";

    /// <summary>B-170 DATA-MODEL 6.2: the role-binding tie-break stream.</summary>
    public const string TiebreakStream = "director.tiebreak";

    /// <summary>The intention strength a <c>World</c>-initiated storylet carries: the world needs no character's intention.</summary>
    public const decimal WorldIntentionStrength = 1m;

    /// <summary>The tag the escalation ladder carries, and the one the finish family carries.</summary>
    private const string LadderTag = "ladder";

    private const string FinishTag = "finish";

    /// <summary>
    /// THE FINISH IS HIS ORGASM (2026-11-29, operator): a finish beat that writes <c>finish{a: wife, …}</c> is HER peak, not
    /// the encounter's end. See <see cref="IsHisFinish"/>.
    /// </summary>
    private const string FinishHerTag = "finish-her";

    /// <summary>
    /// THE GENERIC FINISH (2026-11-29): a finish that ends ANY act — its own precondition requires an act in progress, and
    /// its place is derived from the act's family. It is the fallback that guarantees every encounter can end; a specific
    /// finish is preferred whenever one matches the open act (see <see cref="ApplyFinishReservation"/>).
    /// </summary>
    private const string GenericFinishTag = "finish-generic";

    /// <summary>
    /// THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): the named failure a candidate carries when a reserved finish beat
    /// displaced it. It reads in the eligibility journal exactly like the other pass failures.
    /// </summary>
    private const string FinishReservedFailure = "finish:reserved-for-the-encounter";

    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): the named failure a finish-renderer carries when no finishing move is
    /// permitted in this state (her limits, the act family, his intensity). It is an eligibility failure, never a penalty.
    /// </summary>
    private const string FinishNoPermittedMoveFailure = "finish:no-permitted-move";

    /// <summary>The tag that marks the single ending beat (2026-11-30): the move catalog stages it, not a per-act variant.</summary>
    private const string FinishRendererTag = "finish-renderer";

    /// <summary>
    /// THE BUDGET MUST BE SPENDABLE (2026-11-29): the named failure a warm-up act carries on the last act beat the scene's
    /// budget allows, when a finishable act is available. It reads in the journal exactly like the other pass failures.
    /// </summary>
    private const string FinishableLastActFailure = "budget:must-end-finishable";



    /// <summary>
    /// How much of its interest an ORDINARY candidate keeps while a scene is open and the pair are together. The
    /// measured default night spent 20 of 24 beats on party, husband and background agendas around 4 ladder rungs: the
    /// pool was not hostile, it was flat, and a scene never formed. Inside a scene the scene IS the story, so the
    /// ordinary pool is damped to a fifth of its authored interest while ladder and finish keep theirs. This is a
    /// multiplier on the existing interest term (one of the five salience terms), not a sixth term; the interrupted
    /// families (frame, watch, concealment) keep full interest because an interruption must still be able to win.
    /// </summary>
    public const decimal SceneOrdinaryInterestCap = 0.2m;

    /// <summary>
    /// The failure a between-scenes gap adds: the escalation family is INELIGIBLE for exactly the beat after a scene
    /// closes, then free to open the next one. It is not a cooldown and reads no clock — the caller derives
    /// <see cref="SceneSelectionContext.GapActive"/> from committed facts and the previous step index.
    /// </summary>
    public const string SceneGapFailure = "scene-gap";

    /// <summary>
    /// The failure an ordinary candidate carries while an open scene has an eligible escalation beat: the scene runs
    /// to its finish or to a real interruption, not to a cut back to the party. It is conditional (only when escalation
    /// can actually continue) and never applies to the interrupted families.
    /// </summary>
    public const string SceneContinuityFailure = "scene-continuity";

    /// <summary>
    /// COHESION STAGE 1: inside an open scene where the pair are together, every third beat of the scene (beats 3, 6,
    /// 9, … measured by <see cref="SceneSelectionContext.BeatsInScene"/>) belongs to the escalation family when one of its
    /// beats is eligible and drawable, WHILE the scene's ladder depth is below the permitted intensity ceiling: the
    /// highest-salience one is forced and every other candidate is excluded with <see cref="EscalationReservedFailure"/>.
    /// The cadence is three because the measured starved night was 1 rung in 32 beats — one reserved beat in three is the
    /// smallest reservation that makes the ladder a spine again while leaving two beats in three to the thread and the
    /// scene's interruptions. Stage 2 bounds it by the band: at/above the ceiling there is no reservation at all
    /// (see <see cref="ApplyEscalationShare"/>).
    /// </summary>
    public const int EscalationReservationEveryBeats = 3;

    /// <summary>The failure carried by a candidate excluded because the escalation reservation owns this beat.</summary>
    public const string EscalationReservedFailure = "escalation:reserved";

    /// <summary>
    /// COHESION STAGE 2 (2026-11-22): how much of its interest an eligible FINISH keeps once the ladder has reached the
    /// permitted intensity ceiling (<c>ladder depth &gt;= window ceiling</c>). At that point the ladder cannot render
    /// hotter — a deeper rung has the same band and the same register — so the finish is the only escalation the scene
    /// still has, and without the multiplier the rung's interest (which saturates the authored 80 cap) outdraws a finish
    /// the scene's own state already admitted. Measured defect it answers: the operator's default night (seed 7, 25
    /// beats) reached 5a with ZERO finishes, and the reservation was forcing the highest-salience rung on every third
    /// beat of the whole scene. It scales the existing interest term (like the thread bias and the scene cap), not a new
    /// salience term.
    /// </summary>
    public const decimal FinishAtCeilingInterestMultiplier = 3m;

    /// <summary>
    /// D-142 spec v2 §5 (Amendment 1, reviewer-required): how much MORE an eligible finish keeps on a beat whose scene
    /// kind's act budget is spent. It multiplies <see cref="FinishAtCeilingInterestMultiplier"/>, it is never stacked with
    /// itself, and it applies BELOW the intensity ceiling as well as at it: a brief at depth 1-2 never reaches the window
    /// ceiling, so a ceiling-only term would be dead code in the promotion's primary case.
    /// <para>
    /// <b>I-18 (no script).</b> This is a counter that PROMOTES an already-eligible outcome; it cannot make an ineligible
    /// finish eligible (the finish's own gates are untouched) and it demands no action. Measured rationale: the audit
    /// (<c>D142-ELIGIBILITY-AUDIT.md</c>) shows the four <c>finish.*.her</c> variants are eligible a beat after the act,
    /// while a rung's interest saturates the authored 80 cap — 3x alone loses that draw on the beats the reservation does
    /// not own, 4.5x wins it on the beat the budget names.
    /// </para>
    /// </summary>
    public const decimal BudgetFinishBonus = 1.5m;

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the tag a scenario's ARRIVAL beat carries. While a beat carrying it
    /// is eligible, the beat is reserved for it (see <see cref="ApplyArrivalReservation"/>): the night must begin with the
    /// cast in one room before anything else can happen, because every theme's spark needs the three co-present and the
    /// measured default night (pack 1.6.11) never put them there.
    /// </summary>
    public const string ArrivalTag = "content:arrival";

    /// <summary>The failure every other candidate carries on the beat an eligible arrival owns.</summary>
    /// <summary>
    /// NO SILENT BEATS' sibling (D-048/D-049, 2026-11-26): the number of consecutive committed beats of ONE act kind after
    /// which that kind is no longer a candidate. The measured night played EIGHT consecutive ladder beats and then twenty
    /// beats in which only two principal roles were ever bound; nothing in selection could see the run, because the only
    /// history a beat received was a bag of tags and a tension number.
    /// </summary>
    public const int AlternationRun = 3;

    /// <summary>The eligibility failure a candidate earns when its act kind has just run <see cref="AlternationRun"/> beats.</summary>
    public const string AlternationFailurePrefix = "alternation:";

    /// <summary>
    /// PRINCIPAL ROTATION (D-049, 2026-11-26): if the husband has not been bound for this many consecutive beats he is due,
    /// and a beat that does not bind him is not a candidate while a beat that does is available. Four is the plan's number
    /// ("bound at least once in every 4 beats").
    /// </summary>
    public const int HusbandRotationBeats = 4;

    /// <summary>The eligibility failure a candidate earns when the husband is due and it does not bind him.</summary>
    public const string HusbandDueFailure = "husband:due";

    /// <summary>B10: the fact type a stated intention is committed as.</summary>
    public const string IntentionFactType = "intention";

    /// <summary>The named refusal a beat that does not bind a live stated intention carries.</summary>
    public const string IntentionFailure = "intention:due";

    public const string ArrivalReservedFailure = "arrival:reserved";

    /// <summary>
    /// NO SILENT BEATS (D-035/D-036, 2026-11-27): the eligibility failure a storylet earns when none of its roles renders
    /// — it would be a beat with no prose at all. The plan's option (b): it may not be the WHOLE of a beat while a beat
    /// that can render one is available.
    /// </summary>
    public const string SilentBeatFailure = "silent:no-render";

    /// <summary>
    /// D-048 (2026-11-28): how far back a storylet is refused a second time. Six beats is about one scene, so the same beat
    /// may come round again once the night has moved on but not twice inside the same stretch of it.
    /// </summary>
    public const int RecentRepeatWindow = 6;

    /// <summary>The named refusal a storylet that was chosen too recently carries.</summary>
    public const string RepeatFailure = "repeat:recent";

    /// <summary>
    /// THE FINISH FOLLOWS THE ACT (2026-11-29): the named refusal a finish carries when its own code list does not end the
    /// act recorded open. It is an eligibility failure, not a penalty: a finish that does not end the act on the page is not
    /// a candidate at all.
    /// </summary>
    public const string FinishNotTheOpenActFailure = "finish:not-the-open-act";

    /// <summary>
    /// True when at least one role of the storylet is staged by the writer (<see cref="StoryletRole.Renders"/>). A
    /// storylet with none of them produces no rendering position, so its step would render nothing: the night would jump
    /// time, journal facts and leave a hole in the page.
    /// </summary>
    public static bool RendersAnyRole(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        foreach (var role in storylet.Roles)
        {
            if (role.Renders)
            {
                return true;
            }
        }

        return false;
    }

    public static SelectionResult Select(SelectionRequest request)
    {
        var outcome = TrySelect(request);
        if (outcome.Result is null)
        {
            throw new DramaConfigurationException("DRAMA-SEL-001", Describe(outcome.Report.Candidates));
        }

        return outcome.Result;
    }

    /// <summary>
    /// The non-throwing selection path: identical evaluation and draws, but a request with nothing selectable returns
    /// <c>null</c> plus the eligibility report instead of <c>DRAMA-SEL-001</c>. Invalid catalog configuration and CEL
    /// errors still throw, because those are bugs, not an expected empty moment.
    /// </summary>
    public static SelectionOutcome TrySelect(SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Candidates);
        ArgumentNullException.ThrowIfNull(request.Agents);
        ArgumentNullException.ThrowIfNull(request.Intentions);
        ArgumentNullException.ThrowIfNull(request.State);
        ArgumentNullException.ThrowIfNull(request.Cooldowns);
        ArgumentNullException.ThrowIfNull(request.BoundaryRules);
        ArgumentNullException.ThrowIfNull(request.Tendencies);
        ArgumentNullException.ThrowIfNull(request.Settings);
        ArgumentNullException.ThrowIfNull(request.IntensityWindow);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ScenarioId);

        var agents = new List<AgentRuntime>(request.Agents);
        agents.Sort((left, right) => string.CompareOrdinal(left.AgentId, right.AgentId));

        var byId = new SortedDictionary<string, StoryletEntry>(StringComparer.Ordinal);
        foreach (var candidate in request.Candidates)
        {
            if (!byId.TryAdd(candidate.Id, candidate))
            {
                throw ConfigError($"Kind='Storylet', EntryId='{candidate.Id}': duplicate candidate.");
            }
        }

        var draws = new List<RngDraw>();
        var tiebreakIndex = request.TiebreakDrawIndex;
        var evaluations = new List<Evaluation>();

        if (request.PickedStoryletId is not null)
        {
            if (!byId.TryGetValue(request.PickedStoryletId, out var picked))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='Storylet', EntryId='{request.PickedStoryletId}': the picked storylet is not in the pinned catalog.");
            }

            evaluations.Add(Evaluate(picked, request, agents, ref tiebreakIndex, draws));
        }
        else
        {
            foreach (var entry in byId.Values)
            {
                evaluations.Add(Evaluate(entry, request, agents, ref tiebreakIndex, draws));
            }
        }

        // NO SILENT BEATS (D-035/D-036, 2026-11-27). A storylet that stages nobody renders nothing, so its beat is a hole
        // in the page: the night jumps time, journals facts and the reader gets no prose. Measured twice in real nights —
        // session 3a05e13a steps 33 (`world.gather`) and 39 (`world.arrival`), session abe001ae steps 34 (`world.gather`)
        // and 43 (`world.hot-tub-opens`). The plan's option (b): such a storylet may not be the WHOLE of a beat while a
        // beat that CAN render one is available.
        // <para>
        // The "while an alternative remains" guard is what made the first attempt at this wrong: refusing every silent
        // storylet outright broke twenty-odd orchestrator tests, because the fixtures' own beat is a zero-render world
        // beat and it is their ONLY candidate. A night whose only drawable content stages nobody must still play.
        // </para>
        ApplySilentBeatExclusion(evaluations);

        // THE IGNITION PASS (2026-11-21, THEMES-IGNITE): themes leave the selection draw. Every eligible spark is tested
        // on its own stream, at most one takes a free slot, and the live themes' stage beats are then gated and biased.
        // It runs before the continuity pass so a spark that did not ignite is not a selectable escalation beat.
        var ignition = ApplyThemes(evaluations, request, agents, draws);

        // THEME-ARC (2026-11-21): the retired theme machine (D-06). The 40 theme.<family>.{spark,pattern,risk,peak,after}
        // entries are still evaluated (the ignition pass needs their spark eligibility) but they are never candidates:
        // every content:theme entry is excluded here, by tag, with the named failure. The pack keeps the entries.
        RetireThemeChain(evaluations);

        // COHESION STAGE 1 (2026-11-22): the scene's thread. While a thread is live a beat that continues it keeps 3x its
        // interest, a beat that RESOLVES it keeps 2x, a world beat keeps 0.35x, and an ordinary beat of another kind is
        // not a candidate at all. Escalation and a live theme's beats are exempt (the scene's spine and the theme's own
        // life, see the reasons on ApplyThread). No live thread (or no SceneThreadState supplied) is a no-op.
        ApplyThread(evaluations, request);

        // THEME-ARC (2026-11-21): the act reservation. While a theme is live, one beat slot is reserved for one of its own
        // acts. LIVENESS (2026-11-22): the window is armed from the ignition beat and re-arms every beat, and a theme act
        // outranks the escalation reservation — so the "would the ladder have claimed this beat" reading is taken BEFORE
        // the reservation excludes anything, and the interaction is journaled on the reservation line.
        var escalationWouldClaim = EscalationWouldClaim(evaluations, request);
        var reservation = ApplyThemeActReservation(evaluations, request, ignition.Live);
        if (reservation is { Honoured: true } && escalationWouldClaim)
        {
            reservation = reservation with { Precedence = ThemeIgnition.OverEscalation };
        }

        // THE BUDGET MUST BE SPENDABLE (2026-11-29, operator: "if there is only 3 beats allowed then it needs to escalate
        // quicker to higher band, handjob, oral, penetrative then there is should be able to orgasm and finish"). A warm-up
        // act (bare skin 2a, undress 2b, his cock out 2c, her breast 2d) is in NO finish's code list, so a short encounter
        // that spends its last allowed act on one can never end: the promotion fires and finds nothing (session b0655892
        // stopped at 2b). The LAST act beat the budget allows must therefore be one a finish can end, whenever such an act
        // is eligible; otherwise the pass does nothing and the beat plays as before.
        ApplyFinishableLastAct(evaluations, request);

        // THE SCENE CONTINUITY PASS (2026-11-20): while a scene is open, the pair are together, and an escalation beat is
        // actually eligible, the ordinary pool is not merely damped — it is not a candidate. "Runs to a finish or a real
        // interruption" cannot be left to a 3-4% draw when the measured failure was the scene never forming at all; the
        // interrupted families keep full eligibility, so the scene can still be seen, heard, covered or interrupted.
        // THEMES-LIVE (2026-11-21): a LIVE theme's family is exempt too. Its beats are the class designed to act inside a
        // scene, and excluding them is what killed the seed-33 ignition at the 4-beat deadline while a scene was open.
        var escalationAvailable = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && (IsEscalation(evaluation.Storylet) || IsLiveThemeBeat(evaluation.Storylet, ignition.Live)))
            {
                escalationAvailable = true;
                break;
            }
        }

        if (escalationAvailable && request.Scene is { IsOpen: true, PairTogether: true })
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                var evaluation = evaluations[index];
                if (!evaluation.Report.Eligible
                    || IsEscalation(evaluation.Storylet)
                    || IsSceneInterruption(evaluation.Storylet)
                    || IsLiveThemeBeat(evaluation.Storylet, ignition.Live))
                {
                    continue;
                }

                var failed = new List<string>(evaluation.Report.Failed) { SceneContinuityFailure };
                evaluations[index] = evaluation with
                {
                    Report = evaluation.Report with
                    {
                        Eligible = false,
                        Failed = failed,
                        Interest = 0m,
                        Salience = 0m,
                    },
                };
            }
        }

        // COHESION STAGE 1 (2026-11-22): the escalation reservation. Measured defect: 32 beats
        // held one ladder rung while the new watchful families (humiliation, facilitator, frame/camera, concealment) —
        // all exempt from the continuity pass because they are the scene's interruptions — took the draw. While the pair
        // are together in an open scene:
        //   - every third beat of the scene (beats 3, 6, 9, …) the HIGHEST-SALIENCE eligible escalation beat is forced:
        //     every other candidate is excluded with `escalation:reserved`;
        //   - on every beat, while an escalation beat is eligible, every other remaining candidate has its interest
        //     capped at 0.5 (the same kind of cap the ordinary pool gets), so the escalation family keeps a share of the
        //     weighted draw instead of competing 1-against-9.
        ApplyEscalationShare(evaluations, request, reservation, out var budgetPromotion);

        // ALTERNATION (D-048, 2026-11-26): no more than AlternationRun consecutive beats of one act kind. Measured night
        // 12caf9d3 played EIGHT consecutive ladder beats (19-26) with nothing in selection able to see the run. The cap
        // is checked before the finish variation because it is the coarser rule, and it may override the escalation
        // reservation: "the chooser's novelty/pacing must be able to override a high storyFit" is the plan's own words.
        ApplyAlternation(evaluations, request);

        // PRINCIPAL ROTATION (D-049, 2026-11-26): the husband is a principal of the night, and after beat 18 he was never
        // bound again. If he has been off the page for HusbandRotationBeats beats he is due, and a beat that does not bind
        // him is not a candidate while one that does is available.
        ApplyHusbandRotation(evaluations, request);

        // ORDER MATTERS: rotation is a COVERAGE rule (a principal who has been off the page must come back), so it runs
        // before anti-repetition. A beat forced due is not displaced by the recency window - it is the beat the night needs.
        ApplyRecentRepeatExclusion(evaluations, request);

        // B10 (2026-11-28, session 4b579265): A STATED INTENTION IS DUE. Beat 8 ended with Becky saying she would choose - but
        // after she had pushed him - and beat 9 never bound Ken, never staged the push, and returned her to the other men. The
        // intention is now a committed `intention` fact (pack: FactType/intention), and while it is live - committed on the
        // immediately previous step - a beat that binds the person it names is preferred over one that does not.
        ApplyStatedIntention(evaluations, request);

        // THE FINISH-VARIATION PASS (2026-11-21 night): the same finish variant may not repeat within a scene while
        // another admitted variant is available, and a repeated landing place is excluded while another place is
        // available. It runs after the continuity pass (which may already have removed ordinary candidates) and before
        // the report is built, so an excluded repeat is journaled with its named failure instead of disappearing.
        ApplyFinishVariation(evaluations, request);

        // THE ARRIVAL RESERVATION (2026-11-23): the night has to start with the cast in one room. It runs after every
        // other pass so nothing can exclude the arrival itself first, and before the report so the beats it displaced are
        // journaled with their named failure. A PINNED beat is an explicit override and is never displaced.
        ApplyArrivalReservation(evaluations, request);

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator: "the engine needs to keep the next step for the finish …
        // it needs to include the finish"). When the scene's act budget is spent and no finish has landed, the beat is
        // RESERVED: the only candidates left are the his-finish beats that end the open act, and everything else carries
        // `finish:reserved-for-the-encounter`. No theme, thread, escalation, alternation, rotation or variety pass can take
        // the beat from it — the encounter cannot simply evaporate without its ending. If no such finish is eligible the
        // pass changes nothing: a scene whose finish is genuinely blocked (an interruption, a refusal) still ends the way
        // the state says, and the journal shows which gate refused.
        ApplyFinishReservation(evaluations, request);


        var report = new List<EligibilityCandidate>(evaluations.Count);
        foreach (var evaluation in evaluations)
        {
            report.Add(evaluation.Report);
        }

        var selectable = new List<Evaluation>();
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m)
            {
                selectable.Add(evaluation);
            }
        }

        if (selectable.Count == 0)
        {
            return new SelectionOutcome(null, new EligibilityReport(report, null));
        }

        var chosen = selectable[0];
        if (request.PickedStoryletId is null)
        {
            // ARCHITECTURE-V2 line 320: a WEIGHTED DRAW over the eligible candidates, with salience as the weight. The
            // seeded director.select draw is journaled; equal weights therefore give every tied candidate its share and
            // different seeds produce different sessions. Salience sets the weights; it does not veto.
            var draw = NextDraw(SelectStream, request.SelectDrawIndex, request.SessionSeed, "select");
            draws.Add(draw);

            var total = 0m;
            foreach (var evaluation in selectable)
            {
                total += evaluation.Report.Salience;
            }

            var target = draw.Value * total;
            var cumulative = 0m;
            foreach (var evaluation in selectable)
            {
                cumulative += evaluation.Report.Salience;
                if (target < cumulative)
                {
                    chosen = evaluation;
                    break;
                }
            }
        }

        var finalReport = new EligibilityReport(report, chosen.Report.StoryletId);
        var effects = new List<string>(ignition.Effects);
        // THEME-ARC: a drawn theme act commits its family's arc milestone with the beat (a code mapping table, no content
        // edit; the milestone effect is the declared explicit-milestone record).
        effects.AddRange(ThemeActMilestoneEffects(chosen.Storylet));
        effects.AddRange(ThemeWindowEffects(
            evaluations,
            ignition.Live,
            chosen.Storylet,
            request.StepIndex,
            request.Themes is not null));

        // LIVENESS (2026-11-22): the beat's theme counters. The running totals come from the caller (the previous beat's
        // journaled counters, threaded through ThemeState.Counters); this beat adds one ignition at most, the duds its
        // read released, the no-act refusals its spark journal carries, and the act it drew — counted only while the
        // family is live, which is exactly the honoured-window record the milestone commits with.
        ThemeIgnitionReport? themeReport = null;
        if (ignition.Report is { } ignitionReport)
        {
            var prior = ThemeCounters.None;
            var duds = 0;
            if (request.Themes is { } themeState)
            {
                prior = themeState.Counters;
                duds = themeState.DudReleases.Count;
            }

            var noAct = 0;
            foreach (var spark in ignitionReport.Sparks)
            {
                if (string.Equals(spark.Blocked, ThemeIgnition.NoActFailure, StringComparison.Ordinal))
                {
                    noAct++;
                }
            }

            var ignited = 0;
            if (ignitionReport.IgnitedTheme is not null)
            {
                ignited = 1;
            }

            // SECONDARY-THEMES (2026-11-23): the act's family list (the existing counter arm) plus the slot/reason records,
            // and the secondary-act arm the operator asked to see beside the dominant's.
            var actRecords = ChosenActRecords(chosen.Storylet, ignition.Live, reservation);
            var actFamilies = new List<string>(actRecords.Count);
            var secondaryActs = 0;
            foreach (var record in actRecords)
            {
                actFamilies.Add(record.Family);
                if (record.IsSecondary)
                {
                    secondaryActs++;
                }
            }

            themeReport = ignitionReport with
            {
                Reservation = reservation,
                ActFamilies = actFamilies,
                ActRecords = actRecords,
                Counters = prior.Add(ignited, noAct, duds, actFamilies, secondaryActs),
            };
        }
        return new SelectionOutcome(
            new SelectionResult(
                chosen.Storylet,
                chosen.Bindings,
                chosen.Report.IntentionStrength,
                chosen.BoundaryRuleIds,
                finalReport,
                draws,
                chosen.SceneLocationId
                    ?? throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Storylet '{chosen.Storylet.Id}' was drawn with no scene location; a beat always happens "
                        + "somewhere (ARCHITECTURE-V2 section 16.1)."),
                chosen.ArrivedAgentIds,
                themeReport,
                effects,
                ignition.SceneCondition,
                budgetPromotion),
            finalReport);
    }

    /// <summary>
    /// THE ARRIVAL RESERVATION (2026-11-23): while an ELIGIBLE candidate carries <see cref="ArrivalTag"/>, every other
    /// candidate is excluded with <see cref="ArrivalReservedFailure"/> and the arrival is drawn alone.
    /// <para>
    /// <b>Why a reservation and not only interest.</b> The measured default night never gathered the three: the arrival
    /// beat is World-initiated, so its salience is interest x envelope (intention strength is 1) against a pool of
    /// character beats whose intention strength scales to tens — authored at the interest ceiling of 80 it was still drawn
    /// about one beat in seven, and four beats of a seeded run missed it every time. Generous interest alone therefore made
    /// "the first beats bring them together" a dice roll that fails a third of all nights. The reservation makes it exact
    /// while keeping the rule a STATE gate, not a slot order: the content's own no-repeat fact (the beat's `scene-beat`
    /// trace) ends the window, so once the night has begun in one room this pass does nothing for the rest of the night,
    /// and a scenario with no `content:arrival` beat is untouched.
    /// </para>
    /// <para>
    /// A PINNED beat (an operator or harness pick) is an explicit override and is never displaced: the pass returns
    /// without touching the pool.
    /// </para>
    /// </summary>
    /// <summary>
    /// D-036 (2026-11-27): a storylet that stages nobody is not the whole of a beat when a beat that stages someone is
    /// available. It is refused by name (<see cref="SilentBeatFailure"/>) so the eligibility report says why, and it is
    /// left in the pool when it is the ONLY thing the night could play — a hole is bad, a step that cannot select is worse.
    /// </summary>
    private static void ApplySilentBeatExclusion(List<Evaluation> evaluations)
    {
        var alternative = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m && RendersAnyRole(evaluation.Storylet.Payload))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || RendersAnyRole(evaluation.Storylet.Payload))
            {
                continue;
            }

            Exclude(evaluations, index, SilentBeatFailure);
        }
    }

    /// <summary>
    /// D-048's second half, measured on a real night (2026-11-28): the director may repeat the SAME storylet within a few
    /// beats even though it never plays four of one KIND in a row. Night <c>11b1053a</c> ran <c>husband.confront</c> five
    /// times and <c>ambient.more-guests</c> four times in 43 beats, alternating with each other so the consecutive-family cap
    /// never fired (the second is ambient with a 0-step cooldown, the first a 1-step cooldown). The night reads as a loop of
    /// two scenes, which is the defect this workstream exists for, in a shape the kind cap cannot see.
    /// <para>
    /// A storylet chosen in the last <see cref="RecentRepeatWindow"/> beats is refused while anything else is available.
    /// Refused BY NAME (<see cref="RepeatFailure"/>) so the eligibility report says why, and left in the pool when it is the
    /// only thing the night could play: a repeat is bad, a step that cannot select is worse.
    /// </para>
    /// </summary>
    /// <summary>
    /// B10 (2026-11-28, session 4b579265): the newest live <c>intention</c> fact names a person the next beat should reach. The
    /// pass prefers a candidate that binds that agent, by the same guarded rule as the husband rotation: it never empties the
    /// pool, so a night whose only drawable content does not bind them plays on rather than dying with DRAMA-SEL-001.
    /// </summary>
    private static void ApplyStatedIntention(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        var target = StatedIntention.Target(request.State, request.StepIndex);
        if (target is null)
        {
            return;
        }

        var alternative = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m && BindsAgent(evaluation, target))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || BindsAgent(evaluation, target))
            {
                continue;
            }

            Exclude(evaluations, index, IntentionFailure);
        }
    }

    /// <summary>Whether the evaluated candidate fills any role with the named agent.</summary>
    private static bool BindsAgent(Evaluation evaluation, string agentId)
    {
        foreach (var pair in evaluation.Bindings)
        {
            if (string.Equals(pair.Value, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void ApplyRecentRepeatExclusion(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.Recent is not { Count: > 0 })
        {
            return;
        }

        var recent = new HashSet<string>(StringComparer.Ordinal);
        var from = Math.Max(0, request.Recent.Count - RecentRepeatWindow);
        for (var index = from; index < request.Recent.Count; index++)
        {
            var beat = request.Recent[index];
            if (!string.IsNullOrWhiteSpace(beat.StoryletId))
            {
                recent.Add(beat.StoryletId);
            }
        }

        if (recent.Count == 0)
        {
            return;
        }

        var alternative = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m && !recent.Contains(evaluation.Storylet.Id))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || !recent.Contains(evaluation.Storylet.Id))
            {
                continue;
            }

            Exclude(evaluations, index, RepeatFailure);
        }
    }

    private static void ApplyArrivalReservation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.PickedStoryletId is not null)
        {
            return;
        }

        var arrival = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !evaluation.Storylet.Payload.Tags.Contains(ArrivalTag, StringComparer.Ordinal))
            {
                continue;
            }

            if (arrival < 0 || evaluation.Report.Salience > evaluations[arrival].Report.Salience)
            {
                arrival = index;
            }
        }

        if (arrival < 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index == arrival || !evaluations[index].Report.Eligible)
            {
                // An already-ineligible candidate keeps its own failures: "arrival:reserved" describes a beat the arrival
                // DISPLACED, not one that was never in the draw.
                continue;
            }

            Exclude(evaluations, index, ArrivalReservedFailure);
        }
    }

    private sealed record Evaluation(
        StoryletEntry Storylet,
        EligibilityCandidate Report,
        SortedDictionary<string, string> Bindings,
        IReadOnlyList<string> BoundaryRuleIds,
        string? SceneLocationId,
        IReadOnlyList<string> ArrivedAgentIds);

    /// <summary>
    /// ALTERNATION (D-048, 2026-11-26): no more than <see cref="AlternationRun"/> consecutive committed beats of one act
    /// kind. The run is read from <see cref="SelectionRequest.Recent"/> oldest-first; only the TAIL matters, because the
    /// rule is about a run and not about a count.
    /// <para>
    /// The cap excludes a candidate only while at least one candidate of another kind remains (the same guard the
    /// finish-variation rule uses). A night whose only drawable content is the family that has just run three times must
    /// still play something: refusing every candidate would fail the step with DRAMA-SEL-001, which is a worse night than
    /// a fourth ladder beat — and the plan's own acceptance is about the run, not about dying on it.
    /// </para>
    /// </summary>
    private static void ApplyAlternation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.Recent is not { Count: >= AlternationRun } recent)
        {
            return;
        }

        // The kind of the run: the last AlternationRun beats must all carry the SAME non-null kind.
        string? runKind = null;
        for (var offset = 1; offset <= AlternationRun; offset++)
        {
            var kind = recent[recent.Count - offset].Kind;
            if (kind is null || (runKind is not null && !string.Equals(runKind, kind, StringComparison.Ordinal)))
            {
                return;
            }

            runKind = kind;
        }

        // A candidate of another kind must remain; otherwise the cap would empty the pool.
        var alternative = false;
        foreach (var evaluation in evaluations)
        {
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (!string.Equals(SceneThread.KindOf(evaluation.Storylet), runKind, StringComparison.Ordinal))
            {
                alternative = true;
                break;
            }
        }

        if (!alternative)
        {
            return;
        }

        var failure = AlternationFailurePrefix + runKind;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || !string.Equals(
                    SceneThread.KindOf(evaluation.Storylet),
                    runKind,
                    StringComparison.Ordinal))
            {
                continue;
            }

            Exclude(evaluations, index, failure);
        }
    }

    /// <summary>
    /// PRINCIPAL ROTATION (D-049, 2026-11-26): the husband is one of the night's three principals, and the measured night
    /// stopped binding him after beat 18 — twenty consecutive beats in which the page had two people in it and the engine
    /// had two roles. If the last <see cref="HusbandRotationBeats"/> beats bound no husband, and this session has an
    /// engine-controlled husband to bind, he is DUE: a candidate that does not bind him is excluded while one that does is
    /// available.
    /// <para>
    /// Two conditions are deliberate. The husband must be ENGINE-controlled — an operator-controlled husband is the
    /// player's own character and the engine does not write him. And the rule needs a candidate that actually binds him:
    /// when the pack has nothing for him this beat, the night plays on rather than dying (the same guard as the
    /// alternation cap). "Awake" from the plan is NOT read here: nothing in the state models it, and inventing a proxy
    /// would be the silent default this programme forbids — see the backlog note on D-049.
    /// </para>
    /// </summary>
    private static void ApplyHusbandRotation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.Recent is not { Count: >= HusbandRotationBeats } recent)
        {
            return;
        }

        for (var offset = 1; offset <= HusbandRotationBeats; offset++)
        {
            foreach (var role in recent[recent.Count - offset].Roles)
            {
                if (string.Equals(role, DramaRoles.Husband, StringComparison.Ordinal))
                {
                    return;
                }
            }
        }

        // Is there an engine-controlled husband in this cast at all? No husband, no rotation.
        var hasHusband = false;
        foreach (var agent in request.Agents)
        {
            if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal)
                && agent.Control == AgentControl.Engine)
            {
                hasHusband = true;
                break;
            }
        }

        if (!hasHusband)
        {
            return;
        }

        // A candidate that binds him must remain; otherwise there is nothing to rotate TO.
        var alternatives = 0;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && BindsRole(evaluation, DramaRoles.Husband))
            {
                alternatives++;
            }
        }

        if (alternatives == 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (!BindsRole(evaluation, DramaRoles.Husband))
            {
                Exclude(evaluations, index, HusbandDueFailure);
            }
        }
    }

    /// <summary>True when the evaluated candidate's chosen binding fills the named role.</summary>
    private static bool BindsRole(Evaluation evaluation, string role)
        => evaluation.Bindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId);

    /// <summary>
    /// The finish-variation rule in one place: excluding the variant that already finished, then the landing place that
    /// already happened, but only while a genuinely different admitted variant remains. When the repeat is the only
    /// admitted variant it is left in the draw ("if only one is admitted, allow the repeat") and the place rotation the
    /// generated effect carries makes it land somewhere else.
    /// </summary>
    private static void ApplyFinishVariation(List<Evaluation> evaluations, SelectionRequest request)
    {

        // THE ENCOUNTER ENDS ON THE FINISH (2026-11-29): a reserved ending beat is not another escalation beat of the same
        // kind, it is the end of the encounter - no exclusion pass may take it. Session 6ba027d3 lost its ending this
        // way: lternation:escalation refused inish.grinding after two act beats, and the beat went to a slip-aside.
        if (request.Scene is { FinishPending: true })
        {
            return;
        }

        if (request.Scene is not { IsOpen: true } scene || scene.Finishes.Count == 0)
        {
            return;
        }

        var finishIndices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (evaluation.Report.Eligible
                && evaluation.Report.Salience > 0m
                && FinishVariation.IsFinish(evaluation.Storylet))
            {
                finishIndices.Add(index);
            }
        }

        if (finishIndices.Count <= 1)
        {
            return;
        }

        var usedVariants = new HashSet<string>(StringComparer.Ordinal);
        foreach (var finish in scene.Finishes)
        {
            usedVariants.Add(finish.VariantKey);
        }

        var repeats = new List<int>();
        var novelVariants = 0;
        foreach (var index in finishIndices)
        {
            var key = FinishVariation.VariantKey(evaluations[index].Storylet);
            if (key is not null && usedVariants.Contains(key))
            {
                repeats.Add(index);
            }
            else
            {
                novelVariants++;
            }
        }

        // Only exclude a repeat when a different admitted variant remains. With one variant admitted the repeat is the
        // rule's allowed case and the place rotation is what varies.
        if (novelVariants > 0)
        {
            foreach (var index in repeats)
            {
                Exclude(evaluations, index, FinishVariation.VariantRepeatFailure);
            }
        }

        var remaining = new List<int>();
        foreach (var index in finishIndices)
        {
            var evaluation = evaluations[index];
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m)
            {
                remaining.Add(index);
            }
        }

        if (remaining.Count <= 1)
        {
            return;
        }

        var usedPlaces = new HashSet<string>(StringComparer.Ordinal);
        foreach (var finish in scene.Finishes)
        {
            if (!string.IsNullOrWhiteSpace(finish.Place))
            {
                usedPlaces.Add(finish.Place);
            }
        }

        if (usedPlaces.Count == 0)
        {
            return;
        }

        var plannedPlaces = new Dictionary<int, string?>();
        var novelPlaces = 0;
        foreach (var index in remaining)
        {
            var place = FinishVariation.PlannedPlace(
                evaluations[index].Storylet,
                request.State,
                AsBindings(evaluations[index].Bindings));
            plannedPlaces[index] = place;
            if (place is null || !usedPlaces.Contains(place))
            {
                novelPlaces++;
            }
        }

        if (novelPlaces == 0)
        {
            return;
        }

        foreach (var index in remaining)
        {
            if (plannedPlaces[index] is { } place && usedPlaces.Contains(place))
            {
                Exclude(evaluations, index, FinishVariation.PlaceRepeatFailure);
            }
        }
    }

    /// <summary>The ignition pass's output: the journal, the engine effects, the additive scene condition, and the live
    /// slots AFTER this beat's ignition (a just-ignited theme is included so the theme-life exemption sees it).</summary>
    private sealed record IgnitionOutcome(
        ThemeIgnitionReport? Report,
        IReadOnlyList<string> Effects,
        string? SceneCondition,
        IReadOnlyList<LiveTheme> Live)
    {
        public static readonly IgnitionOutcome None = new(null, [], null, []);
    }

    /// <summary>
    /// THEMES-IGNITE, inside the selector so both callers (the real orchestrator and the headless simulator) get exactly
    /// one implementation: run the spark rolls, then bias the live themes' acts. The retired chain entries are excluded
    /// by <see cref="RetireThemeChain"/> afterwards, so a spark is never selectable here: it exists only to be tested for
    /// ignition. The bias is the 40% consumer of the tendency table and a multiplier on the existing tendency term (not a
    /// sixth salience term).
    /// <para>
    /// LIVENESS (2026-11-22): before a spark is offered to the ignition pass, the selector answers the capability question
    /// the ignition model now requires — can this family act? <see cref="FamilyActAvailable"/> checks the beat's own
    /// evaluated acts (and, for an act whose preconditions only the ignition fact is missing, re-evaluates them against
    /// <see cref="IgnitionFactView"/>). The answer rides on the <see cref="SparkCandidate"/>; the ignition pass refuses a
    /// spark without it by the name <see cref="ThemeIgnition.NoActFailure"/>.
    /// </para>
    /// </summary>
    private static IgnitionOutcome ApplyThemes(
        List<Evaluation> evaluations,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        List<RngDraw> draws)
    {
        if (request.Themes is not { } themeState)
        {
            return IgnitionOutcome.None;
        }

        var themeIndices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            if (ThemeArc.IsChainEntry(evaluations[index].Storylet.Payload))
            {
                themeIndices.Add(index);
            }
        }

        if (themeIndices.Count == 0)
        {
            // No chain entry is a candidate this beat, but a theme may already be live: its acts still get the live bias.
            return new IgnitionOutcome(null, [], null, themeState.Live);
        }

        var weights = ThemeIgnition.ThemeWeights(request.Tendencies, request.Settings);
        var influence = Math.Min(request.Settings.TendencyInfluence, request.TendencyInfluenceCap);

        // An operator pin is not a draw: it must not roll ignition, or a replay of the same pinned beat would change the
        // live slots. The arc gate still runs against the state that is already live.
        if (request.PickedStoryletId is null)
        {
            // One capability answer per family per beat: the probe re-evaluates an act, so it is not paid twice for two
            // sparks that share a family (never shipped) or for the same family across a multi-spark pool.
            var capability = new SortedDictionary<string, ActCapability>(StringComparer.Ordinal);
            // D-087: the families this session may not ignite, taken from the bundles that declare themselves disabled.
            var disabledFamilies = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bundle in request.Tendencies)
            {
                if (!bundle.Payload.Disabled)
                {
                    continue;
                }

                foreach (var tagWeight in bundle.Payload.TagWeights)
                {
                    // ONLY THE POSITIVE TAGS ARE THE BUNDLE'S OWN THEMES. A bundle also carries a NEGATIVE weight against the
                    // themes it competes with (awakening is `theme:exhibitionism -0.3`), and treating those as disabled switched
                    // exhibitionism off as collateral - its spark vanished from the pool and its acts were admissible 0/30.
                    if (tagWeight.Weight <= 0m)
                    {
                        continue;
                    }

                    if (tagWeight.Tag.StartsWith("theme:", StringComparison.Ordinal) && tagWeight.Tag.Length > 6)
                    {
                        disabledFamilies.Add(tagWeight.Tag[6..]);
                    }
                }
            }

            var sparks = new List<SparkCandidate>();
            foreach (var index in themeIndices)
            {
                var evaluation = evaluations[index];
                var payload = evaluation.Storylet.Payload;
                var family = ThemeIgnition.FamilyOf(payload);
                // D-087: a DISABLED bundle's family may not be collected as a spark. The test is the bundle's own flag, not the
                // weight table: a session that declares no tendencies has an empty table (every theme weighs zero) and every
                // theme must still emerge from the cast, so keying this on the table would have switched the whole night off.
                if (family is null
                    || !string.Equals(payload.ThemeStage, "spark", StringComparison.Ordinal)
                    || disabledFamilies.Contains(family))
                {
                    continue;
                }

                if (!capability.TryGetValue(family, out var actCapability))
                {
                    actCapability = FamilyActCapability(evaluations, family, request, agents);
                    capability[family] = actCapability;
                }

                evaluation.Bindings.TryGetValue("wife", out var wifeId);
                evaluation.Bindings.TryGetValue("other", out var otherId);
                evaluation.Bindings.TryGetValue("other2", out var other2Id);
                evaluation.Bindings.TryGetValue("husband", out var husbandId);
                // SPARK PRESENCE FIX (2026-11-24): a SPARK is a test, not a rendered beat. The selector's scene-placement
                // gate is the SECOND presence gate the spark used to carry (the first was the spark's own precondition, now
                // stripped in the pack): `presence:<role>` / `presence:scene` refuse a storylet whose bound roles are not in
                // the beat's room. For the spark, the act's own placement is what the capability gate judges — an act
                // whose only unmet condition is scene/place/tableau is Expected and may take the slot — so the spark
                // drops the placement failures and keeps every other failure (preconditions, intention, boundary, limit,
                // cooldown). The act still has to be playable or expected; this is not a bypass of the capability gate.
                sparks.Add(new SparkCandidate(
                    evaluation.Storylet,
                    family,
                    ThemeIgnition.ClassLabel(ThemeIgnition.ClassOf(payload)),
                    payload.ThemeCondition,
                    SparkEligible(evaluation.Report),
                    SparkFailure(evaluation.Report),
                    wifeId,
                    otherId,
                    husbandId,
                    actCapability,
                    other2Id));
            }

            if (sparks.Count > 0)
            {
                var plan = ThemeIgnition.Plan(
                    sparks,
                    themeState,
                    request.State,
                    request.Scene is { IsOpen: true },
                    weights,
                    request.StepIndex,
                    request.SessionSeed,
                    request.Arcs);
                draws.AddRange(plan.Draws);

                var live = new List<LiveTheme>(themeState.Live);
                if (plan.Report.IgnitedTheme is { } ignited && plan.Report.IgnitedSlot is { } slot)
                {
                    var themeClass = "scene-transforming";
                    foreach (var spark in sparks)
                    {
                        if (string.Equals(spark.Theme, ignited, StringComparison.Ordinal))
                        {
                            themeClass = spark.ThemeClass;
                        }
                    }

                    live.Add(new LiveTheme(
                        ignited,
                        slot,
                        themeClass,
                        request.StepIndex,
                        ThemeIgnition.IgnitedStage,
                        request.StepIndex));
                }

                BiasLiveThemeActs(evaluations, live, weights, influence);
                return new IgnitionOutcome(plan.Report, plan.ExtraEffects, plan.Report.SceneCondition, live);
            }
        }

        BiasLiveThemeActs(evaluations, themeState.Live, weights, influence);
        return new IgnitionOutcome(null, [], null, themeState.Live);
    }

    /// <summary>
    /// LIVENESS (2026-11-22), SECONDARY-THEMES (2026-11-23): the capability gate's question — can <paramref name="family"/>
    /// act, now or on a later beat?
    /// <para>
    /// <b>The rule.</b> <see cref="ActCapability.Now"/> when at least one storylet that is one of the family's ACTS
    /// (<see cref="ThemeArc.IsAct"/>), or would be if the family were live, is eligible with positive salience. An act the
    /// beat evaluated as ineligible is re-evaluated against <see cref="IgnitionFactView"/> — the committed state plus the
    /// <c>theme-ignited</c> fact the spark itself would write — and counts when that reading is eligible and drawable. That half is the "or would be within the window" of
    /// the liveness rule: the four families whose acts are gated on <c>exists(fact('theme-ignited'))</c> can never be
    /// eligible before ignition, and refusing every one of them would turn the gate into "the four families can never
    /// ignite". The probe changes nothing but that one fact, and it is the same CEL and the same bindings the act would
    /// face on the next beat.
    /// </para>
    /// <para>
    /// <b>The new second leg (<see cref="ActCapability.Expected"/>).</b> When no act is eligible now, but one is ineligible
    /// for a <i>scene reason only</i> — the only failure the act's evaluation carries is its precondition expression, and
    /// that expression is satisfiable by a change of scene/place/tableau state with every cast-state reading held at its
    /// current value (<see cref="SceneTableau.MaySatisfy"/>) — the family is <see cref="ActCapability.Expected"/> and its
    /// spark may take the slot. That is the operator's decision that a higher-scoring theme must not lose to a
    /// lower-scoring one purely because its tableau is one beat later: the facade's entry act needs the evening's table,
    /// and the table used to arrive after the display that took the slot. A family whose acts are blocked by a CAST-state
    /// reading (a display the wife's disposition cannot support) stays <see cref="ActCapability.None"/> and is still
    /// refused <c>no-act-available</c>.
    /// </para>
    /// <para>
    /// <b>Why re-evaluating is safe.</b> <see cref="Evaluate"/> is pure over the request and the state; its only writes are
    /// the throwaway draw list and the local tiebreak index passed here, so the beat's real draws, indices and report are
    /// untouched. A family with no act in the pool at all answers <see cref="ActCapability.None"/>: it cannot hold a slot
    /// it has no beat for.
    /// </para>
    /// </summary>
    private static ActCapability FamilyActCapability(
        List<Evaluation> evaluations,
        string family,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents)
    {
        // The probe view is built once per family per beat: the hypothetical ignition fact is the same for every act of
        // the family, and building it eagerly is cheaper than a lazy null check on a per-act path that usually needs it.
        var probe = IgnitionFactView.For(request.State, family, request.StepIndex, request.State.ClockMinute);
        var expected = false;
        foreach (var evaluation in evaluations)
        {
            var payload = evaluation.Storylet.Payload;
            if (!ThemeArc.IsAct(payload)
                || !ThemeArc.FamiliesOf(payload).Contains(family, StringComparer.Ordinal))
            {
                continue;
            }

            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m)
            {
                return ActCapability.Now;
            }

            var tiebreak = request.TiebreakDrawIndex;
            var wouldBe = Evaluate(evaluation.Storylet, request with { State = probe }, agents, ref tiebreak, []);
            if (wouldBe.Report.Eligible && wouldBe.Report.Salience > 0m)
            {
                return ActCapability.Now;
            }

            if (expected || !OnlyThePreconditionFailed(wouldBe))
            {
                continue;
            }

            var bindings = AsBindings(wouldBe.Bindings);
            if (SceneTableau.MaySatisfy(CelParser.Parse(evaluation.Storylet.Payload.Preconditions), probe, bindings))
            {
                expected = true;
            }
        }

        return expected ? ActCapability.Expected : ActCapability.None;
    }

    /// <summary>
    /// SPARK PRESENCE FIX (2026-11-24): the spark's scene-placement failures are not spark failures. The spark is a test
    /// over the cast's state and the family's formula; its acts carry the placement, and the capability gate refuses an act
    /// whose placement cannot be met or expected. Every other failure is preserved.
    /// </summary>
    private static bool SparkEligible(EligibilityCandidate report)
        => report.Eligible || report.Failed.All(IsSparkPlacementFailure);

    /// <summary>The spark's journaled failure text without the placement clauses (null when nothing else failed).</summary>
    private static string? SparkFailure(EligibilityCandidate report)
    {
        var failed = report.Failed.Where(failure => !IsSparkPlacementFailure(failure)).ToList();
        return failed.Count == 0 ? null : string.Join(",", failed);
    }

    private static bool IsSparkPlacementFailure(string failure)
        => failure.StartsWith("presence:", StringComparison.Ordinal);

    /// <summary>
    /// SECONDARY-THEMES: true when the only conditions the probe reading left unmet are the act's own precondition
    /// expression and the SCENE-PLACEMENT clauses that expression/capability gate judges as movable. A failure of any
    /// OTHER gate — intention, a boundary rule, a hard limit, a cooldown, the scene/arena placement it cannot move — is
    /// not "the tableau will arrive", so the act is not counted as expected.
    /// <para>
    /// SPARK PRESENCE FIX (2026-11-24): <c>presence:&lt;role&gt;</c> is <see cref="SceneTableau"/>-movable (people move,
    /// rooms empty), so it no longer disqualifies the Expected branch. Before this, an act whose only missing condition
    /// was that the pair/suitor was not in the room reported BOTH <c>preconditions</c> and <c>presence:role</c>, the
    /// count was 2, and the capability gate answered None — the Expected branch was effectively unreachable for the
    /// co-presence case, which is the starvation this release fixes. A cast-state failure still disqualifies it.
    /// </para>
    /// </summary>
    private static bool OnlyThePreconditionFailed(Evaluation evaluation)
    {
        var failed = evaluation.Report.Failed;
        if (failed.Count == 0)
        {
            return false;
        }

        var precondition = false;
        foreach (var item in failed)
        {
            if (string.Equals(item, "preconditions", StringComparison.Ordinal))
            {
                precondition = true;
                continue;
            }

            if (item.StartsWith("presence:", StringComparison.Ordinal))
            {
                continue;
            }

            return false;
        }

        return precondition;
    }

    /// <summary>
    /// THEME-ARC (2026-11-21): a live theme's ACTS carry the live-beat bias — the 40% share of the theme weight,
    /// multiplied by the slot's advance bias — instead of the ordinary tag sum, exactly as the retired chain's next-stage
    /// entry used to. Only a non-chain <c>theme:&lt;family&gt;</c> entry of a live family is touched; every other
    /// candidate keeps the ordinary bias.
    /// </summary>
    private static void BiasLiveThemeActs(
        List<Evaluation> evaluations,
        IReadOnlyList<LiveTheme> live,
        IReadOnlyDictionary<string, decimal> weights,
        decimal influence)
    {
        if (live.Count == 0)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            var payload = evaluation.Storylet.Payload;
            if (!ThemeArc.IsAct(payload))
            {
                continue;
            }

            LiveTheme? entry = null;
            foreach (var candidate in live)
            {
                if (ThemeArc.FamiliesOf(payload).Contains(candidate.Theme, StringComparer.Ordinal)
                    && (entry is null || candidate.Slot == ThemeSlot.Dominant))
                {
                    entry = candidate;
                }
            }

            if (entry is null)
            {
                continue;
            }

            weights.TryGetValue(entry.Theme, out var weight);
            var bias = ThemeIgnition.LiveTendencyBias(weight, influence)
                * (entry.Slot == ThemeSlot.Dominant ? ThemeIgnition.DominantAdvanceBias : ThemeIgnition.SecondaryAdvanceBias);
            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with
                {
                    TendencyBias = bias,
                    Salience = evaluation.Report.IntentionStrength
                        * evaluation.Report.Interest
                        * evaluation.Report.EnvelopeFit
                        * bias,
                },
            };
        }
    }

    /// <summary>
    /// THEME-ARC §1 (D-06): the retired theme machine leaves selection. Every <c>content:theme</c> entry that was
    /// evaluated this beat is excluded by tag with <see cref="ThemeArc.ChainRetiredFailure"/>; the entries stay in the
    /// pack (another owner's content) and never become drawable again. It runs AFTER the ignition pass, because the spark
    /// entries are the ignition vehicles and their eligibility must still be measured.
    /// </summary>
    private static void RetireThemeChain(List<Evaluation> evaluations)
    {
        for (var index = 0; index < evaluations.Count; index++)
        {
            if (ThemeArc.IsChainEntry(evaluations[index].Storylet.Payload))
            {
                Exclude(evaluations, index, ThemeArc.ChainRetiredFailure);
            }
        }
    }

    /// <summary>
    /// COHESION STAGE 2 (2026-11-22): the thread pass. While a thread is live (<see cref="SceneThread.Read"/>):
    /// <list type="bullet">
    /// <item>a beat of the thread's own kind keeps <see cref="SceneThread.ContinueInterestMultiplier"/>× its interest, and
    /// that is the ONLY thing a beat of the same kind can do: it never resolves its own thread;</item>
    /// <item>a beat whose kind RESOLVES the thread's kind keeps <see cref="SceneThread.ResolveInterestMultiplier"/>× — it
    /// earns the interruption by ending the thread — but only once the thread has served
    /// <see cref="SceneThread.MinBeats"/>. Before that it is a candidate on the ordinary path, at its authored weight and
    /// with no resolve bonus; if it is drawn the writer starts it without resolving the young thread.</item>
    /// <item>a world beat keeps <see cref="SceneThread.WorldInterestCap"/>× (the world may interrupt, but not outdraw);</item>
    /// <item>an ordinary beat of another kind (or an unthreaded ordinary beat) is EXCLUDED with
    /// <c>thread:&lt;live kind&gt;</c>. That now includes the escalation family: stage 1 exempted it so "the scene can
    /// always run to its next rung", and the measured consequence was that no other thread could ever hold a beat — a
    /// rung interrupted every thread on the very next step. The reservation (below) is what still guarantees the ladder
    /// its share; once it stops at the band's ceiling, every family competes on its authored weight.</item>
    /// <item>a LIVE theme's beats are exempt (the theme machine's own life), and the chain entries are left to the
    /// ignition pass, exactly as before.</item>
    /// </list>
    /// If the exclusions would leave NO selectable candidate the pass keeps every candidate eligible and applies only the
    /// multipliers: a thread that dead-ends the selector is worse than an incoherent beat. The escape hatch is
    /// deterministic (it depends only on the eligible counts) and is recorded in the decisions log.
    /// </summary>
    private static void ApplyThread(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Threads is not { Live: { } live })
        {
            return;
        }

        // An operator (or harness) pin is an explicit override, not a draw: it is never thread-excluded and never biased.
        // The pin's own thread consequence is handled at commit (a pinned beat does not become the scene's thread).
        if (request.PickedStoryletId is not null)
        {
            return;
        }

        var canResolve = SceneThread.CanResolve(request.Threads);
        var exclusions = new List<int>();
        var multipliers = new Dictionary<int, decimal>();
        var survivors = 0;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
            {
                continue;
            }

            if (IsContentTheme(evaluation.Storylet)
                || IsLiveThemeBeat(evaluation.Storylet, request.Themes?.Live))
            {
                survivors++;
                continue;
            }

            // THE LADDER MUST BE ABLE TO OPEN ITS FIRST SCENE (D-142 night 368f2886, 2026-11-29): with NO scene open, an
            // escalation beat is never excluded by the thread. The Stage 2 rule below is right INSIDE a scene - the
            // every-third-beat escalation reservation then guarantees the ladder its share - but the reservation only runs
            // in an open scene, and no scene can open without a first act. The measured night: 40 beats, all 29 acts
            // evaluated every beat, the ladder excluded by `thread:exposure` on the beats where it fit, ZERO acts drawn,
            // so no scene, so no finish, all night.
            if (request.Scene is not { IsOpen: true } && IsEscalation(evaluation.Storylet))
            {
                survivors++;
                continue;
            }

            var kind = SceneThread.KindOf(evaluation.Storylet);
            if (kind is null)
            {
                if (SceneThread.IsWorldBeat(evaluation.Storylet.Payload))
                {
                    multipliers[index] = SceneThread.WorldInterestCap;
                    survivors++;
                }
                else
                {
                    exclusions.Add(index);
                }

                continue;
            }

            if (string.Equals(kind, live.Kind, StringComparison.Ordinal))
            {
                multipliers[index] = SceneThread.ContinueInterestMultiplier;
                survivors++;
                continue;
            }

            if (SceneThread.Resolves(kind).Contains(live.Kind, StringComparer.Ordinal))
            {
                if (canResolve)
                {
                    multipliers[index] = SceneThread.ResolveInterestMultiplier;
                }
                else
                {
                    // MINIMUM LIFE: the interruption is legal, but not yet. It stays a candidate at its authored weight
                    // (the beat is not lost, and a different kind may still be drawn) but earns no resolve bonus; when it
                    // is drawn the writer starts its own thread WITHOUT a `thread-resolve` for the young one, because the
                    // young thread was never allowed to have an ending (SceneThread.PlanChange).
                }

                survivors++;
                continue;
            }

            exclusions.Add(index);
        }

        var escapeHatch = survivors == 0;
        foreach (var index in exclusions)
        {
            if (escapeHatch)
            {
                // The thread cannot be continued and nothing else may interrupt it: keep the beat and pay only the world
                // cap if it is one (it is not, by construction). A no-op here is deliberate.
                continue;
            }

            Exclude(evaluations, index, SceneThread.MismatchFailurePrefix + live.Kind);
        }

        foreach (var pair in multipliers)
        {
            ScaleInterest(evaluations, pair.Key, pair.Value);
        }
    }

    /// <summary>
    /// COHESION STAGE 2 (2026-11-22): the escalation reservation, now bounded by the intensity band.
    /// <para>
    /// <b>The rule.</b> Let <c>D</c> be <see cref="SceneSelectionContext.LadderDepth"/> (the deepest ladder rung that
    /// LANDED in the open scene, i.e. the leading digit of its <c>intimacy-step</c> code) and <c>C</c> be
    /// <see cref="IntensityWindow.Ceiling"/> (the permitted intensity ceiling the intensity executor clamps every beat's
    /// rung to; the shipped default is 5). Inside an open scene where the pair are together and at least one escalation
    /// beat is eligible and drawable:
    /// </para>
    /// <list type="bullet">
    /// <item><b>While <c>D &lt; C</c>:</b> every <see cref="EscalationReservationEveryBeats"/>-th beat of the scene
    /// (beats 3, 6, 9, … over <see cref="SceneSelectionContext.BeatsInScene"/>) belongs to the escalation family: exactly
    /// ONE escalation beat remains drawable — the highest salience, ties broken by ordinal id — and every other candidate
    /// is excluded with <see cref="EscalationReservedFailure"/>. On the two unreserved beats of each three the ordinary
    /// weighted draw runs unchanged.</item>
    /// <item><b>Once <c>D &gt;= C</c>:</b> <see cref="EscalationReservationCeilingReached"/> is true and NO reservation is
    /// applied at all — no candidate is excluded and no beat is forced, so the finish family and every other thread take
    /// the beat on their authored weight. The ladder has reached what the intensity window permits; spending every third
    /// beat forcing "the same register again" is how the measured night reached 5a with zero finishes.</item>
    /// <item><b>While <c>D &gt;= C</c> and a finish is eligible:</b> the finish keeps
    /// <see cref="FinishAtCeilingInterestMultiplier"/>× its interest. It is the only escalation the band still permits (a
    /// deeper rung renders in the register the scene is already in), and without this the rung — whose interest saturates
    /// the authored 80 cap — outdraws the finish that the same scene's state has already admitted. The multiplier scales
    /// the existing interest term, exactly like the thread bias and the scene cap: it is not a sixth salience term.</item>
    /// </list>
    /// <para>An operator pin (<see cref="SelectionRequest.PickedStoryletId"/>) never reserves: a pin is not a draw.</para>
    /// <para>
    /// LIVENESS (2026-11-22): <b>the theme act outranks the escalation reservation.</b> When this beat's theme reservation
    /// is <see cref="ThemeReservation.Honoured"/>, the ladder stands down explicitly and the method returns before it can
    /// exclude anything: the live theme's eligible act wins a beat the every-third-beat cadence would otherwise have
    /// taken. The interaction is journaled by the selector as <see cref="ThemeIgnition.OverEscalation"/> on the
    /// reservation line (see <see cref="EscalationWouldClaim"/>). This is defence in depth, not the only mechanism — the
    /// theme reservation is applied before this pass and has already excluded every non-act — but a precedence rule
    /// that exists only as an ordering accident is one refactor away from being lost.
    /// </para>
    /// </summary>
    private static void ApplyEscalationShare(
        List<Evaluation> evaluations,
        SelectionRequest request,
        ThemeReservation? themeReservation,
        out BudgetPromotion? budgetPromotion)
    {
        budgetPromotion = null;
        if (request.PickedStoryletId is not null
            || themeReservation is { Honoured: true }
            || request.Scene is not { IsOpen: true, PairTogether: true } scene
            || scene.BeatsInScene <= 0)
        {
            return;
        }

        // D-142 spec v2 §4/§5: THE ACT BUDGET. When the scene kind's budget is spent, the matching finish family is
        // promoted on this beat whether or not the ladder has reached the ceiling (Amendment 1) — it is a promotion of
        // an ALREADY ELIGIBLE finish, never an eligibility bypass — and it is exempt from the escalation reservation the
        // first time in the scene (a finish closes the ladder, so a second exemption could never apply).
        var budgetSpent = scene.ActBudget > 0
            && scene.ActFinishAllowed
            && scene.ActsLanded >= scene.ActBudget;
        var exemptAvailable = budgetSpent && scene.Finishes.Count == 0;
        var promoted = false;
        var exempted = false;
        if (budgetSpent)
        {
            promoted = ApplyFinishAtBudget(evaluations);
            budgetPromotion = new BudgetPromotion(
                scene.ActKind,
                scene.ActBudget,
                scene.ActsLanded,
                Spent: true,
                FinishAllowed: scene.ActFinishAllowed,
                FinishPromoted: promoted,
                FinishExempted: false);
        }

        if (EscalationReservationCeilingReached(scene, request.IntensityWindow))
        {
            // The ceiling term and the budget term are never stacked: a budget-spent beat already carries the product.
            if (!budgetSpent)
            {
                ApplyFinishAtCeiling(evaluations);
            }

            return;
        }

        var best = -1;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !IsEscalation(evaluation.Storylet))
            {
                continue;
            }

            if (best < 0
                || evaluation.Report.Salience > evaluations[best].Report.Salience
                || (evaluation.Report.Salience == evaluations[best].Report.Salience
                    && string.CompareOrdinal(evaluation.Storylet.Id, evaluations[best].Storylet.Id) < 0))
            {
                best = index;
            }
        }

        if (best < 0)
        {
            return;
        }

        var reserved = scene.BeatsInScene >= EscalationReservationEveryBeats
            && scene.BeatsInScene % EscalationReservationEveryBeats == 0;
        if (!reserved)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (index == best
                || !evaluations[index].Report.Eligible
                || evaluations[index].Report.Salience <= 0m)
            {
                continue;
            }

            // D-142 Amendment 1: a budget-spent beat's eligible FINISH is exempt from the reservation (once per scene —
            // a finish closes the ladder, so after one there is nothing left to exempt). The reservation exists to force
            // variety; the budget is the stronger state signal, and without the exemption the promotion could be excluded
            // on exactly the beat it is supposed to own.
            if (exemptAvailable && IsFinishFamily(evaluations[index].Storylet))
            {
                exempted = true;
                continue;
            }

            Exclude(evaluations, index, EscalationReservedFailure);
        }

        if (budgetPromotion is not null)
        {
            budgetPromotion = budgetPromotion with { FinishExempted = exempted };
        }
    }

    /// <summary>
    /// True when the finish fact names the MAN as the one who came. His finish writes <c>{a: other, b: wife}</c>; hers writes
    /// <c>{a: wife, b: other}</c>. With no wife bound in the request the check cannot be made and every finish counts as his
    /// (the pre-2026-11-29 behaviour), so a fixture with no cast is unchanged.
    /// </summary>
    public static bool IsHisFinishFact(Fact fact, string? wifeId)
    {
        ArgumentNullException.ThrowIfNull(fact);

        if (wifeId is null)
        {
            return true;
        }

        return !(fact.Args.TryGetValue("a", out var a) && a is string who
            && string.Equals(who, wifeId, StringComparison.Ordinal));
    }

    /// <summary>The wife's agent id from the request's cast, or null when no agent carries the wife role.</summary>
    public static string? WifeIdOf(SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        foreach (var agent in request.Agents)
        {
            if (string.Equals(agent.Role, "wife", StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    /// <summary>
    /// THE BUDGET MUST BE SPENDABLE (2026-11-29, operator). On the LAST act beat the scene's budget allows
    /// (<c>ActsLanded + 1 &gt;= ActBudget</c>), an eligible act whose code NO his-finish can end is excluded with
    /// <c>budget:must-end-finishable</c> — provided a finishable act is eligible. That is what makes a short encounter
    /// climb fast instead of spending its last beat on "hands on bare skin": the beat that must be the last act is one a
    /// finish can follow, and the finish reservation then holds the next beat for it.
    /// <para>
    /// No finishable act eligible means the pass does NOTHING. A scene whose only legal act is a warm-up still plays it;
    /// the encounter then ends the way the state says (an interruption, a refusal), and the journal shows why.
    /// </para>
    /// </summary>
    private static void ApplyFinishableLastAct(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { IsOpen: true } scene || scene.ActBudget <= 0)
        {
            return;
        }

        if (scene.ActsLanded + 1 < scene.ActBudget)
        {
            return;
        }

        var finishable = FinishableCodes(request);
        if (finishable.Count == 0)
        {
            return;
        }

        var available = false;
        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m
                && ActRungs.CodeOf(evaluation.Storylet.Payload) is { } code
                && finishable.Contains(code))
            {
                available = true;
                break;
            }
        }

        if (!available)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || ActRungs.CodeOf(evaluation.Storylet.Payload) is not { } code
                || finishable.Contains(code))
            {
                continue;
            }

            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with
                {
                    Eligible = false,
                    Salience = 0m,
                    Interest = 0m,
                    Failed = [.. evaluation.Report.Failed, FinishableLastActFailure],
                },
            };
        }
    }

    /// <summary>
    /// The rung codes at least one HIS finish can end — read from the finish storylets' own preconditions
    /// (<see cref="FinishCodes.Of"/>), which is the same list the finish family gates itself on. A code in this set means
    /// "an encounter that reaches me can still end"; a code outside it is a warm-up the budget cannot afford to stop on.
    /// </summary>
    private static HashSet<string> FinishableCodes(SelectionRequest request)
    {
        // THE MOVE CATALOG DECIDES WHAT CAN FINISH (2026-11-30): a rung is finishable when at least one authored move lists
        // its act family. The 1c-1f warm-ups belong to no family, so they are not finishable — that is the operator's design
        // (a scene at that band must climb), and it no longer depends on a code list inside a finish beat.
        var codes = new HashSet<string>(StringComparer.Ordinal);
        if (request.FinishMoves is not { Count: > 0 } moves)
        {
            return codes;
        }

        foreach (var move in moves)
        {
            foreach (var family in move.Acts)
            {
                foreach (var code in FinishMoveSelector.CodesOfFamily(family))
                {
                    codes.Add(code);
                }
            }
        }

        return codes;
    }

    /// <summary>
    /// THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator). A reserved beat: while the scene's budget is spent and no
    /// finish has landed, an eligible his-finish that ends the open act is the ONLY selectable candidate.
    /// <para>
    /// It is the strongest form of the D-142 promotion for one beat, and it exists because a ×4.5 interest bonus is still a
    /// vote in a draw: the encounter could spend its ending on a display, on party chatter, or on a finish that then failed
    /// because the prose had walked the pair into different rooms. The reservation is state-derived (budget spent + no
    /// finish), it is released the moment a finish lands, and when nothing eligible remains it does nothing at all.
    /// </para>
    /// </summary>
    private static void ApplyFinishReservation(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.Scene is not { FinishPending: true })
        {
            return;
        }

        var open = request.Scene.OpenActCode;
        var reserved = false;
        var specific = false;
        foreach (var evaluation in evaluations)
        {
            if (IsReservedFinish(evaluation, open))
            {
                reserved = true;
                if (!evaluation.Storylet.Payload.Tags.Contains(GenericFinishTag, StringComparer.Ordinal))
                {
                    specific = true;
                }
            }
        }

        // THE SPECIFIC FINISH WINS when it matches: the generic one exists to guarantee an ending, not to replace the
        // richer authored prose (`finish.manual.him` beats `finish.him` whenever 3a is the open act).
        if (specific)
        {
            for (var index = 0; index < evaluations.Count; index++)
            {
                var evaluation = evaluations[index];
                if (IsReservedFinish(evaluation, open)
                    && evaluation.Storylet.Payload.Tags.Contains(GenericFinishTag, StringComparer.Ordinal))
                {
                    evaluations[index] = evaluation with
                    {
                        Report = evaluation.Report with
                        {
                            Eligible = false,
                            Salience = 0m,
                            Interest = 0m,
                            Failed = [.. evaluation.Report.Failed, FinishReservedFailure],
                        },
                    };
                }
            }
        }

        if (!reserved)
        {
            return;
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (IsReservedFinish(evaluation, open))
            {
                continue;
            }

            if (!evaluation.Report.Eligible)
            {
                continue;
            }

            evaluations[index] = evaluation with
            {
                Report = evaluation.Report with
                {
                    Eligible = false,
                    Salience = 0m,
                    Interest = 0m,
                    Failed = [.. evaluation.Report.Failed, FinishReservedFailure],
                },
            };
        }
    }

    /// <summary>An eligible his-finish beat whose own code list ends <paramref name="open"/> (or any his finish when no act
    /// is recorded open, so a scene that opened on a finish is not blocked by a missing anchor).</summary>
    private static bool IsReservedFinish(Evaluation evaluation, string? open)
    {
        if (!evaluation.Report.Eligible || evaluation.Report.Salience <= 0m)
        {
            return false;
        }

        var entry = evaluation.Storylet;
        if (!IsFinishFamily(entry) || !IsHisFinish(entry))
        {
            return false;
        }

        // THE RENDERER IS THE ENDING (2026-11-30): it has no code list — the move catalog already decided that a move is
        // permitted for the open act (that is why it is eligible at all), so it is the reserved ending for any anchor.
        if (entry.Payload.Tags.Contains(FinishRendererTag, StringComparer.Ordinal))
        {
            return true;
        }

        return open is null || FinishCodes.Ends(entry.Payload, open);
    }

    /// <summary>
    /// D-142 spec v2 §5 (Amendment 1): the matching finish keeps
    /// <see cref="FinishAtCeilingInterestMultiplier"/> x <see cref="BudgetFinishBonus"/> on a budget-spent beat, below the
    /// ceiling as well as at it. Every eligible finish already MATCHES — its own precondition requires the recorded
    /// <c>intimacy-step</c> code — so "the matching finish family" is exactly the eligible finish family here.
    /// </summary>
    private static bool ApplyFinishAtBudget(List<Evaluation> evaluations)
    {
        var promoted = false;
        var multiplier = FinishAtCeilingInterestMultiplier * BudgetFinishBonus;
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !IsFinishFamily(evaluation.Storylet)
                // THE FINISH IS HIS ORGASM (2026-11-29, operator): the budget promotes the finish that ENDS the encounter,
                // and that is the man's. A `.her` beat is her peak inside the encounter, not its end - promoting it would
                // spend the budget on a beat after which the encounter still has not finished.
                || !IsHisFinish(evaluation.Storylet))
            {
                continue;
            }

            ScaleInterest(evaluations, index, multiplier);
            promoted = true;
        }

        return promoted;
    }

    /// <summary>
    /// True when the storylet is a finish whose own fact names the MAN as the one who came — the pack's data, not the id:
    /// his finishes carry the <c>finish-him</c> tag (they write <c>finish{a: other, b: wife, place: …}</c>), hers carry
    /// <c>finish-her</c> (<c>finish{a: wife, b: other, type: clitoral}</c>). An untagged finish is treated as his, which is
    /// what every finish was before the split.
    /// </summary>
    public static bool IsHisFinish(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return !entry.Payload.Tags.Contains(FinishHerTag, StringComparer.Ordinal);
    }

    /// <summary>True when the storylet is a finish-family beat (the bare <c>finish</c> tag).</summary>
    private static bool IsFinishFamily(StoryletEntry entry)
        => entry.Payload.Tags.Contains(FinishTag, StringComparer.Ordinal);

    /// <summary>
    /// True when the scene's ladder has reached (or passed) the intensity ceiling in force, so the escalation reservation
    /// must stop. <c>D &gt;= C</c>; a caller with no scene or a zero depth never reaches it.
    /// <para>
    /// THE CHEATING GRADIENT (2026-11-23): a scene that has ALREADY finished at the hand or the mouth has reached its
    /// legitimate end, whatever the intensity ceiling is. The operator's model is that a handjob or a blowjob is a
    /// complete scene, not a rung on the way to intercourse - so the reservation must not spend its every-third-beat slot
    /// pushing the pair deeper past it. The seconds half of this rule is the boundary's <c>sceneSatiety</c>, which closes
    /// the encounter on the finish's own step; this reading covers any same-scene beat between the finish and the close
    /// (and any caller whose boundary runs later). A penetrative finish is NOT included: that act already IS the ceiling.
    /// </para>
    /// </summary>
    public static bool EscalationReservationCeilingReached(SceneSelectionContext scene, IntensityWindow window)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(window);
        return scene.IsOpen && (scene.LadderDepth >= window.Ceiling || FinishEndsTheSceneAtHandOrOral(scene));
    }

    /// <summary>
    /// True when the open scene has already committed a manual or oral finish (her or his). The finish family records its
    /// act on the fact, so the reading is the committed record rather than a re-derivation; grinding and penetrative are
    /// deliberately not "ends at hand/oral".
    /// </summary>
    private static bool FinishEndsTheSceneAtHandOrOral(SceneSelectionContext scene)
    {
        foreach (var finish in scene.Finishes)
        {
            if (string.Equals(finish.Act, "manual", StringComparison.Ordinal)
                || string.Equals(finish.Act, "oral", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// LIVENESS (2026-11-22): would the escalation reservation have claimed THIS beat? — an open scene, the pair together,
    /// the every-<see cref="EscalationReservationEveryBeats"/>-th beat of the scene at or past the cadence, the ladder still
    /// below the band ceiling, and at least one escalation beat eligible and drawable. It is read BEFORE the theme
    /// reservation excludes anything, so "the theme act won a beat the ladder would have taken" can be journaled as a fact
    /// of the beat rather than inferred afterwards. A pin never reserves, so a pinned beat answers false.
    /// </summary>
    private static bool EscalationWouldClaim(List<Evaluation> evaluations, SelectionRequest request)
    {
        if (request.PickedStoryletId is not null
            || request.Scene is not { IsOpen: true, PairTogether: true } scene)
        {
            return false;
        }

        if (scene.BeatsInScene < EscalationReservationEveryBeats
            || scene.BeatsInScene % EscalationReservationEveryBeats != 0
            || EscalationReservationCeilingReached(scene, request.IntensityWindow))
        {
            return false;
        }

        foreach (var evaluation in evaluations)
        {
            if (evaluation.Report.Eligible && evaluation.Report.Salience > 0m && IsEscalation(evaluation.Storylet))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// At/above the ceiling the finish family keeps <see cref="FinishAtCeilingInterestMultiplier"/>× its interest: it is
    /// the only escalation the intensity band still permits (see <see cref="ApplyEscalationShare"/>).
    /// </summary>
    private static void ApplyFinishAtCeiling(List<Evaluation> evaluations)
    {
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !evaluation.Storylet.Payload.Tags.Contains(FinishTag, StringComparer.Ordinal))
            {
                continue;
            }

            ScaleInterest(evaluations, index, FinishAtCeilingInterestMultiplier);
        }
    }

    /// <summary>
    /// Multiplies one evaluated candidate's interest by <paramref name="multiplier"/> and recomputes its salience from the
    /// same five-term product. It is the shared helper for the scene cap's sibling passes (the thread bias), so
    /// the journaled interest and the journaled salience can never disagree about what the draw used.
    /// </summary>
    private static void ScaleInterest(List<Evaluation> evaluations, int index, decimal multiplier)
    {
        var evaluation = evaluations[index];
        var interest = evaluation.Report.Interest * multiplier;
        evaluations[index] = evaluation with
        {
            Report = evaluation.Report with
            {
                Interest = interest,
                Salience = evaluation.Report.IntentionStrength
                    * interest
                    * evaluation.Report.EnvelopeFit
                    * evaluation.Report.TendencyBias,
            },
        };
    }

    /// <summary>
    /// THEME-ARC §2, LIVENESS (2026-11-22), SECONDARY-THEMES (2026-11-23): the act reservation. A live theme's acts own
    /// one beat slot while the theme is live and has not acted: the window is ARMED FROM THE IGNITION BEAT and re-arms
    /// every beat (<see cref="ThemeArc.ReservationEveryBeats"/> = 1) until the theme acts or duds. The retired rule opened
    /// it three beats after ignition and let it expire after three beats without an eligible act — measured over five-seed
    /// sweeps, that is why a live theme committed one act across five nights. While the window is armed and at least one
    /// of the theme's acts is eligible and drawable, every other candidate is excluded
    /// (<c>theme:reserved:&lt;family&gt;</c>) so the beat is a theme act; the act itself is still chosen by the weighted
    /// draw, so which act, when and with whom stays state-driven. A beat with no eligible act leaves the beat ordinary and
    /// is journaled <c>open</c>; the theme's dud deadline is the only thing that ends the window, and it is read in
    /// <see cref="ThemeIgnition.Read"/>.
    /// <para>
    /// <b>Both slots may act (SECONDARY-THEMES, 2026-11-23).</b> The order is the operator's:
    /// <list type="number">
    /// <item>The DOMINANT keeps first refusal. While it has an eligible act and has not acted, only its acts are reserved
    /// (<see cref="ThemeActReason.Dominant"/>), and a secondary act can never displace one.</item>
    /// <item>When the dominant has ALREADY acted this scene, the beat may be the live SECONDARY's
    /// (<see cref="ThemeActReason.Secondary"/>): the dominant's reservation is fulfilled, so the secondary's window is the
    /// only one still armed.</item>
    /// <item>When the dominant is live and still idle but has NO eligible act on this beat, the secondary's eligible act
    /// takes the beat (<see cref="ThemeActReason.NoDominantActEligible"/>) instead of the night getting an idle
    /// dominant and an unused secondary. This is the measured case: exhibitionism held the dominant slot, its display was
    /// playable every beat, and the secondary's own acts — which needed no tableau — were never reserved.</item>
    /// </list>
    /// Nothing here gives a THIRD theme an act: the reservation only ever names the dominant or the secondary slot, and
    /// every candidate that is not a reserved act is excluded by name.
    /// </para>
    /// </summary>
    private static ThemeReservation? ApplyThemeActReservation(
        List<Evaluation> evaluations,
        SelectionRequest request,
        IReadOnlyList<LiveTheme> live)
    {
        if (request.Themes is null || request.PickedStoryletId is not null || live.Count == 0)
        {
            return null;
        }

        LiveTheme? dominant = null;
        LiveTheme? secondary = null;
        foreach (var candidate in live)
        {
            if (candidate.Slot == ThemeSlot.Dominant)
            {
                if (dominant is null)
                {
                    dominant = candidate;
                }
            }
            else if (secondary is null)
            {
                secondary = candidate;
            }
        }

        // An act that landed on or after the ignition beat already fulfils that theme's reservation: the ignition beat
        // itself can carry one (a family act may be the beat that drew the theme in), and the reservation exists to
        // guarantee the theme an act, not a particular beat.
        var dominantActed = dominant is not null && AlreadyActed(request.Themes, dominant);
        var secondaryActed = secondary is not null && AlreadyActed(request.Themes, secondary);
        var dominantActs = dominant is null || dominantActed
            ? new List<int>()
            : EligibleActIndices(evaluations, dominant.Theme);

        // 1. The dominant keeps first refusal.
        if (dominant is not null && dominantActs.Count > 0)
        {
            return Honour(evaluations, request, dominant, ThemeActReason.Dominant, ThemeSlot.Dominant, dominantActs);
        }

        // 2. The secondary may act: the dominant has already acted, or it has no eligible act on this beat.
        if (secondary is not null && !secondaryActed)
        {
            var secondaryActs = EligibleActIndices(evaluations, secondary.Theme);
            if (secondaryActs.Count > 0)
            {
                var reason = dominant is null || dominantActed
                    ? ThemeActReason.Secondary
                    : ThemeActReason.NoDominantActEligible;
                return Honour(evaluations, request, secondary, reason, ThemeSlot.Secondary, secondaryActs);
            }
        }

        // 3. Nothing to reserve on this beat. The record names the theme whose window is the one being read — the dominant
        // when there is one (a fulfilled reservation, or an armed window with no playable act), else the secondary (a
        // fixture where a secondary theme is the only live one).
        var theme = dominant;
        if (theme is null)
        {
            theme = live[0];
        }
        var opens = theme.IgnitedStep;
        // STALL (2026-11-24): the dud deadline is sliding from the theme's last act, so the reservation window ends one
        // beat before max(ignition, last act) + DudBeats. The no-act case is unchanged (ignition + DudBeats - 1).
        var lastAct = request.Themes.LastActStep.TryGetValue(theme.Theme, out var lastKnownAct)
            ? lastKnownAct
            : theme.IgnitedStep;
        var ends = Math.Max(theme.IgnitedStep, lastAct) + ThemeArc.DudBeats - 1;
        var arc = ThemeArc.ArcOf(theme.Theme);
        if (AlreadyActed(request.Themes, theme))
        {
            return new ThemeReservation(
                theme.Theme, arc, opens, ends, ThemeReservationDecision.Fulfilled, []);
        }

        // The window stays armed and this beat is ordinary: there is no expiry decision any more, only the dud deadline
        // (which the caller has already read from committed facts before selection ran). TABLEAU-REACH (2026-11-23): the
        // line also names the clauses that kept the family's acts off the beat, so "a live theme with nothing to play" is
        // diagnosable from the transcript.
        return new ThemeReservation(theme.Theme, arc, opens, ends, ThemeReservationDecision.Open, [])
        {
            Ineligible = IneligibleClauses(evaluations, request, theme.Theme),
        };
    }

    /// <summary>
    /// TABLEAU-REACH (2026-11-23): the clauses that kept a live family's acts off this beat — the union, in authored order
    /// and deduplicated, of every act's false top-level precondition conjuncts. Only acts that got as far as their
    /// precondition (it is the one failure they carry) and bound at least one role are read: an act that failed on its
    /// intention or its cooldown has no bindings to evaluate, and naming clauses there would be a guess.
    /// </summary>
    private static IReadOnlyList<string> IneligibleClauses(
        List<Evaluation> evaluations,
        SelectionRequest request,
        string family)
    {
        var clauses = new List<string>(4);
        var probe = IgnitionFactView.For(request.State, family, request.StepIndex, request.State.ClockMinute);
        foreach (var evaluation in evaluations)
        {
            var payload = evaluation.Storylet.Payload;
            if (evaluation.Report.Eligible
                || evaluation.Report.Salience > 0m
                || evaluation.Bindings.Count == 0
                || !evaluation.Report.Failed.Contains("preconditions", StringComparer.Ordinal)
                || !ThemeArc.IsAct(payload)
                || !ThemeArc.FamiliesOf(payload).Contains(family, StringComparer.Ordinal))
            {
                continue;
            }

            var bindings = AsBindings(evaluation.Bindings);
            foreach (var clause in SceneTableau.FailingClauses(
                CelParser.Parse(payload.Preconditions),
                probe,
                bindings))
            {
                if (!clauses.Contains(clause, StringComparer.Ordinal))
                {
                    clauses.Add(clause);
                }
            }
        }

        return clauses;
    }

    /// <summary>
    /// TABLEAU-REACH (2026-11-23): the bound roles the beat deliberately keeps OUT of its room. A role qualifies when the
    /// beat binds it, does NOT render it, and its own precondition asserts <c>not together(&lt;role&gt;, &lt;other bound
    /// role&gt;)</c> — the adjacent-space mode (<c>publicfacade.slip-aside</c>: "the husband stays in the party room") and
    /// the concealed follower (<c>conceal.watcher.follow</c>: he is hidden and not with her). Measured: those beats were
    /// structurally unreachable, because the placement rule required every bound role to be at the beat's place and the
    /// beat's place is HER room, while the gate required the husband present and NOT with her. Nothing else is relaxed: a
    /// role the precondition does not put apart must still be co-located, and the packed world beats keep the strict rule.
    /// </summary>
    /// <summary>
    /// The bound roles a beat deliberately keeps in another place: the precondition says <c>not together(role, other)</c>.
    /// A non-rendering role has no position to place; a RENDERING role is still exempt (CUCKOLD COMPLETE, 2026-11-23) —
    /// the husband waiting in the hall is staged by the beat, in the hall, while the scene happens in the room. The
    /// exclusion is a state, so the placement gate must not silently require the one placement the act forbids.
    /// </summary>
    private static IReadOnlySet<string> OffSceneRoles(Storylet storylet, IReadOnlyDictionary<string, string> bindings)
    {
        var offScene = new HashSet<string>(StringComparer.Ordinal);
        var parsed = false;
        CelExpression? expression = null;
        foreach (var role in storylet.Roles)
        {
            if (!bindings.ContainsKey(role.Name))
            {
                continue;
            }

            if (!parsed)
            {
                expression = CelParser.Parse(storylet.Preconditions);
                parsed = true;
            }

            if (DeclaresApart(expression!, role.Name, bindings))
            {
                offScene.Add(role.Name);
            }
        }

        return offScene;
    }

    /// <summary>True when the expression contains <c>not together(&lt;role&gt;, &lt;bound role&gt;)</c> either way round.</summary>
    private static bool DeclaresApart(
        CelExpression expression,
        string role,
        IReadOnlyDictionary<string, string> bindings)
    {
        switch (expression)
        {
            case CelUnary unary when string.Equals(unary.Operator, "not", StringComparison.Ordinal):
                if (unary.Operand is CelCall call
                    && call.Target is CelIdentifier identifier
                    && string.Equals(identifier.Name, "together", StringComparison.Ordinal)
                    && call.Arguments.Count == 2
                    && call.Arguments[0].Value is CelIdentifier first
                    && call.Arguments[1].Value is CelIdentifier second)
                {
                    if (string.Equals(first.Name, role, StringComparison.Ordinal) && bindings.ContainsKey(second.Name))
                    {
                        return true;
                    }

                    return string.Equals(second.Name, role, StringComparison.Ordinal) && bindings.ContainsKey(first.Name);
                }

                return false;
            case CelBinary binary:
                return DeclaresApart(binary.Left, role, bindings) || DeclaresApart(binary.Right, role, bindings);
            case CelUnary other:
                return DeclaresApart(other.Operand, role, bindings);
            default:
                return false;
        }
    }

    /// <summary>LIVENESS: true when <paramref name="theme"/> has landed an act on or after its ignition beat.</summary>
    private static bool AlreadyActed(ThemeState state, LiveTheme theme)
        => state.LastActStep.TryGetValue(theme.Theme, out var lastAct) && lastAct >= theme.IgnitedStep;

    /// <summary>
    /// The indices of the beat's evaluations that are this family's eligible, drawable ACTS — the candidates a reservation
    /// may hand the beat to.
    /// </summary>
    private static List<int> EligibleActIndices(List<Evaluation> evaluations, string family)
    {
        var indices = new List<int>();
        for (var index = 0; index < evaluations.Count; index++)
        {
            var evaluation = evaluations[index];
            if (!evaluation.Report.Eligible
                || evaluation.Report.Salience <= 0m
                || !ThemeArc.IsAct(evaluation.Storylet.Payload)
                || !ThemeArc.FamiliesOf(evaluation.Storylet.Payload).Contains(family, StringComparer.Ordinal))
            {
                continue;
            }

            indices.Add(index);
        }

        return indices;
    }

    /// <summary>
    /// SECONDARY-THEMES: the reserved set is the acting slot's acts; every other candidate is excluded by name and the
    /// reservation journals the slot and the reason the family was allowed to act.
    /// </summary>
    private static ThemeReservation Honour(
        List<Evaluation> evaluations,
        SelectionRequest request,
        LiveTheme theme,
        string reason,
        ThemeSlot slot,
        IReadOnlyList<int> actIndices)
    {
        var actIds = new List<string>(actIndices.Count);
        var reserved = new HashSet<int>();
        foreach (var index in actIndices)
        {
            actIds.Add(evaluations[index].Storylet.Id);
            reserved.Add(index);
        }

        for (var index = 0; index < evaluations.Count; index++)
        {
            if (reserved.Contains(index))
            {
                continue;
            }

            // THE LADDER MUST BE ABLE TO OPEN ITS FIRST SCENE (D-142 night 368f2886, 2026-11-29): with NO scene open, a live
            // theme's reservation may not exclude an eligible escalation beat. Inside a scene the theme keeps its priority
            // (the every-third-beat escalation reservation still guarantees the ladder its share), but before the first
            // act there is no such guarantee, and the reservation re-arms every beat - so excluding the ladder here is not
            // "one beat for the theme", it is "no act at all". The measured night had all eleven entry acts excluded by
            // `theme:reserved:public-facade` on the beats where they fit, and zero acts in 40 beats.
            if (request.Scene is not { IsOpen: true }
                && evaluations[index].Report.Eligible
                && evaluations[index].Report.Salience > 0m
                && IsEscalation(evaluations[index].Storylet))
            {
                continue;
            }

            Exclude(evaluations, index, ThemeArc.ReservedFailure(theme.Theme));
        }

        return new ThemeReservation(
            theme.Theme,
            ThemeArc.ArcOf(theme.Theme),
            theme.IgnitedStep,
            theme.IgnitedStep + ThemeArc.DudBeats - 1,
            ThemeReservationDecision.Honoured,
            actIds)
        {
            ActSlot = slot == ThemeSlot.Dominant ? "dominant" : "secondary",
            ActReason = reason,
        };
    }

    /// <summary>
    /// THEME-ARC §3: the engine effects a drawn theme act commits (its family's milestone). Empty for a non-act, so an
    /// ordinary beat's effect list is unchanged.
    /// </summary>
    private static IReadOnlyList<string> ThemeActMilestoneEffects(StoryletEntry entry)
        => ThemeArc.MilestoneEffects(entry.Payload);

    /// <summary>
    /// LIVENESS (2026-11-22), SECONDARY-THEMES (2026-11-23): the LIVE themes whose act this beat drew — the counter's "a
    /// theme acted" reading, with the slot each act came from and the reason it was allowed. It is the same predicate
    /// <see cref="ThemeWindowEffects"/> uses for <c>reservation: 'honoured'</c> (an act, tagged with a live family), so the
    /// journal, the counter and the committed record can never disagree; an act of a family that is not live is not a
    /// theme act and is not counted.
    /// <para>
    /// The reason is the reservation's own when the beat was reserved for that family (<c>dominant</c>, <c>secondary</c> or
    /// <c>no-dominant-act-eligible</c>). An act of a live family drawn by the ORDINARY draw — a theme that already acted
    /// keeps some weight on its own beats — is journaled by its slot's default reason (<c>dominant</c> /
    /// <c>secondary</c>), because it was not the reservation that handed it the beat.
    /// </para>
    /// </summary>
    private static IReadOnlyList<ThemeActRecord> ChosenActRecords(
        StoryletEntry chosen,
        IReadOnlyList<LiveTheme> live,
        ThemeReservation? reservation)
    {
        if (live.Count == 0 || !ThemeArc.IsAct(chosen.Payload))
        {
            return [];
        }

        var acts = new List<ThemeActRecord>(2);
        foreach (var family in ThemeArc.FamiliesOf(chosen.Payload))
        {
            foreach (var theme in live)
            {
                if (!string.Equals(theme.Theme, family, StringComparison.Ordinal))
                {
                    continue;
                }

                var reason = theme.Slot == ThemeSlot.Dominant
                    ? ThemeActReason.Dominant
                    : ThemeActReason.Secondary;
                if (reservation is { Honoured: true } honoured
                    && honoured.ActReason is { } reservedReason
                    && string.Equals(honoured.Theme, family, StringComparison.Ordinal))
                {
                    reason = reservedReason;
                }

                acts.Add(new ThemeActRecord(family, theme.Slot, reason));
                break;
            }
        }

        return acts;
    }

    private static void Exclude(List<Evaluation> evaluations, int index, string failure)    {
        var evaluation = evaluations[index];
        var failed = new List<string>(evaluation.Report.Failed) { failure };
        evaluations[index] = evaluation with
        {
            Report = evaluation.Report with
            {
                Eligible = false,
                Failed = failed,
                Interest = 0m,
                Salience = 0m,
            },
        };
    }

    private static Evaluation Evaluate(
        StoryletEntry entry,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        ref long tiebreakIndex,
        List<RngDraw> draws)
    {
        var storylet = entry.Payload;
        if (storylet.Initiator is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': required.");
        }

        var initiatorRole = storylet.Initiator.Role;
        var world = storylet.Initiator.World == true;
        if (initiatorRole is not null && world)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': exactly one of 'role' or 'world' is allowed.");
        }

        if (initiatorRole is null && !world)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'initiator': exactly one of 'role' or 'world' is required.");
        }

        var failed = new List<string>();

        // WHY (2026-11-29): the false top-level conjuncts behind a `preconditions` failure, so the journal names the gate.
        IReadOnlyList<string> failedClauses = [];

        // D-122 change 5 (2026-11-28): MONOTONIC WITHIN A SCENE, AND A FINISH CLOSES THE LADDER - delegated to LadderPolicy, which
        // is unit-tested on its own. Scene-context callers only; a fixture with no scene has nothing to be monotonic inside.
        if (LadderGate(entry, request) is { } ladderFailure)
        {
            failed.Add(ladderFailure);
        }

        // THE FINISH FOLLOWS THE ACT (2026-11-29, operator: "act.manual.him -> finish in the next step"). While an act is
        // recorded open, only the finishes whose own code list ends THAT act are candidates. Without this the draw can end a
        // handjob with a grinding finish (measured on night 316170b2: `finish.grinding` drawn at step 13 because 1c-1g were
        // recorded earlier in the scene, while the act open at that moment was 1d) — a finish that is eligible for the
        // SCENE's history but not for the act on the page.
        if (request.Scene?.OpenActCode is { Length: > 0 } openCode
            && storylet.Tags.Contains(FinishTag, StringComparer.Ordinal)
            // THE RENDERER ENDS ANY ACT (2026-11-29, D-146): it carries no code list, so there is nothing to match against the
            // open act — the MOVE CATALOG decides whether a landing is permitted, and `finish:no-permitted-move` closes the
            // gate when it is not. Exempting only the retired 'finish-generic' tag meant the live renderers were refused with
            // 'finish:not-the-open-act' on every beat with an act open (measured in session 5e926fee: the renderer was never
            // selectable, so every encounter closed without a finish).
            && !storylet.Tags.Contains(FinishRendererTag, StringComparer.Ordinal)
            && !FinishCodes.Ends(storylet, openCode))
        {
            failed.Add(FinishNotTheOpenActFailure + " (open act " + openCode + ")");
        }

        // FINISH-LOCATIONS IS THE FINISH (2026-11-30): a finish-renderer beat is a candidate only when a finishing move is
        // permitted — its own precondition cannot know her limits or the act family, so the move catalog decides.
        if (storylet.Tags.Contains(FinishRendererTag, StringComparer.Ordinal)
            && request.FinishMoves is { Count: > 0 })
        {
            var finishRequest = FinishMoveSelector.ForState(
                agents,
                request.Scene?.OpenActCode,
                request.FinishMoves,
                draw: 0.5);
            if (finishRequest is null || FinishMoveSelector.TrySelect(finishRequest) is null)
            {
                failed.Add(FinishNoPermittedMoveFailure);
            }
        }

        var boundaryIds = new List<string>();
        var intentionStrength = WorldIntentionStrength;
        string? sceneLocationId = null;
        IReadOnlyList<string> arrivedAgentIds = [];
        var initiatorAgents = new List<(AgentRuntime Agent, decimal Strength)>();

        if (initiatorRole is not null)
        {
            foreach (var agent in agents)
            {
                // MULTIPLE OTHER MEN (2026-11-23): an `other`-initiated beat may be initiated by ANY other man.
                if (!DramaRoles.SlotMatches(initiatorRole, agent.Role))
                {
                    continue;
                }

                if (request.Intentions.TryGetStrength(agent.AgentId, entry.Id, out var strength))
                {
                    initiatorAgents.Add((agent, strength));
                }
            }

            if (initiatorAgents.Count == 0)
            {
                failed.Add("intention");
                intentionStrength = 0m;
            }
            else
            {
                initiatorAgents.Sort(CompareInitiatorCandidates);
                intentionStrength = initiatorAgents[0].Strength;
            }
        }

        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (failed.Count == 0)
        {
            var chosen = ChooseBinding(entry, initiatorRole, initiatorAgents, request, agents, ref tiebreakIndex, draws, failed);
            if (chosen is null)
            {
                if (initiatorRole is not null)
                {
                    intentionStrength = 0m;
                }

                return new Evaluation(entry, 
                    new EligibilityCandidate(entry.Id, bindings, false, failed, intentionStrength, 0m, 0m, 0m, 0m, failedClauses),
                    bindings,
                    boundaryIds,
                    SceneLocationId: null,
                    ArrivedAgentIds: []);
            }

            bindings = chosen;

            if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var chosenInitiator))
            {
                foreach (var candidate in initiatorAgents)
                {
                    if (string.Equals(candidate.Agent.AgentId, chosenInitiator, StringComparison.Ordinal))
                    {
                        intentionStrength = candidate.Strength;
                    }
                }
            }

            var preconditions = CelEvaluator.Evaluate(
                CelParser.Parse(storylet.Preconditions),
                request.State,
                AsBindings(bindings));

            if (preconditions is not bool holds)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='Storylet', EntryId='{entry.Id}' field 'preconditions': expected Bool, got {preconditions.GetType().Name}.");
            }

            if (!holds)
            {
                // WHY (2026-11-29): "preconditions" alone cannot answer "why is there no orgasm / no act". Name the false
                // top-level conjuncts in authored order, so the eligibility journal says which gate refused instead of the
                // bare word. The clause list is bounded (the authored conjunction is short) and it is only computed for a
                // candidate that already failed, so the selection cost is unchanged for everything eligible.
                failed.Add("preconditions");
                failedClauses = SceneTableau.FailingClauses(
                    CelParser.Parse(storylet.Preconditions),
                    request.State,
                    AsBindings(bindings));
            }

            boundaryIds.AddRange(EvaluateBoundaries(entry, bindings, agents, request, failed));
            EvaluateHardLimits(entry, bindings, agents, failed);
            EvaluateCooldowns(entry, bindings, initiatorRole, request, failed);
            EvaluateScene(entry, request, failed);

            // ARCHITECTURE-V2 section 16.1 rule 3: the beat's place is resolved from the declared location, a declared
            // relocation policy (the scenario's most private place), the role the beat's own movements gather everyone
            // to, or the initiator; and every bound role must be there OR be brought there by a movement the storylet
            // itself declares (move/move_to, or the relocation's movement of its own roles). A role that would have to be
            // teleported makes the candidate INELIGIBLE instead; that movement is not silent, it commits with the beat.
            //
            // THE PARTY AS CONCURRENT ARENAS (2026-11-23): a storylet that declares an `arena` happens where the
            // TIMETABLE says that arena is at this minute, and the beat moves its roles there. An arena that is not live
            // (or that this scenario does not declare) makes the candidate ineligible by the arena's own name — never a
            // fallback to some other room, and never a configuration failure for a scenario with no schedule.
            var ambient = request.Affair;
            var affair = AffairPlacement.ForBeat(
                ambient is null ? AffairContext.None : ambient,
                bindings);
            var arenaLocationId = storylet.Arena is null
                ? null
                : ArenaSchedule.LocationIdOf(request.LiveArenas, storylet.Arena);
            var arenaApplied = storylet.Arena is not null && arenaLocationId is not null;
            if (storylet.Arena is not null && arenaLocationId is null)
            {
                failed.Add($"arena:{storylet.Arena}");
            }
            else
            {
                sceneLocationId = ScenePlacement.TryResolve(
                    storylet,
                    bindings,
                    agents,
                    request.Places,
                    entry.Id,
                    affair: affair,
                    arenaLocationId: arenaLocationId);
                var relocationApplied = ScenePlacement.RelocationApplied(
                    storylet,
                    bindings,
                    agents,
                    request.Places,
                    sceneLocationId,
                    affair: affair);
                var movements = ScenePlacement.Movements(storylet, sceneLocationId, relocationApplied, arenaApplied);
                if (sceneLocationId is null)
                {
                    failed.Add("presence:scene");
                }
                else
                {
                    // TABLEAU-REACH (2026-11-23): a role the beat deliberately keeps OUT of its room does not have to be
                    // in it. Only roles the precondition itself puts apart (`not together(<role>, <other>)`) qualify — the
                    // adjacent-space facade mode, the concealed follower, and (CUCKOLD COMPLETE, 2026-11-23) the husband
                    // waiting in the hall: the exclusion is the STATE the beat fires in, so he must not have to be in the
                    // room it happens in. Every other bound role must still be at the beat's place, exactly as before.
                    var offScene = OffSceneRoles(storylet, bindings);
                    var required = new List<string>(storylet.Roles.Count);
                    foreach (var role in storylet.Roles)
                    {
                        if (!offScene.Contains(role.Name))
                        {
                            required.Add(role.Name);
                        }
                    }

                    foreach (var missing in ScenePlacement.MissingRoles(bindings, agents, sceneLocationId, movements, required))
                    {
                        failed.Add($"presence:{missing}");
                    }

                    arrivedAgentIds = ScenePlacement.ArrivedAgentIds(
                        ScenePlacement.ArrivedRoles(movements, bindings, agents, sceneLocationId),
                        bindings);

                    // TABLEAU-REACH (2026-11-23): a declared place affordance is a placement fact, checked here with the
                    // other placement facts. `world.at-the-table` needs a table; the living room and the game room declare
                    // one, the kitchen does not. Refused by name so the reservation journal can say which clause failed.
                    if (storylet.RequiresSurface is { } surface
                        && !ScenePlacement.HasSurface(request.Places, sceneLocationId, surface))
                    {
                        failed.Add("surface:" + surface);
                    }
                }
            }
        }

        if (failed.Count > 0)
        {
            return new Evaluation(entry, 
                new EligibilityCandidate(entry.Id, bindings, false, failed, intentionStrength, 0m, 0m, 0m, 0m, failedClauses),
                bindings,
                boundaryIds,
                sceneLocationId,
                arrivedAgentIds);
        }

        // Interest is evaluated PER CANDIDATE under the candidate's own role bindings, which is what makes a
        // state-scaled rung weight possible: the same storylet expression resolves differently depending on whom the
        // roles bind and what their needs are. A constant payload ("10") is simply a literal expression.
        var interestValue = CelEvaluator.Evaluate(
            CelParser.Parse(storylet.Interest),
            request.State,
            AsBindings(bindings));

        if (interestValue is not decimal interest)
        {
            throw new DramaConfigurationException(
                "DRAMA-CEL-003",
                $"Kind='Storylet', EntryId='{entry.Id}' field 'interest': expected Number, got {interestValue.GetType().Name}.");
        }

        // Interest may be authored as a function of live state (W7 Option A), so a candidate's expression can evaluate
        // below zero for some bindings even though the catalog is valid. Clamp to zero instead of rejecting the whole
        // selection: salience already treats zero as "not drawable", and the clamp keeps the expression total over the
        // whole legal state range. It is never negative and the clamped value is what the journal reports.
        if (interest < 0m)
        {
            interest = 0m;
        }

        // THE PARTY AS CONCURRENT ARENAS (2026-11-23): a live arena is what is AVAILABLE at this minute, and the beat's
        // own place is what decides whether this candidate is in it. The draw scales the EXISTING interest term (like the
        // scene cap and the thread bias do) — it is not a sixth salience term and it never excludes: a beat outside
        // every arena is exactly as eligible as before.
        var arenaBias = ArenaSchedule.BiasAt(request.LiveArenas, agents, sceneLocationId, arrivedAgentIds);
        if (arenaBias != 1m)
        {
            interest *= arenaBias;
        }

        // The scene loop (2026-11-20): while a scene is open and the pair are together, the ordinary pool is damped so
        // the next beat is more of the scene. The cap is applied to interest, so the journaled interest is the value the
        // draw actually used; escalation, the interrupted families and a live theme's own beats are exempt (see
        // SceneOrdinaryInterestCap). A content:theme entry keeps full interest too: its eligibility is the ignition gate's
        // to decide, and damping a just-ignited spark here would weaken the very beat the theme exists to play.
        if (request.Scene is { IsOpen: true, PairTogether: true }
            && !IsEscalation(entry)
            && !IsSceneInterruption(entry)
            && !IsContentTheme(entry)
            && !IsLiveThemeBeat(entry, request.Themes?.Live))
        {
            interest *= SceneOrdinaryInterestCap;
        }

        var envelopeFit = IntensityExecutor.EnvelopeFit(storylet.IntensityBand, request.IntensityWindow);
        var tendencyBias = TendencyBias(entry, request);
        // ARCHITECTURE-V2 section 11.2: exactly the five-term product. A sixth term is a design change, not a bug fix.
        var salience = intentionStrength * interest * envelopeFit * tendencyBias;

        return new Evaluation(entry, 
            new EligibilityCandidate(
                entry.Id,
                bindings,
                true,
                [],
                intentionStrength,
                interest,
                envelopeFit,
                tendencyBias,
                salience,
                [])
            {
                ArenaBias = arenaBias,
            },
            bindings,
            boundaryIds,
            sceneLocationId
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Storylet '{entry.Id}' is eligible with no scene location; a beat always happens somewhere "
                    + "(ARCHITECTURE-V2 section 16.1)."),
            arrivedAgentIds);
    }

    private static SortedDictionary<string, string>? ChooseBinding(
        StoryletEntry entry,
        string? initiatorRole,
        IReadOnlyList<(AgentRuntime Agent, decimal Strength)> initiatorAgents,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents,
        ref long tiebreakIndex,
        List<RngDraw> draws,
        List<string> failed)
    {
        var orderedRoles = new List<StoryletRole>(entry.Payload.Roles);
        orderedRoles.Sort(CompareRoles);

        var slots = new List<(string Name, string Eligibility)>(orderedRoles.Count);
        foreach (var role in orderedRoles)
        {
            slots.Add((role.Name, role.Eligibility));
        }

        var seeds = new List<SortedDictionary<string, string>>();
        if (initiatorRole is null)
        {
            seeds.Add(new SortedDictionary<string, string>(StringComparer.Ordinal));
        }
        else
        {
            foreach (var candidate in initiatorAgents)
            {
                seeds.Add(new SortedDictionary<string, string>(StringComparer.Ordinal)
                {
                    [initiatorRole] = candidate.Agent.AgentId,
                });
            }
        }

        var results = new List<SortedDictionary<string, string>>();
        var blocked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var seed in seeds)
        {
            var search = RoleBinder.Enumerate(slots, seed, agents, request.State);
            results.AddRange(search.Bindings);
            foreach (var role in search.BlockedRoles)
            {
                blocked.Add(role);
            }
        }

        if (results.Count == 0)
        {
            if (blocked.Count == 0)
            {
                failed.Add("binding");
                return null;
            }

            var names = new List<string>(blocked);
            names.Sort(StringComparer.Ordinal);
            foreach (var name in names)
            {
                failed.Add($"role:{name}");
            }

            return null;
        }

        // MULTIPLE OTHER MEN (2026-11-23): the binder used to return ONE binding dictionary and the beat was then
        // evaluated against it, so a beat that COULD have fitted an eligible suitor was marked ineligible because the
        // tie-break had picked the other one. Two rules now decide, in this order:
        //  1. prefer an assignment whose PRECONDITIONS already hold (the state is available here, before the boundary,
        //     cooldown and placement gates, exactly as the beat's own gate reads it);
        //  2. prefer the assignment whose pool men are PRESENT with the beat's anchor (the wife when bound), then the one
        //     with the stronger wife-to-him dyad (attraction / familiarity / trust), slot by slot in role order — so a
        //     beat binding `other` and `other2` gives the stronger suitor `other` and the second man `other2`.
        // The RNG tie-break still decides between assignments the rules cannot separate, so the draw stream is unchanged.
        var preferred = PreferPreconditions(entry, results, request);
        if (preferred.Count > 0)
        {
            results = preferred;
        }

        var ranked = RankPoolBindings(entry, orderedRoles, results, request, agents);
        if (ranked.Count == 1)
        {
            return ranked[0];
        }

        if (ranked.Count == 0)
        {
            return results[0];
        }

        var draw = NextDraw(TiebreakStream, tiebreakIndex, request.SessionSeed, "binding-tiebreak");
        draws.Add(draw);
        tiebreakIndex++;

        var index = (int)(draw.Value * ranked.Count);
        if (index >= ranked.Count)
        {
            index = ranked.Count - 1;
        }

        return ranked[index];
    }

    /// <summary>
    /// MULTIPLE OTHER MEN: the assignments whose precondition is TRUE on the shared state, or an empty list when none is
    /// (the beat then reports its precondition failure exactly as before). Evaluated per assignment because a pool beat's
    /// gate names the bound men (`fact('courted', {a: other, b: wife})`), so the orientation is part of the question.
    /// </summary>
    private static List<SortedDictionary<string, string>> PreferPreconditions(
        StoryletEntry entry,
        List<SortedDictionary<string, string>> results,
        SelectionRequest request)
    {
        if (results.Count < 2)
        {
            return results;
        }

        var expression = CelParser.Parse(entry.Payload.Preconditions);
        var passing = new List<SortedDictionary<string, string>>(results.Count);
        foreach (var bindings in results)
        {
            var value = CelEvaluator.Evaluate(expression, request.State, AsBindings(bindings));
            if (value is not bool holds)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='Storylet', EntryId='{entry.Id}' field 'preconditions': expected Bool, got {value.GetType().Name}.");
            }

            if (holds)
            {
                passing.Add(bindings);
            }
        }

        return passing;
    }

    /// <summary>
    /// MULTIPLE OTHER MEN: ranks the candidate assignments for a beat that binds at least one pool slot. The comparison is
    /// lexicographic over the pool slots in ROLE order, each slot contributing (is the man in the anchor's room, his
    /// wife-to-him dyad strength). A non-pool beat returns every assignment unchanged, so the single-other-man behaviour
    /// is exactly what it was.
    /// </summary>
    private static List<SortedDictionary<string, string>> RankPoolBindings(
        StoryletEntry entry,
        IReadOnlyList<StoryletRole> orderedRoles,
        List<SortedDictionary<string, string>> results,
        SelectionRequest request,
        IReadOnlyList<AgentRuntime> agents)
    {
        if (results.Count < 2)
        {
            return results;
        }

        var poolSlots = new List<string>(2);
        foreach (var role in orderedRoles)
        {
            if (DramaRoles.IsOtherMan(role.Name))
            {
                poolSlots.Add(role.Name);
            }
        }

        if (poolSlots.Count == 0)
        {
            return results;
        }

        var anchorLocation = AnchorLocation(results, agents);
        var wifeId = results[0].TryGetValue("wife", out var wife) ? wife : null;
        var scored = new List<(SortedDictionary<string, string> Bindings, List<(int Present, decimal Dyad)> Score)>(results.Count);
        foreach (var bindings in results)
        {
            var score = new List<(int Present, decimal Dyad)>(poolSlots.Count);
            foreach (var slot in poolSlots)
            {
                if (!bindings.TryGetValue(slot, out var agentId))
                {
                    score.Add((0, 0m));
                    continue;
                }

                var agent = FindAgent(agents, agentId);
                var present = anchorLocation is not null
                    && agent.LocationId is not null
                    && string.Equals(agent.LocationId, anchorLocation, StringComparison.Ordinal);
                score.Add((Convert.ToInt32(present), DyadStrength(request.State, agentId, wifeId)));
            }

            scored.Add((bindings, score));
        }

        scored.Sort((left, right) => ComparePoolScores(right.Score, left.Score));
        var best = scored[0].Score;
        var ranked = new List<SortedDictionary<string, string>>(scored.Count);
        foreach (var (bindings, score) in scored)
        {
            if (ComparePoolScores(score, best) != 0)
            {
                break;
            }

            ranked.Add(bindings);
        }

        return ranked;
    }

    /// <summary>The lexicographic comparison of two pool-slot score vectors (positive = left is preferable).</summary>
    private static int ComparePoolScores(
        IReadOnlyList<(int Present, decimal Dyad)> left,
        IReadOnlyList<(int Present, decimal Dyad)> right)
    {
        for (var index = 0; index < left.Count && index < right.Count; index++)
        {
            if (left[index].Present != right[index].Present)
            {
                return left[index].Present.CompareTo(right[index].Present);
            }

            if (left[index].Dyad != right[index].Dyad)
            {
                return left[index].Dyad.CompareTo(right[index].Dyad);
            }
        }

        return 0;
    }

    /// <summary>
    /// The place a pool man is preferred to be: the wife's when she is bound to the beat, else the husband's, else the
    /// first non-pool bound agent's. Null when the beat binds no anchor at all (then presence cannot be compared).
    /// </summary>
    private static string? AnchorLocation(
        IReadOnlyList<SortedDictionary<string, string>> results,
        IReadOnlyList<AgentRuntime> agents)
    {
        if (results.Count == 0)
        {
            return null;
        }

        var bindings = results[0];
        foreach (var role in new[] { DramaRoles.Wife, DramaRoles.Husband })
        {
            if (bindings.TryGetValue(role, out var agentId))
            {
                return FindAgent(agents, agentId).LocationId;
            }
        }

        foreach (var pair in bindings)
        {
            if (!DramaRoles.IsOtherMan(pair.Key))
            {
                return FindAgent(agents, pair.Value).LocationId;
            }
        }

        return null;
    }

    /// <summary>How strong her dyad with one man is: attraction + familiarity + trust, all seeded by genesis.</summary>
    private static decimal DyadStrength(ICelState state, string manId, string? wifeId)
    {
        if (wifeId is null || string.Equals(manId, wifeId, StringComparison.Ordinal))
        {
            return 0m;
        }

        var total = 0m;
        foreach (var dimension in new[] { "attraction", "familiarity", "trust" })
        {
            if (state.TryDyadDimension(manId, wifeId, dimension, out var value))
            {
                total += value;
            }
        }

        return total;
    }


    private static IReadOnlyList<string> EvaluateBoundaries(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        SelectionRequest request,
        List<string> failed)
    {
        var rules = new List<BoundaryRuleEntry>(request.BoundaryRules);
        rules.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

        var applied = new List<string>();
        foreach (var rule in rules)
        {
            if (!ScopeMatches(rule, bindings, agents, request.ScenarioId))
            {
                continue;
            }

            applied.Add(rule.Id);
            if (Blocks(rule, entry, bindings, request))
            {
                failed.Add($"boundary:{rule.Id}");
                return applied;
            }
        }

        return applied;
    }

    private static bool ScopeMatches(
        BoundaryRuleEntry rule,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        string scenarioId)
    {
        switch (rule.Payload.Scope)
        {
            case GlobalBoundaryScope:
                return true;

            case ScenarioBoundaryScope scenario:
                return string.Equals(scenario.Scenario, scenarioId, StringComparison.Ordinal);

            case CharacterBoundaryScope character:
                foreach (var pair in bindings)
                {
                    var agent = FindAgent(agents, pair.Value);
                    if (string.Equals(agent.AgentId, character.Character, StringComparison.Ordinal)
                        || (agent.CharacterDefinitionId is not null
                            && string.Equals(agent.CharacterDefinitionId, character.Character, StringComparison.Ordinal)))
                    {
                        return true;
                    }
                }

                return false;

            default:
                throw ConfigError(
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'scope': unknown scope '{rule.Payload.Scope.GetType().Name}'.");
        }
    }

    private static bool Blocks(
        BoundaryRuleEntry rule,
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        SelectionRequest request)
    {
        switch (rule.Payload.Kind)
        {
            case BoundaryKind.Tag:
            {
                var tags = rule.Payload.Tags;
                if (tags is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'tags': required for a Tag boundary.");
                }

                foreach (var tag in tags)
                {
                    if (entry.Payload.Tags.Contains(tag, StringComparer.Ordinal))
                    {
                        return true;
                    }
                }

                return false;
            }

            case BoundaryKind.Predicate:
            {
                var source = rule.Payload.Predicate;
                if (source is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'predicate': required for a Predicate boundary.");
                }

                var value = CelEvaluator.Evaluate(CelParser.Parse(source), request.State, AsBindings(bindings));
                if (value is bool blocked)
                {
                    return blocked;
                }

                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'predicate': expected Bool, got {value.GetType().Name}.");
            }

            case BoundaryKind.Lexicon:
            {
                var lexicon = rule.Payload.Lexicon;
                if (lexicon is null)
                {
                    throw ConfigError($"Kind='BoundaryRule', EntryId='{rule.Id}' field 'lexicon': required for a Lexicon boundary.");
                }

                foreach (var term in lexicon)
                {
                    if (ContractMentions(entry, term))
                    {
                        return true;
                    }
                }

                return false;
            }

            default:
                throw ConfigError(
                    $"Kind='BoundaryRule', EntryId='{rule.Id}' field 'kind': unknown kind '{rule.Payload.Kind}'.");
        }
    }

    private static bool ContractMentions(StoryletEntry entry, string term)
    {
        var contract = entry.Payload.Contract;
        if (Mentions(contract.MustInclude, term)
            || Mentions(contract.MustNot, term)
            || contract.StopCondition.Contains(term, StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var action in contract.CovertActions)
        {
            if (action.Description.Contains(term, StringComparison.Ordinal))
            {
                return true;
            }
        }

        foreach (var check in entry.Payload.Checks)
        {
            foreach (var outcome in check.Outcomes)
            {
                if (Mentions(outcome.Contract.MustInclude, term) || Mentions(outcome.Contract.MustNot, term))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Mentions(IReadOnlyList<string> clauses, string term)
    {
        foreach (var clause in clauses)
        {
            if (clause.Contains(term, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The between-scenes gap: when the previous beat closed a scene, the escalation family sits out exactly one beat.
    /// The rule is a fact about committed state and step indices, supplied by the caller; it is not a story-time or
    /// wall-clock cooldown (SCENE-FRAMING §0.1's "the clock never decides this"). Inside an open scene it never fires,
    /// which is what allows consecutive escalation beats.
    /// </summary>
    private static void EvaluateScene(StoryletEntry entry, SelectionRequest request, List<string> failed)
    {
        if (request.Scene is not { } scene || !IsEscalation(entry))
        {
            return;
        }

        if (!scene.IsOpen && scene.GapActive)
        {
            failed.Add(SceneGapFailure);
        }
    }

    private static bool IsEscalation(StoryletEntry entry)
        => entry.Payload.Tags.Contains(LadderTag, StringComparer.Ordinal)
            || entry.Payload.Tags.Contains(FinishTag, StringComparer.Ordinal);

    /// <summary>
    /// The families whose point is the interruption, the observation or the cover change: they keep full interest inside
    /// a scene, because a scene that cannot be interrupted or seen is not the design's scene. Everything else is the
    /// ordinary pool the cap damps.
    /// </summary>
    private static bool IsSceneInterruption(StoryletEntry entry)
    {
        var tags = entry.Payload.Tags;
        return tags.Contains("content:frame", StringComparer.Ordinal)
            || tags.Contains("content:watch", StringComparer.Ordinal)
            || tags.Contains("content:concealment", StringComparer.Ordinal)
            || tags.Contains("agenda:watchful", StringComparer.Ordinal)
            || tags.Contains("agenda:confront", StringComparer.Ordinal);
    }

    /// <summary>The ignition model's own entries: their eligibility is gated on the live slots, never by the scene loop.</summary>
    private static bool IsContentTheme(StoryletEntry entry)
        => entry.Payload.Tags.Contains("content:theme", StringComparer.Ordinal);

    /// <summary>
    /// THEMES-LIVE (2026-11-21): a beat that belongs to a LIVE theme family — the stage entries (<c>content:theme</c>) AND
    /// the family's focus acts (tagged <c>theme:&lt;family&gt;</c>, e.g. the exhibition display acts). These are the class
    /// designed to act inside a scene, so the scene loop must not exclude them; a family that is not live is ordinary.
    /// </summary>
    private static bool IsLiveThemeBeat(StoryletEntry entry, IReadOnlyList<LiveTheme>? live)
    {
        if (live is null || live.Count == 0)
        {
            return false;
        }

        var tags = entry.Payload.Tags;
        foreach (var tag in tags)
        {
            if (!tag.StartsWith(ThemeIgnition.ThemeTagPrefix, StringComparison.Ordinal)
                || tag.Length <= ThemeIgnition.ThemeTagPrefix.Length)
            {
                continue;
            }

            var family = tag[ThemeIgnition.ThemeTagPrefix.Length..];
            foreach (var theme in live)
            {
                if (string.Equals(theme.Theme, family, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// THEME-ARC (2026-11-21): the committed window fact per live theme. The theme's ACT is "active" when at least one of
    /// its acts was eligible and drawable this beat, "paused" when none was (a precondition or class gate). The window
    /// fact also records the reservation: <c>reservation: 'honoured'</c> on the beat the drawn storylet is that theme's
    /// act, which is the committed record that frees the reservation and dates the theme's last act.
    /// </summary>
    private static IReadOnlyList<string> ThemeWindowEffects(
        IReadOnlyList<Evaluation> evaluations,
        IReadOnlyList<LiveTheme> live,
        StoryletEntry chosen,
        int stepIndex,
        bool themeModelActive)
    {
        if (!themeModelActive || live.Count == 0)
        {
            return [];
        }

        var chosenFamilies = ThemeArc.FamiliesOf(chosen.Payload);
        var effects = new List<string>(live.Count);
        foreach (var theme in live)
        {
            if (string.Equals(theme.Stage, "after", StringComparison.Ordinal))
            {
                continue;
            }

            var active = false;
            foreach (var evaluation in evaluations)
            {
                if (!evaluation.Report.Eligible
                    || evaluation.Report.Salience <= 0m
                    || !ThemeArc.IsAct(evaluation.Storylet.Payload)
                    || !ThemeArc.FamiliesOf(evaluation.Storylet.Payload).Contains(theme.Theme, StringComparer.Ordinal))
                {
                    continue;
                }

                active = true;
                break;
            }

            var honoured = chosenFamilies.Contains(theme.Theme, StringComparer.Ordinal) && ThemeArc.IsAct(chosen.Payload);
            effects.Add(
                $"fact('{ThemeIgnition.WindowFactType}', {{theme: '{theme.Theme}', window: '"
                + (active ? ThemeIgnition.WindowActive : ThemeIgnition.WindowPaused)
                + $"', {ThemeIgnition.ReservationArg}: '"
                + (honoured ? ThemeIgnition.ReservationHonoured : "none")
                + $"', step: {stepIndex}}}, channel: 'Private')");
        }

        return effects;
    }

    private static void EvaluateHardLimits(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        IReadOnlyList<AgentRuntime> agents,
        List<string> failed)
    {
        foreach (var pair in bindings)
        {
            var agent = FindAgent(agents, pair.Value);
            foreach (var limit in agent.Limits)
            {
                if (limit.Hard && entry.Payload.Tags.Contains(limit.Tag, StringComparer.Ordinal))
                {
                    failed.Add($"hard-limit:{limit.Tag}");
                }
            }
        }
    }

    private static void EvaluateCooldowns(
        StoryletEntry entry,
        SortedDictionary<string, string> bindings,
        string? initiatorRole,
        SelectionRequest request,
        List<string> failed)
    {
        var cooldown = entry.Payload.Cooldown;
        if (cooldown is null)
        {
            throw ConfigError($"Kind='Storylet', EntryId='{entry.Id}' field 'cooldown': required.");
        }

        string? initiatorAgentId = null;
        if (initiatorRole is not null && bindings.TryGetValue(initiatorRole, out var bound))
        {
            initiatorAgentId = bound;
        }

        foreach (var key in CooldownKeys.For(cooldown, entry.Id, initiatorAgentId))
        {
            if (!request.Cooldowns.TryGetValue(key, out var active))
            {
                continue;
            }

            if (active.UntilMinute is not null && request.State.ClockMinute < active.UntilMinute.Value)
            {
                failed.Add($"cooldown:{key}");
                return;
            }

            if (active.UntilStep is not null && request.StepIndex < active.UntilStep.Value)
            {
                failed.Add($"cooldown:{key}");
                return;
            }
        }
    }

    private static decimal TendencyBias(StoryletEntry entry, SelectionRequest request)
    {
        var influence = request.Settings.TendencyInfluence < request.TendencyInfluenceCap
            ? request.Settings.TendencyInfluence
            : request.TendencyInfluenceCap;

        if (influence < 0m || influence > 1m)
        {
            throw ConfigError($"session tendency influence {influence} is outside 0..1.");
        }

        var bundles = new SortedDictionary<string, TendencyBundleEntry>(StringComparer.Ordinal);
        foreach (var bundle in request.Tendencies)
        {
            if (!bundles.TryAdd(bundle.Id, bundle))
            {
                throw ConfigError($"Kind='TendencyBundle', EntryId='{bundle.Id}': duplicate entry.");
            }
        }

        var raw = 0m;
        foreach (var setting in request.Settings.Tendencies)
        {
            if (!bundles.TryGetValue(setting.TendencyId, out var bundle))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='TendencyBundle', EntryId='{setting.TendencyId}': no resolved tendency bundle.");
            }

            var weight = 0m;
            foreach (var tagWeight in bundle.Payload.TagWeights)
            {
                if (entry.Payload.Tags.Contains(tagWeight.Tag, StringComparer.Ordinal))
                {
                    weight += tagWeight.Weight;
                }
            }

            raw += setting.Weight * weight;
        }

        if (raw > influence)
        {
            raw = influence;
        }

        if (raw < -influence)
        {
            raw = -influence;
        }

        return 1m + raw;
    }

    private static RngDraw NextDraw(string stream, long index, ulong sessionSeed, string purpose)
    {
        if (index < 0)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"stream '{stream}': negative draw index {index}.");
        }

        var streamSeed = RandomStreams.StreamSeed(sessionSeed, stream);
        var value = RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index));
        return new RngDraw(stream, index, value, purpose);
    }

    private static SortedDictionary<string, object> AsBindings(IReadOnlyDictionary<string, string> bindings)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            values[pair.Key] = pair.Value;
        }

        return values;
    }

    private static AgentRuntime FindAgent(IReadOnlyList<AgentRuntime> agents, string agentId)
    {
        foreach (var agent in agents)
        {
            if (string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            {
                return agent;
            }
        }

        throw new DramaConfigurationException("DRAMA-CFG-002", $"agent '{agentId}' is not in the cast.");
    }

    private static int CompareRoles(StoryletRole left, StoryletRole right)
    {
        var order = left.Order.CompareTo(right.Order);
        return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
    }

    private static int CompareInitiatorCandidates((AgentRuntime Agent, decimal Strength) left, (AgentRuntime Agent, decimal Strength) right)
    {
        var strength = right.Strength.CompareTo(left.Strength);
        return strength != 0 ? strength : string.CompareOrdinal(left.Agent.AgentId, right.Agent.AgentId);
    }

    private static string Describe(IReadOnlyList<EligibilityCandidate> candidates)
    {
        var parts = new List<string>(candidates.Count);
        foreach (var candidate in candidates)
        {
            parts.Add($"'{candidate.StoryletId}' failed [{string.Join(", ", candidate.Failed)}]");
        }

        if (parts.Count == 0)
        {
            return "no eligible storylet: no candidate storylets were supplied.";
        }

        return "no eligible storylet: " + string.Join("; ", parts);
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
    /// <summary>
    /// D-122 change 5 (2026-11-28): the ladder is MONOTONIC inside a scene. The highest <c>intimacy-step</c> recorded in this
    /// scene is the anchor; a ladder act is eligible only at <c>anchor + 1</c>. A <c>finish</c> closes the ladder: no act or finish
    /// may follow it in the same scene. Null means the candidate is not on the ladder at all, or it is the next rung.
    /// </summary>
    /// <summary>
    /// D-122 change 5: reads this scene's recorded rungs and hands the decision to <see cref="LadderPolicy"/> (which is unit-tested
    /// on its own, so the monotonic rule cannot drift from the selector).
    /// </summary>
    /// <summary>
    /// D-158 (2026-12-01, operator ruling (c)): the rule for a beat that would OPEN the next scene.
    /// <para>
    /// (a) REFRACTORY: inside the window after HIS finish (the same recovery-derived clamp the finish renderer carries) no
    /// escalation beat may start a new encounter; the night plays an aftermath or an ordinary beat instead.
    /// </para>
    /// <para>
    /// (b) FLOOR: when the pair's last scene closed as <c>declared</c> while they stay together (her refusal, a beat's own
    /// stop point — not a separation), the new encounter may start at or above the deepest code that scene reached. Without
    /// it a scene could reopen at foreplay after sex (session b08d5e8d: 2a then 1a).
    /// </para>
    /// </summary>
    private static string? OpeningGate(Storylet storylet, SelectionRequest request, bool isFinish)
    {
        var scene = request.Scene;
        if (scene is null)
        {
            return null;
        }

        if (scene.BeatsSinceHisFinish is { } beats
            && scene.FinishedOtherId is { } otherId
            && scene.PairTogether)
        {
            var recovery = request.State.AgentDimension(otherId, "sex.recovery");
            var window = FinishRefractory.BeatsOf(recovery);
            if (beats < window)
            {
                return $"ladder:aftermath ({beats:0.#} beat(s) since his finish, refractory {window:0.#})";
            }
        }

        if (scene is { PairTogether: true, LastCloseReason: "declared" })
        {
            return LadderPolicy.DenyOpening(IntimacyCode(storylet), scene.LastClosedAnchorCode, isFinish);
        }

        return null;
    }

    private static string? LadderGate(StoryletEntry entry, SelectionRequest request)
    {
        var storylet = entry.Payload;
        var isFinish = storylet.Tags.Contains("finish", StringComparer.Ordinal);
        // THE LADDER GATES ANY BEAT THAT WRITES A RUNG (2026-11-29, operator: "fling.first-time is not a sex act it is a
        // story fact"). Before this only the `ladder` tag was gated, so any other storylet whose effects wrote an
        // `intimacy-step` bypassed the monotonic rule — session b0655892 got `2b` twice in one scene, first from
        // `act.undress` and then from `fling.first-time`.
        var isLadder = storylet.Tags.Contains("ladder", StringComparer.Ordinal);
        if (!isLadder)
        {
            foreach (var effect in storylet.Effects)
            {
                if (effect.Contains("intimacy-step", StringComparison.Ordinal))
                {
                    isLadder = true;
                    break;
                }
            }
        }
        if (!isFinish && !isLadder)
        {
            return null;
        }

        // The rule is about a SCENE THAT IS OPEN: a fixture with no scene, or a context that is not open, has no encounter to be
        // monotonic inside, so the monotonic gate does not apply. D-158 (2026-12-01) adds the OPENING rule: a beat that would
        // start the next scene is checked against the encounter it just left (his refractory, and the code floor across a
        // declared close while the pair stay together).
        if (request.Scene is not { IsOpen: true })
        {
            return OpeningGate(storylet, request, isFinish);
        }

        var facts = request.State.AllFacts();
        var sceneNumber = facts.Count(fact => string.Equals(fact.FactTypeId, "scene-open", StringComparison.Ordinal));

        // THE FINISH IS HIS ORGASM (2026-11-29, operator: "the finish is supposed to be the male orgasm and where he
        // cums"). The fact's `a` is the one who came — his finishes write `{a: other, b: wife, place: 'On Tits'}`, hers
        // write `{a: wife, b: other, type: 'clitoral'}` — so only a finish that names the man closes the ladder. Her peak
        // is a beat inside the encounter, not its end; before this, her `.her` finish closed the scene and the man's orgasm
        // became unreachable in it.
        var wifeId = WifeIdOf(request);
        var sceneFinished = facts.Any(fact =>
            string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)
            && SceneOf(fact) is { } scope
            && scope == sceneNumber
            && IsHisFinishFact(fact, wifeId));

        var recorded = new List<string>();
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal))
            {
                continue;
            }

            if (SceneOf(fact) is { } factScene && factScene != sceneNumber)
            {
                continue;
            }

            if (fact.Args.TryGetValue("code", out var value) && value is string text)
            {
                recorded.Add(text);
            }
        }

        // D-139: the adjacency is the next IMPLEMENTED code. The 32-code order has holes (2c, 4a, 4b, 4d carry no act), so a
        // strict next-code rule dead-ends in the first hole. The implemented set is the codes the candidate universe carries.
        var implemented = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in request.Candidates)
        {
            if (ActRungs.CodeOf(candidate.Payload) is { } candidateCode)
            {
                implemented.Add(candidateCode);
            }
        }

        return LadderPolicy.Deny(IntimacyCode(storylet), recorded, sceneFinished, isFinish);
    }


    private static int? SceneOf(Fact fact)
        => fact.Args.TryGetValue("scene", out var value)
            && decimal.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out var scene)
                ? (int)scene
                : null;

    /// <summary>
    /// The act's own intimacy-step code (2e), or null when it writes none. Delegates to <see cref="ActRungs.CodeOf"/> so the
    /// gate and the ceiling cannot disagree: this method used to carry a second copy of the extraction whose regex captured
    /// only the digit, so every act reached LadderPolicy as "1" and was denied with "anchor 1c, expected 1d".
    /// </summary>
    private static string? IntimacyCode(Storylet storylet) => ActRungs.CodeOf(storylet);
}
