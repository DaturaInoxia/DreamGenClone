using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>Where the post-encounter window is: settling, taking in the ordinary night, or over at the realization.</summary>
public enum PostEncounterStage
{
    None,
    Settling,
    World,
    Realized,
}

/// <summary>
/// D-466 (2026-12-19): THE POST-ENCOUNTER STATE. A read-only derivation from the committed facts and the agents; it is
/// not a second situation store. It answers the questions the night kept getting wrong:
/// <list type="bullet">
/// <item>the return has landed and the night is in the post-encounter window, not still the closed encounter; the window
/// is PER ENCOUNTER (D-482): it is derived from the LATEST return, so a second encounter's return opens a second
/// window and the first window's got-away does not close it;</item>
/// <item>the other man is explicitly AWAY during the return/compose (Settling) and the world/regular-life beats (D-478);
/// he returns after the realization for the next approach - the absence is not an accident of proposal selection and is
/// not permanent;</item>
/// <item>the composure has been attempted and the scenario's generic world/timetable/ambient content has had its beat
/// (no Party-specific card game, game room or table is required);</item>
/// <item>the wife has taken in that she got away with it, and the window is closed (the <c>got-away</c> fact);</item>
/// <item>the real <see cref="KnowledgeState"/>/<see cref="SceneStance"/> (not the old hardcoded unaware reading).</item>
/// </list>
/// The realization is STAT-DEPENDENT and GENERIC: its prose/thought is the model's, from the actor's stats/state; there
/// are no hard-coded four thoughts here. D-467 retired the D-466 per-actor next-intent projection: the next approach is
/// chosen by the existing D-443/D-446 agency model and the normal manager intent, not by a second stored intent. The
/// mode shortfall (58.77 arousal against the 60 wife-reawakening floor at step 19 of 707bef99) is recorded, not closed:
/// this slice does not arm or re-arm the end-game mode.
/// </summary>
public sealed record PostEncounterState(
    bool Active,
    PostEncounterStage Stage,
    int ReturnStep,
    int BeatsSinceReturn,
    bool Composed,
    bool Noticed,
    bool WorldWindow,
    bool GotAwayWithIt,
    bool ModeArmed,
    bool Crossed,
    bool OtherManAway,
    KnowledgeState Knowledge,
    SceneStance Stance,
    bool HidesKnows,
    bool KnowsSheDoesNot,
    bool ExhibitionismLive,
    ConsentFrame ConsentFrame,
    decimal WifeArousal,
    decimal WifeThrill,
    decimal WifeStandards,
    int LandedRungs,
    SituationTerms Terms,
    EncounterIntent AftermathIntent)
{
    /// <summary>
    /// How many committed beats the window may run before it closes on its own. The window is bounded so a missing
    /// realization or a check that falls flat can never anchor the night forever; the normal exit is the realization.
    /// </summary>
    public const int MaxBeats = 10;

    /// <summary>
    /// D-478 (operator, session c3bc9d81, 2026-12-19): the docs' "world beats" are plural and the other man is out for a
    /// few beats. The window now requires two generic world/regular-life beats after the compose before the realization,
    /// and the other man stays away through the World stage and the realization, returning only for the next approach.
    /// </summary>
    public const int WorldBeatsBeforeRealization = 2;

    /// <summary>The fact the realization writes. The window closes on this and the next approach is a fresh pre-scene.</summary>
    public const string GotAwayFactType = "got-away";

    /// <summary>Derives the post-encounter state at <paramref name="head"/> (the head step being planned).</summary>
    public static PostEncounterState? Of(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        int head)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);

        AgentRuntime? wife = null;
        AgentRuntime? husband = null;
        AgentRuntime? other = null;
        foreach (var agent in agents)
        {
            if (string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            {
                wife = agent;
            }
            else if (string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                husband = agent;
            }
            else if (DramaRoles.IsOtherMan(agent.Role))
            {
                other ??= agent;
            }
        }

        if (wife is null || other is null)
        {
            return null;
        }

        var returnStep = 0;
        var gotAwayStep = 0;
        var newSceneAfterReturn = false;
        var composed = false;
        var noticed = false;
        var worldWindow = false;
        var hidesKnows = false;
        var knowsSheDoesNot = false;
        var modeFact = false;
        var landed = 0;

        foreach (var fact in facts)
        {
            if (!fact.Truth || fact.StepIndex > head)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, "aftermath", StringComparison.Ordinal)
                && ArgIs(fact, "a", wife.AgentId)
                && ArgIs(fact, "kind", "return"))
            {
                returnStep = Math.Max(returnStep, fact.StepIndex);
                continue;
            }

            if (string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && ArgIs(fact, "a", wife.AgentId))
            {
                landed++;
                continue;
            }

            if (string.Equals(fact.FactTypeId, GotAwayFactType, StringComparison.Ordinal)
                && ArgIs(fact, "a", wife.AgentId))
            {
                gotAwayStep = Math.Max(gotAwayStep, fact.StepIndex);
                continue;
            }

            if (string.Equals(fact.FactTypeId, "mode", StringComparison.Ordinal)
                && ArgIs(fact, "name", "wife-reawakening"))
            {
                modeFact = true;
                continue;
            }

            if (string.Equals(fact.FactTypeId, "hides-knows", StringComparison.Ordinal)
                && husband is not null && ArgIs(fact, "a", husband.AgentId) && ArgIs(fact, "b", wife.AgentId))
            {
                hidesKnows = true;
                continue;
            }

            if (string.Equals(fact.FactTypeId, "knows-she-does-not", StringComparison.Ordinal)
                && husband is not null && ArgIs(fact, "a", husband.AgentId) && ArgIs(fact, "b", wife.AgentId))
            {
                knowsSheDoesNot = true;
            }
        }

        if (returnStep == 0)
        {
            return Build(Active: false, PostEncounterStage.None, returnStep, 0, composed, noticed, worldWindow,
                gotAway: false, modeFact, landed, hidesKnows, knowsSheDoesNot, wife, husband, other, facts, head);
        }

        // D-478 counts committed world/regular-life BEATS, not world facts: one world.movement beat writes both
        // joined-activity and scene-beat (run 1 f06fe161 step 15), so counting facts opened the realization after one
        // beat. Distinct StepIndex is the beat.
        var worldSteps = new HashSet<int>();
        foreach (var fact in facts)
        {
            if (!fact.Truth || fact.StepIndex <= returnStep || fact.StepIndex > head)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, "scene-open", StringComparison.Ordinal))
            {
                newSceneAfterReturn = true;
            }
            else if (string.Equals(fact.FactTypeId, "returned-composed", StringComparison.Ordinal)
                && ArgIs(fact, "a", wife.AgentId))
            {
                composed = true;
            }
            else if (string.Equals(fact.FactTypeId, "noticed", StringComparison.Ordinal)
                && husband is not null && ArgIs(fact, "a", husband.AgentId) && ArgIs(fact, "b", wife.AgentId))
            {
                noticed = true;
            }

            // The world/timetable window is generic: any world/ambient scene beat, any activity/gather event. Nothing
            // here is Party-specific and no card table/game room is required.
            if (string.Equals(fact.FactTypeId, "scene-beat", StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, "gathered", StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, "joined-activity", StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, "game-played", StringComparison.Ordinal)
                // D-478 follow-up (run 4 c91c4c20 step 13): husband.couple-time is a regular-life beat; it writes
                // thread-start social, not one of the generic world facts. The compose's thread-start conceal is the
                // return-settle and must NOT count as a post-compose world/regular-life beat.
                || (string.Equals(fact.FactTypeId, "thread-start", StringComparison.Ordinal)
                    && ArgIs(fact, "kind", "social")))
            {
                worldSteps.Add(fact.StepIndex);
            }
        }

        worldWindow = worldSteps.Count >= WorldBeatsBeforeRealization;

        // D-482 (run 5 d1b959b3): the window is PER ENCOUNTER, not per session. The newer finish of the second encounter
        // is followed by its own return; the first window's got-away is history, not the second window's exit. The
        // got-away/got-awayStep closes only the window whose return it follows.
        var beats = Math.Max(0, head - returnStep);
        var gotAway = gotAwayStep > returnStep;
        var active = !gotAway && !newSceneAfterReturn && beats <= MaxBeats;
        var stage = gotAway
            ? PostEncounterStage.Realized
            : active
                ? worldWindow ? PostEncounterStage.World : PostEncounterStage.Settling
                : PostEncounterStage.None;

        return Build(active, stage, returnStep, beats, composed, noticed, worldWindow, gotAway, modeFact, landed,
            hidesKnows, knowsSheDoesNot, wife, husband, other, facts, head);
    }

    private static PostEncounterState Build(
        bool Active,
        PostEncounterStage Stage,
        int ReturnStep,
        int BeatsSinceReturn,
        bool Composed,
        bool Noticed,
        bool WorldWindow,
        bool gotAway,
        bool modeFact,
        int landed,
        bool hidesKnows,
        bool knowsSheDoesNot,
        AgentRuntime wife,
        AgentRuntime? husband,
        AgentRuntime other,
        IReadOnlyList<Fact> facts,
        int head)
    {
        var knowledge = husband is null
            ? KnowledgeState.Unaware
            : SituationKnowledge.Of(facts, husband.AgentId, wife.AgentId);
        var husbandInScene = husband?.LocationId is { } husbandPlace
            && string.Equals(husbandPlace, wife.LocationId, StringComparison.Ordinal);
        // D-466: in the post-encounter window the husband at the table (or in the room) is the WATCHER, not a
        // participant in a group act. The old co-location shortcut called every three-in-a-room situation
        // "participates"; the group/stag participant configurations are out of this slice.
        var husbandInTheAct = false;
        var proximity = husbandInScene ? SituationProximity.SameRoom : SituationProximity.Gone;
        var stance = SituationStance.Of(knowledge, husbandInScene, husbandInTheAct);
        var terms = new SituationTerms(
            SituationType.UnderHisNose,
            proximity,
            knowledge,
            stance,
            SituationDuration.Brief,
            SituationVisibility.Covert);
        var situation = SituationResolver.Of(terms);
        terms = terms with { Situation = situation };

        var arousal = Dim(wife, "affect.arousal");
        var thrill = Dim(wife, "affect.thrill");
        var standards = Dim(wife, "disposition.standards");
        var modeArmed = modeFact || SituationModes.WifeReawakening(arousal, thrill, standards, landed);
        var exhibitionism = SituationModifiers.Exhibitionism(
            Dim(wife, "disposition.exhibitionism"),
            thrill);
        var consent = husband is null
            ? ConsentFrame.None
            : SituationModifiers.Consent(
                Dim(husband, "disposition.compersion"),
                Dim(husband, "disposition.humiliation"));
        var crossed = facts.Any(fact => fact.Truth
            && fact.StepIndex <= head
            && string.Equals(fact.FactTypeId, "crossed", StringComparison.Ordinal)
            && ArgIs(fact, "a", wife.AgentId)
            && ArgIs(fact, "b", other.AgentId));
        // D-478: the other man is away through the return/compose (Settling) and the world/regular-life stage, and only
        // the realization exit returns him for the next approach. He is never permanently absent; this is a phase rule.
        var otherManAway = Active && Stage is PostEncounterStage.Settling or PostEncounterStage.World;

        return new PostEncounterState(
            Active,
            Stage,
            ReturnStep,
            BeatsSinceReturn,
            Composed,
            Noticed,
            WorldWindow,
            gotAway,
            modeArmed,
            crossed,
            otherManAway,
            knowledge,
            stance,
            hidesKnows,
            knowsSheDoesNot,
            exhibitionism,
            consent,
            arousal,
            thrill,
            standards,
            landed,
            terms,
            EncounterIntentBuilder.PostEncounter());
    }

    private static decimal Dim(AgentRuntime agent, string path)
        => agent.Dims.TryGetValue(path, out var value) ? value : 0m;

    private static bool ArgIs(Fact fact, string name, string expected)
        => fact.Args.TryGetValue(name, out var value)
            && value is string text
            && string.Equals(text, expected, StringComparison.Ordinal);
}
