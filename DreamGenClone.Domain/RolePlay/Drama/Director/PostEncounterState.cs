using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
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
/// D-466 (2026-12-19) / D-527 Phase 4 (DQ-7b): THE POST-ENCOUNTER STATE. A read-only derivation from the committed facts
/// and the agents; it is not a second situation store.
/// <para>
/// <see cref="OtherMenAway"/> holds ONLY the other men who actually participated in the most recently closed encounter
/// (DQ-7b); uninvolved cast other men remain free for ordinary world/party beats. <see cref="OtherManAway"/> remains
/// true whenever <see cref="OtherMenAway"/> is non-empty.
/// </para>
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
    IReadOnlySet<string> OtherMenAway,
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
    private static readonly IReadOnlySet<string> EmptyAgentSet = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>The fact the realization writes. The window closes on this and the next approach is a fresh pre-scene.</summary>
    public const string GotAwayFactType = "got-away";

    /// <summary>True when at least one participating other man is in the post-encounter away set.</summary>
    public bool OtherManAway => OtherMenAway.Count > 0;

    /// <summary>True iff <paramref name="agentId"/> is one of the closed encounter's participating other men currently away.</summary>
    public bool IsOtherManAway(string agentId)
        => !string.IsNullOrWhiteSpace(agentId) && OtherMenAway.Contains(agentId);

    /// <summary>Derives the post-encounter state at <paramref name="head"/> (the head step being planned).</summary>
    public static PostEncounterState? Of(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<AgentRuntime> agents,
        int head,
        PostEncounterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.postEncounter is required for post-encounter state derivation; post-encounter window bounds have no code defaults.");
        }

        if (settings.MaxBeats < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"EngineSettings.postEncounter.maxBeats must be at least 1 (got {settings.MaxBeats}).");
        }

        if (settings.WorldBeatsBeforeRealization < 0 || settings.WorldBeatsBeforeRealization > settings.MaxBeats)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"EngineSettings.postEncounter.worldBeatsBeforeRealization must be in 0..{settings.MaxBeats} "
                + $"(got {settings.WorldBeatsBeforeRealization}).");
        }

        var maxBeats = settings.MaxBeats;
        var worldBeatsRequired = settings.WorldBeatsBeforeRealization;

        AgentRuntime? wife = null;
        AgentRuntime? husband = null;
        var otherMen = new List<AgentRuntime>();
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
                otherMen.Add(agent);
            }
        }

        if (wife is null || otherMen.Count == 0)
        {
            return null;
        }

        var otherManIds = new HashSet<string>(otherMen.Select(agent => agent.AgentId), StringComparer.Ordinal);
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
                gotAway: false, modeFact, landed, hidesKnows, knowsSheDoesNot, wife, husband, otherManIds,
                EmptyAgentSet, facts, head);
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

        worldWindow = worldSteps.Count >= worldBeatsRequired;

        // D-482 (run 5 d1b959b3): the window is PER ENCOUNTER, not per session. The newer finish of the second encounter
        // is followed by its own return; the first window's got-away is history, not the second window's exit. The
        // got-away/got-awayStep closes only the window whose return it follows.
        var beats = Math.Max(0, head - returnStep);
        var gotAway = gotAwayStep > returnStep;
        var active = !gotAway && !newSceneAfterReturn && beats <= maxBeats;
        var stage = gotAway
            ? PostEncounterStage.Realized
            : active
                ? worldWindow ? PostEncounterStage.World : PostEncounterStage.Settling
                : PostEncounterStage.None;

        var participatingOtherMen = ParticipatingOtherMenOfClosedEncounter(facts, returnStep, wife.AgentId, otherManIds);
        return Build(active, stage, returnStep, beats, composed, noticed, worldWindow, gotAway, modeFact, landed,
            hidesKnows, knowsSheDoesNot, wife, husband, otherManIds, participatingOtherMen, facts, head);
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
        IReadOnlySet<string> otherManIds,
        IReadOnlySet<string> participatingOtherMen,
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
        // D-534: the post-encounter stance reads concealment perception too; a husband behind the pair's cover is in the
        // room and not watching (Hidden), never the watcher.
        var concealment = ConcealmentState.InForce(facts);
        var husbandCanSeePair = husband is not null
            && husbandInScene
            && concealment.Perceives(husband.AgentId, wife.AgentId)
            && otherManIds.All(id => concealment.Perceives(husband.AgentId, id));
        var stance = SituationStance.Of(knowledge, husbandInScene, husbandInTheAct, husbandCanSeePair);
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
        var crossedTarget = participatingOtherMen.Count > 0 ? participatingOtherMen : otherManIds;
        var crossed = facts.Any(fact => fact.Truth
            && fact.StepIndex <= head
            && string.Equals(fact.FactTypeId, "crossed", StringComparison.Ordinal)
            && ArgIs(fact, "a", wife.AgentId)
            && fact.Args.TryGetValue("b", out var otherId)
            && otherId is string otherText
            && crossedTarget.Contains(otherText));
        // D-478 / DQ-7b: only the other men who actually participated in the closed encounter are away through the
        // return/compose (Settling) and world/regular-life stage; uninvolved cast other men remain free.
        var otherMenAway = Active && Stage is PostEncounterStage.Settling or PostEncounterStage.World
            ? participatingOtherMen
            : EmptyAgentSet;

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
            otherMenAway,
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

    private static IReadOnlySet<string> ParticipatingOtherMenOfClosedEncounter(
        IReadOnlyList<Fact> facts,
        int returnStep,
        string wifeId,
        IReadOnlySet<string> otherManIds)
    {
        Fact? latestClose = null;
        foreach (var fact in facts)
        {
            if (!fact.Truth || fact.StepIndex > returnStep)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                && (latestClose is null || fact.StepIndex >= latestClose.StepIndex))
            {
                latestClose = fact;
            }
        }

        if (latestClose is not null)
        {
            var participants = new HashSet<string>(StringComparer.Ordinal);
            AddFactOtherMen(latestClose, participants, otherManIds);
            if (latestClose.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawEncounter)
                && rawEncounter is string encounterId
                && !string.IsNullOrWhiteSpace(encounterId))
            {
                foreach (var fact in facts)
                {
                    if (!fact.Truth || fact.StepIndex > returnStep)
                    {
                        continue;
                    }

                    if (!ArgIs(fact, EncounterFrame.Args.Encounter, encounterId))
                    {
                        continue;
                    }

                    if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
                    {
                        AddFactOtherMen(fact, participants, otherManIds);
                    }
                    else if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                        && fact.Args.TryGetValue("agent", out var rawJoined)
                        && rawJoined is string joinedId
                        && otherManIds.Contains(joinedId))
                    {
                        participants.Add(joinedId);
                    }
                }
            }
            else if (SceneNumberOf(latestClose) is { } closeScene)
            {
                foreach (var fact in facts)
                {
                    if (!fact.Truth || fact.StepIndex > returnStep)
                    {
                        continue;
                    }

                    if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                        && SceneNumberOf(fact) == closeScene)
                    {
                        AddFactOtherMen(fact, participants, otherManIds);
                    }
                }
            }

            return participants;
        }

        Fact? latestFinish = null;
        foreach (var fact in facts)
        {
            if (!fact.Truth || fact.StepIndex > returnStep)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                && !FinishTerminal.IsInAct(fact)
                && (latestFinish is null || fact.StepIndex >= latestFinish.StepIndex))
            {
                latestFinish = fact;
            }
        }

        if (latestFinish is not null)
        {
            var finishMen = new HashSet<string>(StringComparer.Ordinal);
            var finishEncounter = latestFinish.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawEnc)
                && rawEnc is string encText && !string.IsNullOrWhiteSpace(encText)
                ? encText
                : null;
            var finishScene = SceneNumberOf(latestFinish);
            foreach (var fact in facts)
            {
                if (!fact.Truth || fact.StepIndex > returnStep)
                {
                    continue;
                }

                if (!string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                    || FinishTerminal.IsInAct(fact))
                {
                    continue;
                }

                var sameEncounter = finishEncounter is not null
                    ? ArgIs(fact, EncounterFrame.Args.Encounter, finishEncounter)
                    : finishScene is not null
                        ? SceneNumberOf(fact) == finishScene
                        : ReferenceEquals(fact, latestFinish);
                if (sameEncounter)
                {
                    AddFactOtherMen(fact, finishMen, otherManIds);
                }
            }

            if (finishMen.Count > 0)
            {
                return finishMen;
            }
        }

        Fact? latestOpen = null;
        foreach (var fact in facts)
        {
            if (!fact.Truth || fact.StepIndex > returnStep)
            {
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                && (latestOpen is null || fact.StepIndex >= latestOpen.StepIndex))
            {
                latestOpen = fact;
            }
        }

        if (latestOpen is not null)
        {
            var openMen = new HashSet<string>(StringComparer.Ordinal);
            AddFactOtherMen(latestOpen, openMen, otherManIds);
            if (latestOpen.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawOpenEnc)
                && rawOpenEnc is string openEncounterId
                && !string.IsNullOrWhiteSpace(openEncounterId))
            {
                foreach (var fact in facts)
                {
                    if (fact.Truth
                        && fact.StepIndex <= returnStep
                        && string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                        && ArgIs(fact, EncounterFrame.Args.Encounter, openEncounterId)
                        && fact.Args.TryGetValue("agent", out var rawJoined)
                        && rawJoined is string joinedId
                        && otherManIds.Contains(joinedId))
                    {
                        openMen.Add(joinedId);
                    }
                }
            }

            if (openMen.Count > 0)
            {
                return openMen;
            }
        }

        var crossedMen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (fact.Truth
                && fact.StepIndex <= returnStep
                && string.Equals(fact.FactTypeId, "crossed", StringComparison.Ordinal)
                && ArgIs(fact, "a", wifeId)
                && fact.Args.TryGetValue("b", out var rawOther)
                && rawOther is string otherId
                && otherManIds.Contains(otherId))
            {
                crossedMen.Add(otherId);
            }
        }

        return crossedMen;
    }

    private static void AddFactOtherMen(Fact fact, ISet<string> target, IReadOnlySet<string> otherManIds)
    {
        if (fact.Args.TryGetValue("participants", out var raw) && raw is string text && !string.IsNullOrWhiteSpace(text))
        {
            foreach (var part in text.Split(';'))
            {
                if (otherManIds.Contains(part))
                {
                    target.Add(part);
                }
            }

            return;
        }

        for (var code = (int)'a'; code <= (int)'z'; code++)
        {
            var key = ((char)code).ToString();
            if (fact.Args.TryGetValue(key, out var value) && value is string agentId && otherManIds.Contains(agentId))
            {
                target.Add(agentId);
            }
        }
    }

    private static int? SceneNumberOf(Fact fact)
        => fact.Args.TryGetValue("scene", out var value)
            && decimal.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out var scene)
                ? (int)scene
                : null;

    private static decimal Dim(AgentRuntime agent, string path)
        => RequiredDimension.Read(agent.Dims, path, $"agent '{agent.AgentId}'");

    private static bool ArgIs(Fact fact, string name, string expected)
        => fact.Args.TryGetValue(name, out var value)
            && value is string text
            && string.Equals(text, expected, StringComparison.Ordinal);
}
