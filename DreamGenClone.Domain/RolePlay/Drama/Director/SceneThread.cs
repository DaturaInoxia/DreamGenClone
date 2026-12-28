using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// COHESION STAGE 1 (2026-11-22): the scene's current THREAD — what this scene is about right now — derived
/// deterministically from committed facts, never from a model and never from a step counter.
/// <para>
/// <b>Why it exists.</b> The measured default night (session <c>fab77aa8</c>, beats 16-21) ran
/// <c>humiliate.thank-him · wife.keep-distance · humiliate.make-him-wait · frame.camera.plant · wife.couple-time ·
/// humiliate.compare</c>. Every beat was internally coherent and every one of them was about something else: selection
/// was memoryless, so the only continuity between beats was a storylet precondition over facts. A thread is that missing
/// memory: one kind per scene at a time, committed as facts (<c>thread-start</c> / <c>thread-continue</c> /
/// <c>thread-resolve</c>), read back by selection, and priced there.
/// </para>
/// <para>
/// <b>Facts, not a counter.</b> The thread is journaled as ordinary facts with the scene stamp the boundary writes, so
/// replay reproduces it from the fact list alone. Nothing stores a mutable "current thread" field.
/// </para>
/// </summary>
public sealed record LiveSceneThread(
    string Kind,
    int Scene,
    string A,
    string B,
    string? C,
    int StartedAtStep,
    int BeatsInThread);

/// <summary>
/// The thread state selection reads at one step: the live thread (or none), why the last one ended when it did, and the
/// cap the caller's read applied. <see cref="None"/> is the no-op state — a fixture or preview that does not assemble one
/// sees exactly the pre-thread selector.
/// </summary>
public sealed record SceneThreadState(LiveSceneThread? Live, string? EndReason)
{
    /// <summary>No thread information: the thread pass is a no-op.</summary>
    public static readonly SceneThreadState None = new(null, null);

    /// <summary>The reason a thread ended because it reached <see cref="SceneThread.MaxBeats"/>.</summary>
    public const string CapReason = "cap";

    /// <summary>The reason a thread ended because its scene closed.</summary>
    public const string SceneReason = "scene";

    /// <summary>The reason a thread ended because a beat resolved it.</summary>
    public const string BeatReason = "beat";

    public bool IsLive => Live is not null;

    public static SceneThreadState WithLive(LiveSceneThread thread) => new(thread, null);

    /// <summary>The thread facts a CHANGE writes, for one beat's bindings.</summary>
    public static IReadOnlyList<string> EffectsOf(ThreadChange change, string a, string b, string? c)
    {
        ArgumentNullException.ThrowIfNull(change);
        var effects = new List<string>(2);
        if (change.ResolveKind is { } resolved)
        {
            effects.Add(Fact(SceneThread.ResolveFactType, resolved, a, b, c, "," + $" reason: '{SceneThreadState.BeatReason}'"));
        }

        effects.Add(Fact(SceneThread.StartFactType, change.StartKind, a, b, c, string.Empty));
        return effects;
    }

    /// <summary>The <c>thread-continue</c> fact a continuing beat writes.</summary>
    public static IReadOnlyList<string> ContinueEffects(string kind, string a, string b, string? c)
        => [Fact(SceneThread.ContinueFactType, kind, a, b, c, string.Empty)];

    private static string Fact(string factType, string kind, string a, string b, string? c, string extra)
    {
        var args = $"{{a: '{a}', b: '{b}'"
            + (c is null ? string.Empty : $", c: '{c}'")
            + $", kind: '{kind}', scene: world.scene.number{extra}}}";
        return $"fact('{factType}', {args}, channel: 'Private')";
    }
}

/// <summary>
/// The thread change one beat makes: start a thread of <see cref="StartKind"/>, and (when it interrupts a different live
/// thread) first resolve <see cref="ResolveKind"/>. A continuing beat writes a <c>thread-continue</c> instead and has no
/// instance of this type (<see cref="SceneThread.PlanChange"/> returns null for the continue case, which the caller writes
/// with <see cref="SceneThreadState.ContinueEffects"/>).
/// </summary>
public sealed record ThreadChange(string StartKind, string? ResolveKind);

/// <summary>
/// COHESION STAGE 2 (2026-11-22): the ONE mapping table, the relations a kind declares, the minimum life a thread must
/// serve, the reader of committed thread facts, and the planner that turns (live thread, chosen storylet, bindings) into
/// the facts to commit.
/// </summary>
/// <remarks>
/// <para>
/// <b>The mapping (kind ← tags / id, first match wins).</b>
/// <list type="bullet">
/// <item><c>escalation</c> — <c>ladder</c>, <c>finish</c> (one thread: the step being considered and the end it reaches
/// are the same story), <c>agenda:keep-distance</c>, <c>agenda:pursue</c>, <c>agenda:opportunity</c>,
/// <c>agenda:claim</c>, <c>agenda:brag</c>, <c>agenda:more-time</c>.</item>
/// <item><c>humiliation</c> — <c>content:humiliate</c>.</item>
/// <item><c>conceal</c> — <c>content:concealment</c>, <c>agenda:conceal</c> (wife.conceal), <c>cover.pair.*</c>,
/// <c>frame.cover.*</c>, <c>frame.near.miss</c>.</item>
/// <item><c>watch</c> — the husband's live voyeur path: <c>content:watch</c> and an
/// <c>agenda:watchful</c> beat that is not a concealment/humiliation/facilitation act (husband.watchful). D-565: the
/// camera beats carry <c>content:camera</c> and are excluded by <c>IsCameraBeat</c> before this table, so a camera is
/// never the watch thread. A scene-frame event (a phone, the noise, the last guest) is world texture, not the watch;
/// it has no thread.</item>
/// <item><c>conflict</c> — <c>agenda:confront</c> (husband.confront, watch.confront).</item>
/// <item><c>facilitate</c> — <c>content:facilitate</c>.</item>
/// <item><c>exposure</c> — <c>content:display</c>.</item>
/// <item><c>social</c> — <c>agenda:couple-time</c>, <c>agenda:socialize</c>.</item>
/// </list>
/// A beat with no kind is either a WORLD beat (<c>content:world</c>, <c>content:ambient</c>, <c>content:closing</c>,
/// <c>content:theme</c>, or a world initiator), which is capped but never excluded, or an ordinary unthreaded beat, which
/// a live thread excludes.
/// </para>
/// <para>
/// <b>Why the kinds are coarser than the first version.</b> Stage 1 split the escalation into <c>pressure</c> and
/// <c>intimacy</c> and let a LANDED crossing refine a rung from one to the other. Measured effect on the operator's
/// default night (seed 7, 25 beats, pack 1.6.3): the journal shows a <c>thread-resolve</c> plus a <c>thread-start</c> on
/// nearly every beat — pressure, the next rung lands, intimacy, the next rung is pressure again — so the thread never
/// survived two beats and "cohesion" was a rename on every beat. A ladder rung and a finish are the same thread by
/// construction (one is the step, the other is the end of it), so they are one kind and a landed rung CONTINUES.
/// </para>
/// <para>
/// <b>The relations a kind declares.</b> Every kind CONTINUES itself. <c>escalation</c> RESOLVES <c>social</c> (the
/// affair's approach ends the couple's social thread rather than being locked out by it); <c>conflict</c> RESOLVES
/// <c>conceal</c> (a confrontation ends the hiding). Those are the only cross-kind resolves the pack's beats actually
/// stage; the table is the declaration, not an inference from prose. Nothing RESOLVES <c>escalation</c>: the escalation
/// thread ends by its own cap or by its scene closing, never by an interruption, which is what keeps the spine from being
/// cut by a party beat every second step.
/// </para>
/// </remarks>
public static class SceneThread
{
    // ── fact types ─────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A thread of <c>kind</c> starts.</summary>
    public const string StartFactType = "thread-start";

    /// <summary>A beat of the live thread's kind plays; the thread survives.</summary>
    public const string ContinueFactType = "thread-continue";

    /// <summary>The live thread ends (a beat resolved it, or the scene closed).</summary>
    public const string ResolveFactType = "thread-resolve";

    /// <summary>The watcher has returned to his believed place (conceal.watcher.return); the watch is over.</summary>
    public const string WatcherReturnedFactType = "watcher-returned";

    /// <summary>D-565: the marker that makes a beat a camera OBJECT action, never a watch-thread beat.</summary>
    public const string CameraTag = "content:camera";

    /// <summary>
    /// How many beats a thread may run before it expires and the next beat starts a new one. Measured against the live
    /// session: the humiliation sequence ran four beats (thank-him, compare, make-him-wait, tell-him) and the party's
    /// other sequences were two or three; five let a thread outlive the moment it was about, and three cut the four-beat
    /// humiliation ladder. Four is the cap.
    /// </summary>
    public const int MaxBeats = 4;

    /// <summary>
    /// COHESION STAGE 2: the MINIMUM life a thread must serve before a beat may resolve it — <b>2 committed beats</b>
    /// (the beat that started it and the one after it, so the earliest resolving beat is the thread's third). Stage 1
    /// had no floor, and the measured default night resolved and restarted a thread on nearly every beat; a thread that
    /// can be ended by the very next beat is a label, not a thread. The floor is what makes "a beat of the same kind
    /// always CONTINUES" more than advice: for two beats nothing can interrupt except the cap or the scene closing.
    /// </summary>
    public const int MinBeats = 2;

    // ── the bias numbers ─────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// A beat of the live thread's kind keeps <b>3×</b> its authored interest. This is a multiplier on the existing
    /// interest term (one of the five salience terms), exactly like the scene cap — not a sixth term.
    /// </summary>
    public const decimal ContinueInterestMultiplier = 3m;

    /// <summary>
    /// A beat that RESOLVES the live thread keeps <b>2×</b> its interest: it can win the beat that ends the thread, but it
    /// is not the thread's own continuation.
    /// </summary>
    public const decimal ResolveInterestMultiplier = 2m;

    /// <summary>
    /// A WORLD beat (a kindless world/ambient/closing beat) keeps <b>0.35×</b> its interest while a thread is live: the
    /// world may still interrupt the scene (a guest arrives, the party thins out) but it does not outdraw the thread.
    /// </summary>
    public const decimal WorldInterestCap = 0.35m;

    /// <summary>
    /// D-466 (2026-12-19): in the post-encounter window the regular life is the subject, not a thread's interruption.
    /// The live conceal/return thread must not starve the world/timetable beats (the 0.35x cap is lifted to 1x) while
    /// the wife is returning, composing and taking in that she got away with it.
    /// </summary>
    public const decimal PostEncounterWorldCap = 1m;

    /// <summary>
    /// The failure an ordinary unthreaded beat carries while a thread is live. Named, journaled, and never applied to a
    /// beat that resolves or continues the thread, to a world beat, or to a live theme's beat.
    /// </summary>
    public const string MismatchFailurePrefix = "thread:";

    // ── kinds ────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The escalation thread: the ladder's rungs, the finish family, and the affair's approach beats, as ONE story.
    /// A rung is a step toward the end and a finish is the end, so they cannot be two kinds without the thread resolving
    /// and restarting every time the ladder alternates "step / end / step" — the measured stage-1 churn.
    /// </summary>
    public const string Escalation = "escalation";

    public const string Humiliation = "humiliation";
    public const string Conceal = "conceal";
    public const string Watch = "watch";
    public const string Conflict = "conflict";
    public const string Facilitate = "facilitate";
    public const string Exposure = "exposure";
    public const string Social = "social";

    /// <summary>Every kind the mapping table can produce, in the order it is reported.</summary>
    public static readonly IReadOnlyList<string> Kinds =
    [
        Escalation, Humiliation, Conceal, Watch, Conflict, Facilitate, Exposure, Social,
    ];

    private static readonly IReadOnlyList<(string Kind, string Tag, string Note)> TagRules =
    [
        (Humiliation, "content:humiliate", "the humiliation family"),
        (Facilitate, "content:facilitate", "the husband's facilitating acts"),
        (Exposure, "content:display", "the exhibition focus acts"),
        // THE ENCOUNTER'S OWN RELOCATION IS THE ESCALATION CONTINUING ELSEWHERE (D-284, 2026-12-09): the slip-away / the
        // private-room commitment move the pair out of a place that cannot hold the next act. They are not a competing
        // Conceal thread: mapping them to Escalation BEFORE the conceal tag rule keeps them legal under a live escalation
        // thread (ApplyThread continues a same-kind beat) and makes the commit record a `thread-continue escalation`, so
        // the ladder resumes in the new place instead of the scene cycling the acts the old place admits.
        (Escalation, "content:relocation", "the encounter's own relocation (the slip / the private room)"),
        // D-443 (2026-12-18): pre-encounter flirts are the approach, not the wife's social thread. Mapping the group
        // before agenda:attention-seeking matters: the wife beats carry that attention tag for own-pleasure alignment,
        // and the first tag match wins. A live escalation thread was classifying them Social and excluding them before
        // the manager saw them.
        (Escalation, "content:flirt", "the pre-encounter flirt/approach group"),
        (Conceal, "content:concealment", "the cover/concealment family"),
        (Conceal, "agenda:conceal", "wife.conceal, the frame near miss and the brief-disappearance acts"),
        (Watch, "content:watch", "the four watch responses"),
        (Watch, "agenda:watchful", "husband.watchful and the public-discovery acts (camera beats are excluded by IsCameraBeat)"),
        (Conflict, "agenda:confront", "husband.confront / watch.confront"),
        (Social, "agenda:attention-seeking", "the wife-reawakening focus acts (being looked at is the social thread)"),
        (Social, "agenda:couple-time", "the couple beats"),
        (Social, "agenda:socialize", "the social beats"),
        // D-466 (2026-12-19): the post-encounter realization is a SOCIAL beat - the night's ordinary surface closing
        // around what happened - so it can resolve the conceal thread without being a confession or a confrontation.
        (Social, "content:realization", "the wife's post-encounter realization"),
        // AWAKENING COMPLETE (2026-11-23): the wife-reawakening acts (she initiates, asks, offers, takes a stranger and
        // directs him) are steps of the same escalation the ladder and the finishes are. Every existing entry that carries
        // this tag (the ladder rungs and the finish family) also carries `ladder` / `finish`, which map to the same kind,
        // so this row is inert for them and gives the new acts their kind.
        (Escalation, "agenda:intimacy", "the awakening acts (and the ladder/finish beats, which carry this tag too)"),
        (Escalation, "agenda:keep-distance", "the temptation"),
        (Escalation, "agenda:pursue", "the other man's approach"),
        (Escalation, "agenda:opportunity", "the other man crossing the house"),
        (Escalation, "agenda:claim", "the other man pressing his claim"),
        (Escalation, "agenda:brag", "the other man saying too much to her"),
        (Escalation, "agenda:more-time", "the other man asking for more"),
        (Escalation, "ladder", "the escalation ladder"),
        (Escalation, "finish", "the finish family (the end of the same thread)"),
    ];

    /// <summary>The kinds each kind RESOLVES when a beat of that kind interrupts a live thread. One table, one answer.</summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> ResolvesTable =
        new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            // D-188 (2026-12-04, operator): an exposure thread is the one thread the OTHER people in the room can end.
            // A pursuit answers her display (the pursuit is Escalation — om.pursue/opportunity/claim already map there,
            // the D-183 "kindless" claim was wrong), a confrontation interrupts it, and the husband seeing it (watch)
            // takes the scene over. Before this, an exposure thread could only be continued or capped.
            [Conflict] = [Conceal, Exposure],
            [Watch] = [Exposure],
            // The affair's approach (the temptation and the other man's pursuit) ENDS the couple's social thread: a
            // pursuit is the opposite of couple time, so it earns the interruption rather than being locked out by it.
            // D-188 adds exposure: her display is the offer, his pursuit is the acceptance.
            [Escalation] = [Social, Exposure],
            // D-466 (2026-12-19): the post-encounter realization is the SOCIAL beat that ends the conceal thread -
            // she takes in that the surface held, and the next approach may begin. It is not a confrontation. The
            // existing D-188 exposure/social direction stays untouched: a display does not interrupt a social thread;
            // the next approach's direct/invitation (Escalation) resolves the Social thread, and the display re-enters
            // as the offer once the regular-life thread is over (or under a live exhibitionism theme).
            [Social] = [Conceal],
        };

    /// <summary>The kind a storylet's TAGS declare. Null for a world beat.</summary>
    public static string? KindOf(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        // D-565: a camera action is a standing OBJECT action, not a scene thread. It never starts, continues or resolves
        // the watch thread (or any other); the camera's own device/footage facts carry its continuity.
        if (IsCameraBeat(storylet))
        {
            return null;
        }

        var tags = storylet.Tags;
        foreach (var (kind, tag, _) in TagRules)
        {
            if (tags.Contains(tag, StringComparer.Ordinal))
            {
                return kind;
            }
        }

        return null;
    }

    /// <summary>The kind an entry's tags declare, with the id-specific frame rules the tag table cannot separate.</summary>
    public static string? KindOf(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return KindOf(entry.Payload, entry.Id);
    }

    /// <summary>The kind a storylet declares, with the id-specific frame rules the tag table cannot separate.</summary>
    public static string? KindOf(Storylet storylet, string entryId)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        // D-593 (2026-12-27, session 96fee7d5 beats 14-15): cover.pair.take is the facade encounter's route opener
        // (D-588/D-590), parallel to brief.slip-away (content:relocation -> Escalation, D-284). Mapping it to Conceal
        // started a live conceal thread on the opening beat, which then excluded every eligible ladder act on beat N+1
        // with `thread:conceal` and left cover.pair.slip as the sole agent proposal (killing the encounter with 0 acts).
        if (string.Equals(entryId, StoryletSelector.CoverStarterId, StringComparison.Ordinal))
        {
            return Escalation;
        }

        if (string.Equals(entryId, "frame.near.miss", StringComparison.Ordinal)
            || entryId.StartsWith("frame.cover.", StringComparison.Ordinal)
            || entryId.StartsWith("cover.pair.", StringComparison.Ordinal))
        {
            return Conceal;
        }

        // D-565: the camera family used to be mapped to Watch. It is not the live watcher path: planting a camera writes
        // a device, the engine captures footage later, and the separate view beat reads it. Camera actions never open a
        // watch thread (IsCameraBeat also guards the tag-only overload).
        if (entryId.StartsWith("frame.camera.", StringComparison.Ordinal)
            || IsCameraBeat(storylet))
        {
            return null;
        }

        // 2026-12-08 (operator): the watcher's own response beats are the husband's VOYEUR path, not the cover family.
        // `conceal.watcher.take`/`follow` carry the concealment tags because they hide him, but their subject is the
        // watch; mapping them to Conceal made a live watcher thread exclude the ladder (session 1d0db7c5: the
        // bare-skin act was state-eligible and failed `thread:conceal`). The id rule puts them in the watch lane, where
        // the D-241 watch exemption lets the encounter continue underneath.
        if (entryId.StartsWith("conceal.watcher.", StringComparison.Ordinal))
        {
            return Watch;
        }

        return KindOf(storylet);
    }

    /// <summary>
    /// The husband's own watcher lane: the concealed watcher's take/follow and the four watch responses. D-241: the watch
    /// is concurrent with the pair's encounter, in BOTH directions — a live watch never excludes the ladder, and the
    /// pair's live escalation/conflict never excludes the watcher's own move or response. D-563 (2026-12-25): the watch
    /// also no longer excludes the pair's own lead-up (their approach/display/invitation/direct beats) — the second
    /// encounter gets the same lead-up as the first; only the watcher's lane and multi-other/group beats stay out.
    /// </summary>
    public static bool IsWatcherLane(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal)
            || entry.Id.StartsWith("watch.", StringComparison.Ordinal);
    }

    /// <summary>
    /// D-565: a camera beat is a standing object action. It is deliberately not a watcher lane and not a scene thread:
    /// the device and its footage carry the continuity, and the camera does not start/continue/resolve a thread.
    /// </summary>
    public static bool IsCameraBeat(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        return storylet.Tags.Contains(CameraTag, StringComparer.Ordinal);
    }

    /// <summary>The entry-level camera marker: the family id or the tag, so the old id-only fixtures are still cameras.</summary>
    public static bool IsCameraBeat(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Id.StartsWith("frame.camera.", StringComparison.Ordinal) || IsCameraBeat(entry.Payload);
    }

    /// <summary>The generic household watch beat. It is a Watch-kind beat but not the concealed watcher's own lane.</summary>
    public const string HusbandWatchfulId = "husband.watchful";

    /// <summary>
    /// D-463 (2026-12-18, session 707bef99 steps 5-6): after the concealed watcher's trail, the pair's act is the next beat
    /// (D-316). The generic household watch is excluded while the watcher is already concealed and a pair act is eligible;
    /// it remains available for its pre-trail and other uses.
    /// </summary>
    public const string WatchYieldsToActFailure = "watch:yields-to-act";

    /// <summary>True for the generic household watch beat (<c>husband.watchful</c>).</summary>
    public static bool IsHusbandWatchful(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return string.Equals(entry.Id, HusbandWatchfulId, StringComparison.Ordinal);
    }

    /// <summary>
    /// The kind the COMMITTED beat has. Stage 2 has no refinement left to make: a ladder rung — landed or refused — and a
    /// finish are both <see cref="Escalation"/>, so the overload that reads the resolved checks returns the tag kind.
    /// It is kept because the commit path passes the plan's checks and because a future refinement must have one place to
    /// live; the checks are deliberately not read.
    /// </summary>
    public static string? KindOf(
        Storylet storylet,
        string entryId,
        IReadOnlyList<ResolvedCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(checks);
        return KindOf(storylet, entryId);
    }

    /// <summary>
    /// True when one of the storylet's crossing checks resolved to its first (landing) outcome. No longer used by the
    /// thread mapping (a rung is escalation either way); kept for the contract builder and its tests, which read the same
    /// fact for the beat's own clauses.
    /// </summary>
    public static bool LadderCrossingLanded(Storylet storylet, IReadOnlyList<ResolvedCheck> checks)
    {
        foreach (var check in checks)
        {
            if (check.Class != OutcomeClass.Crossing)
            {
                continue;
            }

            foreach (var declared in storylet.Checks)
            {
                if (!string.Equals(declared.Id, check.CheckId, StringComparison.Ordinal)
                    || declared.Outcomes.Count == 0)
                {
                    continue;
                }

                if (string.Equals(declared.Outcomes[0].Id, check.OutcomeId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>True for a beat the world runs rather than a character in the scene: capped, never thread-excluded.</summary>
    public static bool IsWorldBeat(Storylet storylet)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        if (storylet.Initiator?.World == true)
        {
            return true;
        }

        var tags = storylet.Tags;
        return tags.Contains("content:world", StringComparer.Ordinal)
            || tags.Contains("content:ambient", StringComparer.Ordinal)
            || tags.Contains("content:closing", StringComparer.Ordinal)
            || tags.Contains("content:theme", StringComparer.Ordinal);
    }

    /// <summary>The kinds a beat of <paramref name="kind"/> resolves when it interrupts a live thread.</summary>
    public static IReadOnlyList<string> Resolves(string kind)
        => ResolvesTable.TryGetValue(kind, out var resolves) ? resolves : [];

    /// <summary>True when a beat of <paramref name="kind"/> may interrupt a live thread of <paramref name="liveKind"/>.</summary>
    public static bool CanInterrupt(string kind, string liveKind)
        => string.Equals(kind, liveKind, StringComparison.Ordinal)
            || Resolves(kind).Contains(liveKind, StringComparer.Ordinal);

    // ── the reader ──────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Reads the live thread at <paramref name="stepIndex"/> (the step being planned) from committed facts only. A
    /// thread ends when a later fact resolves it, when its scene closes, or when it has run
    /// <see cref="MaxBeats"/> committed beats; the last two are reported through <see cref="SceneThreadState.EndReason"/>.
    /// <see cref="LiveSceneThread.BeatsInThread"/> is the thread's LIFE in committed beats at <paramref name="stepIndex"/>
    /// — the starting beat counts as one, and the step being planned does not count yet — so the value the reader returns
    /// is what <see cref="CanResolve"/> tests against <see cref="MinBeats"/>.
    /// </summary>
    public static SceneThreadState Read(IReadOnlyList<Fact> facts, int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(facts);

        LiveSceneThread? live = null;
        string? endReason = null;
        // D-477 (session c3bc9d81 step 15, 2026-12-19): conceal.watcher.return writes watcher-returned and the same
        // step's beat starts a fresh `watch` thread (its own agenda:watchful tag). The D-469 reader ended the OLD watch
        // on the return fact, then the new start re-opened it, so the D-466 compose was skipped for thread:watch. The
        // watcher has returned: a watch start at or before the step of a committed watcher-returned fact does not reopen it.
        var watcherReturnedStep = 0;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, StartFactType, StringComparison.Ordinal))
            {
                var startKind = KindOfFact(fact);
                if (string.Equals(startKind, Watch, StringComparison.Ordinal)
                    && watcherReturnedStep > 0
                    && fact.StepIndex <= watcherReturnedStep)
                {
                    continue;
                }

                live = new LiveSceneThread(
                    startKind,
                    SceneOf(fact),
                    Arg(fact, "a"),
                    Arg(fact, "b"),
                    Arg(fact, "c"),
                    fact.StepIndex,
                    1);
                endReason = null;
                continue;
            }

            if (string.Equals(fact.FactTypeId, ContinueFactType, StringComparison.Ordinal))
            {
                // A continue is evidence the thread lived, never a life count of its own: the life is the committed beat
                // span below, so an interleaved world beat neither inflates nor resets it.
                continue;
            }

            if (string.Equals(fact.FactTypeId, ResolveFactType, StringComparison.Ordinal))
            {
                if (live is not null && string.Equals(live.Kind, KindOfFact(fact), StringComparison.Ordinal))
                {
                    live = null;
                    endReason = SceneThreadState.BeatReason;
                }

                continue;
            }

            if (string.Equals(fact.FactTypeId, WatcherReturnedFactType, StringComparison.Ordinal))
            {
                if (fact.StepIndex > watcherReturnedStep)
                {
                    watcherReturnedStep = fact.StepIndex;
                }

                if (live is not null
                    && string.Equals(live.Kind, Watch, StringComparison.Ordinal))
                {
                    live = null;
                    endReason = SceneThreadState.BeatReason;
                }
            }

            if (string.Equals(fact.FactTypeId, "scene-close", StringComparison.Ordinal)
                && live is not null
                && live.Scene > 0
                && SceneOf(fact) == live.Scene)
            {
                live = null;
                endReason = SceneThreadState.SceneReason;
            }
        }

        if (live is null)
        {
            return new SceneThreadState(null, endReason);
        }

        var life = stepIndex - live.StartedAtStep;
        if (life < 1)
        {
            life = 1;
        }

        if (life >= MaxBeats)
        {
            return new SceneThreadState(null, SceneThreadState.CapReason);
        }

        return new SceneThreadState(live with { BeatsInThread = life }, null);
    }

    /// <summary>
    /// True when the live thread has served <see cref="MinBeats"/> and a beat may therefore END it. False when it is too
    /// young: the thread keeps living and the interrupting beat starts its own kind without a resolve (and the selector
    /// gives such a beat no resolve bonus, so it competes on its authored weight alone).
    /// </summary>
    public static bool CanResolve(SceneThreadState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Live is { } live && live.BeatsInThread >= MinBeats;
    }

    /// <summary>
    /// The thread change the chosen beat makes when it does NOT continue the live thread: start its kind, after resolving
    /// the live one when the beat's kind does not continue it AND the live thread has served its
    /// <see cref="MinBeats"/>. A thread younger than the minimum is superseded without a resolve fact — it was never
    /// allowed to be the scene's thread long enough to have an ending — which is what keeps a too-early interruption from
    /// writing a resolve the minimum forbids. Null when the beat continues the live thread, when it has no kind, or when
    /// no thread is live (the caller then writes a start through this same value).
    /// </summary>
    public static ThreadChange? PlanChange(SceneThreadState state, string? kind)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (kind is null)
        {
            // A kindless beat does not start, continue or resolve a thread: it leaves the current thread as it was.
            return null;
        }

        var live = state.Live;
        if (live is null)
        {
            return new ThreadChange(kind, null);
        }

        if (string.Equals(kind, live.Kind, StringComparison.Ordinal))
        {
            return null;
        }

        return new ThreadChange(kind, CanResolve(state) ? live.Kind : null);
    }

    /// <summary>True when the beat continues the live thread (the caller writes a <c>thread-continue</c>).</summary>
    public static bool Continues(SceneThreadState state, string? kind)
        => state.Live is { } live
            && kind is not null
            && string.Equals(kind, live.Kind, StringComparison.Ordinal);

    /// <summary>
    /// True for the three engine-written thread fact types. They are not catalog FactTypes: the committer's fact-type
    /// effect pass must skip them exactly as it skips its own <c>milestone</c> fact, and the boundary stamps them with
    /// the scene in force.
    /// </summary>
    public static bool IsThreadFactType(string factTypeId)
        => string.Equals(factTypeId, StartFactType, StringComparison.Ordinal)
            || string.Equals(factTypeId, ContinueFactType, StringComparison.Ordinal)
            || string.Equals(factTypeId, ResolveFactType, StringComparison.Ordinal);

    /// <summary>
    /// The thread facts one committed beat writes: <c>thread-continue</c> when it continues the live thread, otherwise a
    /// start (after a resolve when it interrupts a different thread). Empty for a kindless beat.
    /// </summary>
    public static IReadOnlyList<string> Effects(
        SceneThreadState state,
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyList<ResolvedCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(checks);

        var kind = KindOf(storylet.Payload, storylet.Id, checks);
        if (kind is null)
        {
            return [];
        }

        var (a, b, c) = Participants(bindings);
        if (a.Length == 0)
        {
            return [];
        }

        if (Continues(state, kind))
        {
            return SceneThreadState.ContinueEffects(kind, a, b, c);
        }

        return PlanChange(state, kind) is { } change
            ? SceneThreadState.EffectsOf(change, a, b, c)
            : [];
    }

    /// <summary>
    /// The three participants a thread records: <c>a</c> the wife, <c>b</c> the other man when the beat binds him (else
    /// the husband, else the wife again), and <c>c</c> whichever of the husband/other is left. Never invents an agent:
    /// a beat that binds one role records that role twice and no third.
    /// </summary>
    public static (string A, string B, string? C) Participants(IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        bindings.TryGetValue("wife", out var wife);
        bindings.TryGetValue("other", out var other);
        bindings.TryGetValue("husband", out var husband);

        string? first = null;
        foreach (var pair in bindings)
        {
            if (!string.IsNullOrWhiteSpace(pair.Value))
            {
                first = pair.Value;
                break;
            }
        }

        var a = FirstNonEmpty(wife, other, husband, first);
        var b = FirstNonEmpty(other, husband, wife, first);
        string? c = null;
        foreach (var candidate in new[] { husband, other, wife })
        {
            if (!string.IsNullOrWhiteSpace(candidate)
                && !string.Equals(candidate, a, StringComparison.Ordinal)
                && !string.Equals(candidate, b, StringComparison.Ordinal))
            {
                c = candidate;
                break;
            }
        }

        return (a, b, c);
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return string.Empty;
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>The scene number a thread fact carries when it belongs to no open scene. Never a silent default.</summary>
    public const int NoScene = 0;

    private static string KindOfFact(Fact fact)
        => fact.Args.TryGetValue("kind", out var value) && value is string kind ? kind : string.Empty;

    private static int SceneOf(Fact fact)
    {
        if (fact.Args.TryGetValue("scene", out var value) && value is decimal scene)
        {
            return (int)scene;
        }

        return SceneThread.NoScene;
    }

    private static string Arg(Fact fact, string name)
        => fact.Args.TryGetValue(name, out var value) && value is string text ? text : string.Empty;
}
