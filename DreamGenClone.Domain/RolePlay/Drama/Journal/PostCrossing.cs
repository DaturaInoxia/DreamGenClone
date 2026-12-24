using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §1-§4): THE CROSSING IS A FACT BETWEEN TWO CHARACTERS, AND THE RELEASE
/// IS THE PACING.
/// <para>
/// <b>What this class writes.</b> Three engine facts, all derived from what the step actually committed — never from prose
/// alone and never from a counter:
/// </para>
/// <list type="number">
/// <item><c>sexual-contact {a: wife, b: other, what}</c> — the granular record of the first genital contact (manual, oral
/// or penetrative), from the step's own <c>intimacy-step</c> codes. Written whether or not the encounter goes on to a
/// finish, which is what makes the interrupted case leave the pair crossed.</item>
/// <item><c>crossed {a: wife, b: other}</c> — the model shift, at the same moment and for the same pair: they have been
/// sexual, both know it, the seduction phase is over. PER PAIR, so the second man in the same session stays uncrossed
/// until his own first contact. It is what the selector's utility shift and the actors' beats read; it gates nothing.</item>
/// <item><c>unfinished {a: wife, b: other, scene}</c> — the encounter closed with a contact and no release. One per pair
/// per scene.</item>
/// </list>
/// <para>
/// <b>What it does not do.</b> No cooldown, no counter, no timer, no willingness score, no first/second/third-encounter
/// pipeline: <c>crossed</c> changes the ACTORS (the courtship loses its pull, the direct and invitation beats gain it)
/// and the release changes the STATS. A second encounter may start at any rung she is willing for.
/// </para>
/// <para>
/// <b>Genesis.</b> The pack's two history sources (`om.old-flame`, `origin.her-ex`) mean the pair have already been to
/// bed, so <see cref="GenesisFacts"/> seeds the same two facts for that ONE man — the documented "start already crossed"
/// option — and leaves every other man in the cast uncrossed.
/// </para>
/// </summary>
public static class PostCrossing
{
    /// <summary>The granular first-contact record.</summary>
    public const string SexualContactFactType = "sexual-contact";

    /// <summary>The per-pair model shift.</summary>
    public const string CrossedFactType = "crossed";

    /// <summary>The encounter ended before its release.</summary>
    public const string UnfinishedFactType = "unfinished";

    /// <summary>Where her guilt begins: a wife at or above this conscience carries the boundary.</summary>
    public const decimal ConscienceBoundary = 40m;

    /// <summary>Her arousal after a release she reached.</summary>
    public const decimal ReleaseArousalHer = -30m;

    /// <summary>Her arousal after a release she did not reach: frustration leaves it high.</summary>
    public const decimal ReleaseArousalHerUnfinished = -15m;

    /// <summary>The release's other stat moves, one table so the plan's §4 numbers live in one place.</summary>
    public const decimal ReleaseThrillHer = 3m;
    public const decimal ReleaseGuiltHer = 2m;
    public const decimal ReleaseArousalHim = -40m;
    public const decimal ReleaseTensionHim = -15m;
    public const decimal ReleaseTensionHusband = 3m;
    public const decimal ReleaseAttentivenessHusband = 2m;

    /// <summary>
    /// The contact a rung's code names, or null when the code is not a genital contact. The codes are the ladder's own
    /// (D-089/D-122): <c>3a/3b/3c</c> a hand, <c>5a/5b/6a</c> a mouth, <c>6b</c> and up penetration. A gaze, a kiss, a
    /// clothed touch, the bare-skin and grind rungs (including the naked grind <c>4c</c>) are NOT genital contact: the
    /// plan's crossing line is a hand, a mouth or penetration.
    /// </summary>
    public static string? ContactOf(string? code)
    {
        return code switch
        {
            "3a" or "3b" or "3c" => ContactManual,
            "5a" or "5b" or "6a" => ContactOral,
            "6b" or "7a" or "7b" or "8a" or "8b" or "8c" or "8d" or "8e" or "8f" or "8g" => ContactPenetrative,
            _ => null,
        };
    }

    public const string ContactManual = "manual";
    public const string ContactOral = "oral";
    public const string ContactPenetrative = "penetrative";

    /// <summary>How far a contact goes, so two rungs in one step keep the deepest. -1 for "not a contact".</summary>
    public static int DepthOf(string? contact)
        => contact switch
        {
            ContactManual => 0,
            ContactOral => 1,
            ContactPenetrative => 2,
            _ => -1,
        };

    /// <summary>One pair's crossing written at commit: the granular contact and the model shift.</summary>
    public sealed record CrossingWrite(
        string WifeId,
        string OtherId,
        string Contact,
        Fact ContactFact,
        Fact CrossedFact)
    {
        public string Detail
            => "crossing: " + WifeId + "|" + OtherId + ":what=" + Contact;
    }

    /// <summary>
    /// THE WRITE POINT. For every other man in the state, if this step committed an <c>intimacy-step</c> at a genital
    /// contact for the pair and the pair is not already crossed, write the contact and the crossing. Runs after the
    /// step's effects and its perception pass, so a rung that did not verify (which writes no <c>intimacy-step</c>) does
    /// not cross anybody, and a rung that DID land crosses even when the scene is interrupted on the next beat.
    /// </summary>
    public static IReadOnlyList<CrossingWrite> Apply(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var wife = FindRole(state, DramaRoles.Wife);
        if (wife is null)
        {
            return [];
        }

        var facts = new List<Fact>(state.Facts.Count + newFacts.Count);
        facts.AddRange(state.Facts);
        facts.AddRange(newFacts);

        var writes = new List<CrossingWrite>();
        foreach (var agent in state.Agents.Values)
        {
            if (!DramaRoles.IsOtherMan(agent.Role))
            {
                continue;
            }

            if (Exists(facts, CrossedFactType, wife, agent.AgentId))
            {
                continue;
            }

            var contact = DeepestContactThisStep(newFacts, wife, agent.AgentId);
            if (contact is null)
            {
                continue;
            }

            var contactFact = Fact(
                nextFactId(),
                SexualContactFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = wife,
                    ["b"] = agent.AgentId,
                    ["what"] = contact,
                },
                clockMinute,
                stepIndex);
            var crossedFact = Fact(
                nextFactId(),
                CrossedFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = wife,
                    ["b"] = agent.AgentId,
                },
                clockMinute,
                stepIndex);

            writes.Add(new CrossingWrite(wife, agent.AgentId, contact, contactFact, crossedFact));
        }

        return writes;
    }

    /// <summary>The deepest contact this step's own <c>intimacy-step</c> facts name for the pair, or null.</summary>
    private static string? DeepestContactThisStep(IReadOnlyList<Fact> newFacts, string wifeId, string otherId)
    {
        string? deepest = null;
        var depth = -1;
        foreach (var fact in newFacts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || !DyadHistory.Names(fact, wifeId, otherId))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("code", out var value) || value is not string code)
            {
                continue;
            }

            var contact = ContactOf(code);
            if (contact is null)
            {
                continue;
            }

            if (DepthOf(contact) > depth)
            {
                depth = DepthOf(contact);
                deepest = contact;
            }
        }

        return deepest;
    }

    /// <summary>One stat move the release applies, named by role, dimension, and concrete agent id when resolved.</summary>
    public sealed record ReleaseMove(string Role, string Dimension, decimal Delta, string? AgentId = null);

    /// <summary>What one finish did to the actors: the stat moves and the journal line.</summary>
    public sealed record ReleaseResult(string? WifeId, string? OtherId, IReadOnlyList<ReleaseMove> Moves, IReadOnlyList<string> Details);

    /// <summary>The role bindings a release's CEL effects run under.</summary>
    public static SortedDictionary<string, object> ReleaseBindings(string wifeId, string? otherId, string? husbandId)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = wifeId,
        };
        if (otherId is not null)
        {
            bindings[DramaRoles.Other] = otherId;
        }

        if (husbandId is not null)
        {
            bindings[DramaRoles.Husband] = husbandId;
        }

        return bindings;
    }

    /// <summary>The CEL effect source of one release move (<c>add(agent('becky').affect.arousal, -30)</c> when concrete).</summary>
    public static string EffectSource(ReleaseMove move)
    {
        ArgumentNullException.ThrowIfNull(move);
        var amount = move.Delta.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(move.AgentId))
        {
            if (move.AgentId.Contains('\''))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Release move target agent id '{move.AgentId}' cannot contain single quotes in CEL.");
            }

            return "add(agent('" + move.AgentId + "')." + move.Dimension + ", " + amount + ")";
        }

        return "add(agent(" + move.Role + ")." + move.Dimension + ", " + amount + ")";
    }

    /// <summary>Applies only the finishing man's release; the shared encounter's wife/husband release is separate.</summary>
    public static ReleaseResult ReleaseFinisher(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        string finishingManId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentException.ThrowIfNullOrWhiteSpace(finishingManId);

        var wife = FindRole(state, DramaRoles.Wife);
        if (wife is null || !IsOtherMan(state, finishingManId))
        {
            return new ReleaseResult(null, null, [], []);
        }

        var landed = newFacts.Any(fact =>
            string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
            && !FinishTerminal.IsInAct(fact)
            && TryPair(fact, out var a, out var b)
            && string.Equals(a, finishingManId, StringComparison.Ordinal)
            && string.Equals(b, wife, StringComparison.Ordinal));
        if (!landed)
        {
            return new ReleaseResult(null, null, [], []);
        }

        var moves = new[]
        {
            new ReleaseMove(DramaRoles.Other, "affect.arousal", ReleaseArousalHim, finishingManId),
            new ReleaseMove(DramaRoles.Other, "affect.tension", ReleaseTensionHim, finishingManId),
        };
        return new ReleaseResult(
            wife,
            finishingManId,
            moves,
            [$"finisher-release: {finishingManId}"]);
    }

    /// <summary>
    /// Releases the wife and husband when the closed encounter satisfies its finish policy (under
    /// <see cref="EncounterFinishPolicy.SingleFinishEnds"/> at least one active man finished; under
    /// <see cref="EncounterFinishPolicy.AllActiveMenMustFinish"/> or absent frame all active men finished).
    /// Each finisher's own release is handled independently by <see cref="ReleaseFinisher"/>.
    /// </summary>
    public static ReleaseResult ReleaseEncounterEnd(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyDictionary<string, string?> locations)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(locations);

        var closes = newFacts.Where(fact =>
                string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var id)
                && id is string)
            .ToList();
        if (closes.Count == 0)
        {
            return new ReleaseResult(null, null, [], []);
        }

        var wife = FindRole(state, DramaRoles.Wife);
        if (wife is null)
        {
            return new ReleaseResult(null, null, [], []);
        }

        var facts = state.Facts.Concat(newFacts).ToList();
        var husband = FindRole(state, DramaRoles.Husband);
        var moves = new List<ReleaseMove>();
        var reasonIds = new List<string>();
        var anyRelease = false;

        foreach (var close in closes)
        {
            var encounterId = (string)close.Args[EncounterFrame.Args.Encounter];
            var parsedEncounterId = EncounterId.Parse(encounterId);
            var scene = SceneArg(close)
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Encounter close '{close.FactId}' has no scene number for its end release.");

            var (openFact, participants) = EncounterOpeningAndParticipants(facts, encounterId);
            var departed = facts
                .Where(fact =>
                    string.Equals(fact.FactTypeId, ActiveEncounterRegistry.LeftFactType, StringComparison.Ordinal)
                    && HasText(fact, EncounterFrame.Args.Encounter, encounterId))
                .Select(fact => fact.Args.TryGetValue("agent", out var agent) ? agent as string : null)
                .Where(agent => agent is not null)
                .ToHashSet(StringComparer.Ordinal);
            var allEncounterMen = participants
                .Where(agent => IsOtherMan(state, agent))
                .ToList();
            var activeMen = allEncounterMen
                .Where(agent => !departed.Contains(agent))
                .ToList();
            var finishPolicy = EncounterFrame.LatestFor(facts, parsedEncounterId)?.FinishPolicy;
            var finishedEnough = finishPolicy == EncounterFinishPolicy.SingleFinishEnds
                ? activeMen.Any(man => HasTerminalFinishInEncounter(facts, wife, man, encounterId, scene))
                : activeMen.All(man => HasTerminalFinishInEncounter(facts, wife, man, encounterId, scene));
            if (activeMen.Count == 0 || !finishedEnough)
            {
                continue;
            }

            anyRelease = true;
            var came = facts.Any(fact =>
                MatchesEncounterOrScene(fact, encounterId, scene)
                && (allEncounterMen.Any(other => FinishOf(fact, wife, other))
                    || IsOrgasmOf(fact, wife)));
            moves.Add(new ReleaseMove(DramaRoles.Wife, "affect.arousal", came ? ReleaseArousalHer : ReleaseArousalHerUnfinished, wife));
            moves.Add(new ReleaseMove(DramaRoles.Wife, "affect.thrill", ReleaseThrillHer, wife));

            if (state.Agents.TryGetValue(wife, out var wifeAgent)
                && RequiredDimension.Read(wifeAgent.Dims, "disposition.conscience", $"agent '{wifeAgent.AgentId}'") >= ConscienceBoundary)
            {
                moves.Add(new ReleaseMove(DramaRoles.Wife, "affect.guilt", ReleaseGuiltHer, wife));
            }

            if (husband is not null)
            {
                if (HusbandSawEncounter(state.Facts, newFacts, husband, openFact.ClockMinute, participants))
                {
                    moves.Add(new ReleaseMove(DramaRoles.Husband, "affect.tension", ReleaseTensionHusband, husband));
                }

                if (WasAway(locations, wife, husband))
                {
                    moves.Add(new ReleaseMove(DramaRoles.Husband, "disposition.attentiveness", ReleaseAttentivenessHusband, husband));
                }
            }

            reasonIds.Add($"encounter-end-release: {encounterId}:scene={scene}");
        }

        return anyRelease
            ? new ReleaseResult(wife, null, moves, reasonIds)
            : new ReleaseResult(null, null, [], []);
    }

    /// <summary>
    /// THE RELEASE IS THE PACING (§4). When this step committed a <c>finish</c> for the wife and one or more other men,
    /// each finishing man immediately receives his own per-finisher release (keyed by his concrete <c>AgentId</c>);
    /// the wife's full encounter-end release and the husband's tension/attentiveness fire ONLY when
    /// <paramref name="encounterClosed"/> is true (so in a shared <c>AllActiveMenMustFinish</c> encounter where Man A
    /// finishes while Man B remains active, Man A releases without prematurely collapsing the wife's arousal).
    /// </summary>
    public static ReleaseResult Release(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        IReadOnlyDictionary<string, string?> locations,
        int clockMinute,
        bool encounterClosed = true)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(locations);

        var wife = FindRole(state, DramaRoles.Wife);
        var husband = FindRole(state, DramaRoles.Husband);
        if (wife is null)
        {
            return new ReleaseResult(null, null, [], []);
        }

        var hisFinishers = new List<string>();
        var hisFinisherSet = new HashSet<string>(StringComparer.Ordinal);
        var herFinishPartners = new List<string>();
        var herFinishPartnerSet = new HashSet<string>(StringComparer.Ordinal);
        var herFinish = false;
        foreach (var fact in newFacts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                || FinishTerminal.IsInAct(fact)
                || !TryPair(fact, out var a, out var b))
            {
                // D-372 (2026-12-14, session a83efe65 step 10): HER in-act climax is a record, not the encounter's
                // terminal finish (Ruling A / D-364). It must not run the release.
                continue;
            }

            if (string.Equals(a, wife, StringComparison.Ordinal) && IsOtherMan(state, b))
            {
                herFinish = true;
                if (herFinishPartnerSet.Add(b))
                {
                    herFinishPartners.Add(b);
                }
            }
            else if (string.Equals(b, wife, StringComparison.Ordinal) && IsOtherMan(state, a))
            {
                if (hisFinisherSet.Add(a))
                {
                    hisFinishers.Add(a);
                }
            }
        }

        if (hisFinishers.Count == 0 && !herFinish)
        {
            return new ReleaseResult(null, null, [], []);
        }

        var moves = new List<ReleaseMove>();
        var releasedMen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var manId in hisFinishers)
        {
            releasedMen.Add(manId);
            moves.Add(new ReleaseMove(DramaRoles.Other, "affect.arousal", ReleaseArousalHim, manId));
            moves.Add(new ReleaseMove(DramaRoles.Other, "affect.tension", ReleaseTensionHim, manId));
        }

        if (!encounterClosed)
        {
            if (moves.Count == 0)
            {
                return new ReleaseResult(null, null, [], []);
            }

            var finisherDetails = hisFinishers.Select(manId => $"finisher-release: {manId}").ToList();
            return new ReleaseResult(wife, hisFinishers[0], moves, finisherDetails);
        }

        var involvedOthers = new List<string>(hisFinishers);
        foreach (var partnerId in herFinishPartners)
        {
            if (releasedMen.Add(partnerId))
            {
                involvedOthers.Add(partnerId);
                moves.Add(new ReleaseMove(DramaRoles.Other, "affect.arousal", ReleaseArousalHim, partnerId));
                moves.Add(new ReleaseMove(DramaRoles.Other, "affect.tension", ReleaseTensionHim, partnerId));
            }
        }

        var allFacts = state.Facts.Concat(newFacts).ToList();
        var finishingFacts = newFacts
            .Where(fact => involvedOthers.Any(manId => FinishOf(fact, manId, wife) || FinishOf(fact, wife, manId)))
            .ToList();
        var thisScene = finishingFacts
            .Select(SceneArg)
            .FirstOrDefault(scene => scene is not null);
        var encounterId = finishingFacts
            .Select(fact => fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var raw) ? raw as string : null)
            .FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));
        if (encounterId is null)
        {
            encounterId = newFacts
                .Where(fact => string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                    && fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var raw)
                    && raw is string id
                    && !string.IsNullOrWhiteSpace(id)
                    && (thisScene is null || SceneArg(fact) == thisScene))
                .Select(fact => (string)fact.Args[EncounterFrame.Args.Encounter])
                .FirstOrDefault();
        }

        int? sceneOpenClock = null;
        var encounterParticipants = new HashSet<string>(StringComparer.Ordinal) { wife };
        foreach (var manId in involvedOthers)
        {
            encounterParticipants.Add(manId);
        }

        if (encounterId is not null
            && allFacts.Any(fact => string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                && HasText(fact, EncounterFrame.Args.Encounter, encounterId)))
        {
            var (openFact, recordedParticipants) = EncounterOpeningAndParticipants(allFacts, encounterId);
            sceneOpenClock = openFact.ClockMinute;
            foreach (var participant in recordedParticipants)
            {
                encounterParticipants.Add(participant);
            }

            if (thisScene is null)
            {
                thisScene = SceneArg(openFact);
            }
        }
        else
        {
            foreach (var fact in allFacts)
            {
                if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
                {
                    var openParticipants = ActiveEncounterRegistry.ParticipantIds(fact);
                    var matchesScene = thisScene is { } s && SceneArg(fact) == s;
                    var matchesAnyPair = openParticipants.Contains(wife, StringComparer.Ordinal)
                        && involvedOthers.Any(manId => openParticipants.Contains(manId, StringComparer.Ordinal));
                    if (!matchesScene && !matchesAnyPair)
                    {
                        continue;
                    }

                    foreach (var participant in openParticipants)
                    {
                        encounterParticipants.Add(participant);
                    }

                    if (sceneOpenClock is null || fact.ClockMinute > sceneOpenClock)
                    {
                        sceneOpenClock = fact.ClockMinute;
                    }
                }
                else if (string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                    && thisScene is { } joinedScene
                    && SceneArg(fact) == joinedScene
                    && fact.Args.TryGetValue("agent", out var rawJoined)
                    && rawJoined is string joinedId
                    && !string.IsNullOrWhiteSpace(joinedId))
                {
                    encounterParticipants.Add(joinedId);
                }
            }
        }

        var allEncounterMen = encounterParticipants
            .Where(agent => IsOtherMan(state, agent))
            .ToList();

        // She CAME when this step is her own finish, when the prose recorded her orgasm this step, or when an earlier
        // beat of the SAME encounter had already finished her (with any participant of the encounter, including departed).
        var came = herFinish
            || newFacts.Any(fact => IsOrgasmOf(fact, wife))
            || state.Facts.Any(fact => IsOrgasmOf(fact, wife) && SameSceneAsThisFinish(fact, newFacts))
            || (encounterId is not null && thisScene is { } encScene
                && state.Facts.Any(fact => MatchesEncounterOrScene(fact, encounterId, encScene)
                    && (allEncounterMen.Any(manId => FinishOf(fact, wife, manId)) || IsOrgasmOf(fact, wife))))
            || (encounterId is null && thisScene is { } sceneNumber
                && state.Facts.Any(fact => SceneArg(fact) == sceneNumber
                    && (allEncounterMen.Any(manId => FinishOf(fact, wife, manId)) || IsOrgasmOf(fact, wife))));

        var endMoves = new List<ReleaseMove>
        {
            new(DramaRoles.Wife, "affect.arousal", came ? ReleaseArousalHer : ReleaseArousalHerUnfinished, wife),
            new(DramaRoles.Wife, "affect.thrill", ReleaseThrillHer, wife),
        };

        if (state.Agents.TryGetValue(wife, out var wifeAgent)
            && RequiredDimension.Read(wifeAgent.Dims, "disposition.conscience", $"agent '{wifeAgent.AgentId}'") >= ConscienceBoundary)
        {
            endMoves.Add(new ReleaseMove(DramaRoles.Wife, "affect.guilt", ReleaseGuiltHer, wife));
        }

        endMoves.AddRange(moves);

        if (husband is not null)
        {
            var husbandSaw = sceneOpenClock is { } opened
                ? HusbandSawEncounter(state.Facts, newFacts, husband, opened, encounterParticipants)
                : newFacts.Any(fact => NamesHusbandSeeing(fact, husband, encounterParticipants));
            if (husbandSaw)
            {
                endMoves.Add(new ReleaseMove(DramaRoles.Husband, "affect.tension", ReleaseTensionHusband, husband));
            }

            if (WasAway(locations, wife, husband))
            {
                endMoves.Add(new ReleaseMove(DramaRoles.Husband, "disposition.attentiveness", ReleaseAttentivenessHusband, husband));
            }
        }

        var detail = $"release: {wife}|{string.Join(",", involvedOthers)}:came={came.ToString().ToLowerInvariant()}";
        return new ReleaseResult(wife, involvedOthers[0], endMoves, [detail]);
    }

    /// <summary>One pair's "interrupted before the release" write.</summary>
    public sealed record UnfinishedWrite(string WifeId, string OtherId, int Scene, Fact Fact)
    {
        public string Detail => "unfinished: " + WifeId + "|" + OtherId + ":scene=" + Scene;
    }

    /// <summary>
    /// AN ENCOUNTER INTERRUPTED BEFORE THE RELEASE (§2, §4). Runs AFTER the scene boundary: for every pair whose scene
    /// closed on this step, if the pair had crossed and the scene holds no finish for them, write one <c>unfinished</c>
    /// for that scene. The fact is what lets the beats name the thing left undone; it does not gate anything.
    /// </summary>
    public static IReadOnlyList<UnfinishedWrite> MarkUnfinished(
        DramaState state,
        IReadOnlyList<Fact> newFacts,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(newFacts);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var wife = FindRole(state, DramaRoles.Wife);
        if (wife is null)
        {
            return [];
        }

        var all = new List<Fact>(state.Facts.Count + newFacts.Count);
        all.AddRange(state.Facts);
        all.AddRange(newFacts);

        var writes = new List<UnfinishedWrite>();
        foreach (var agent in state.Agents.Values)
        {
            if (!DramaRoles.IsOtherMan(agent.Role))
            {
                continue;
            }

            foreach (var close in newFacts)
            {
                if (!string.Equals(close.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                    || !TryPair(close, out var a, out var b)
                    || !IsPair(a, b, wife, agent.AgentId)
                    || SceneOf(close) is not { } scene)
                {
                    continue;
                }

                if (all.Any(fact => string.Equals(fact.FactTypeId, UnfinishedFactType, StringComparison.Ordinal)
                                    && DyadHistory.Names(fact, wife, agent.AgentId)
                                    && SceneArg(fact) == scene)
                    || all.Any(fact => string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                                       && DyadHistory.Names(fact, wife, agent.AgentId)
                                       && SceneArg(fact) == scene))
                {
                    continue;
                }

                // THE ACT MUST BELONG TO THIS SCENE, AND IT MUST BE A GENITAL ONE. A genesis history seeds
                // `sexual-contact` at step 0 (the dyad has been to bed before tonight), and a pair that has crossed is
                // written no second `sexual-contact`; so the "was there an encounter here" reading is the scene's own
                // genital `intimacy-step` (3x/5x/6a/6b+), at or after THIS scene's open. A gaze, a kiss or a clothed
                // touch in a scene does not make a closed scene an interrupted encounter (night `55779a03`).
                var sceneOpen = all.FirstOrDefault(fact =>
                    string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                    && DyadHistory.Names(fact, wife, agent.AgentId)
                    && SceneArg(fact) == scene);
                if (sceneOpen is null)
                {
                    continue;
                }

                if (!all.Any(fact =>
                        string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                        && DyadHistory.Names(fact, wife, agent.AgentId)
                        && fact.Args.TryGetValue("code", out var code)
                        && code is string codeText
                        && ContactOf(codeText) is not null
                        && fact.StepIndex >= sceneOpen.StepIndex))
                {
                    continue;
                }

                var fact = Fact(
                    nextFactId(),
                    UnfinishedFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["a"] = wife,
                        ["b"] = agent.AgentId,
                        ["scene"] = (decimal)scene,
                    },
                    clockMinute,
                    stepIndex);
                writes.Add(new UnfinishedWrite(wife, agent.AgentId, scene, fact));
            }
        }

        return writes;
    }

    /// <summary>
    /// THE GENESIS "ALREADY CROSSED" OPTION (§5): the pack's two history sources mean the pair have been to bed before
    /// tonight, so the same two facts are seeded for that one man. The trigger is the documented history rule
    /// (<see cref="DyadHistory.ImpliesHistory"/>), read per dyad, so a second man in the same cast stays uncrossed — her
    /// willingness is true, her crossing with him is not. Deterministic ids name the ordered pair, so a replay rebuilds
    /// them exactly.
    /// </summary>
    public static IReadOnlyList<Fact> GenesisFacts(GenesisSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var agents = new SortedDictionary<string, AgentSeed>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            agents[agent.AgentId] = agent;
        }

        var facts = new List<Fact>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dyad in seed.Dyads)
        {
            if (!agents.TryGetValue(dyad.A, out var first) || !agents.TryGetValue(dyad.B, out var second))
            {
                continue;
            }

            var wife = string.Equals(first.Role, DramaRoles.Wife, StringComparison.Ordinal) ? first
                : string.Equals(second.Role, DramaRoles.Wife, StringComparison.Ordinal) ? second
                : null;
            var other = DramaRoles.IsOtherMan(first.Role) ? first
                : DramaRoles.IsOtherMan(second.Role) ? second
                : null;
            if (wife is null || other is null || !DyadHistory.ImpliesHistory(dyad, other))
            {
                continue;
            }

            var key = GenesisCollections.OrderedKey(wife.AgentId, other.AgentId);
            if (!seen.Add(key))
            {
                continue;
            }

            facts.Add(Fact(
                $"genesis:sexual-contact:{key}",
                SexualContactFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = wife.AgentId,
                    ["b"] = other.AgentId,
                    ["what"] = ContactPenetrative,
                },
                clockMinute: 0,
                stepIndex: 0));
            facts.Add(Fact(
                $"genesis:crossed:{key}",
                CrossedFactType,
                new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = wife.AgentId,
                    ["b"] = other.AgentId,
                },
                clockMinute: 0,
                stepIndex: 0));
        }

        return facts;
    }

    /// <summary>True when the pair has crossed.</summary>
    public static bool HasCrossed(IReadOnlyList<Fact> facts, string wifeId, string otherId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, CrossedFactType, StringComparison.Ordinal)
                && DyadHistory.Names(fact, wifeId, otherId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The agent id in a role, or null when the cast has none (a fixture, a one-slot scenario).</summary>
    public static string? AgentForRole(DramaState state, string role) => FindRole(state, role);

    /// <summary>The first other man of the state, the release's own actor.</summary>
    public static string? FirstOther(DramaState state) => FirstOtherMan(state);

    private static bool FinishOf(Fact fact, string a, string b)
        => string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
            && TryPair(fact, out var first, out var second)
            && string.Equals(first, a, StringComparison.Ordinal)
            && string.Equals(second, b, StringComparison.Ordinal);

    private static bool MatchesEncounterOrScene(Fact fact, string encounterId, int scene)
    {
        if (fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var rawEncounter)
            && rawEncounter is string factEncounterId)
        {
            return string.Equals(factEncounterId, encounterId, StringComparison.Ordinal);
        }

        return SceneArg(fact) == scene;
    }

    private static bool HasTerminalFinishInEncounter(
        IReadOnlyList<Fact> facts,
        string wifeId,
        string otherId,
        string encounterId,
        int scene)
        => facts.Any(fact =>
            string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
            && !FinishTerminal.IsInAct(fact)
            && MatchesEncounterOrScene(fact, encounterId, scene)
            && FinishOf(fact, otherId, wifeId));

    private static (Fact OpenFact, IReadOnlySet<string> Participants) EncounterOpeningAndParticipants(
        IReadOnlyList<Fact> facts,
        string encounterId)
    {
        var openingFacts = facts.Where(fact =>
                string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
                && HasText(fact, EncounterFrame.Args.Encounter, encounterId))
            .ToList();
        if (openingFacts.Count != 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter '{encounterId}' requires exactly one scene-open fact; found {openingFacts.Count}.");
        }

        var openFact = openingFacts[0];
        var participants = new HashSet<string>(StringComparer.Ordinal);
        AddParticipants(openFact, participants);
        foreach (var joined in facts.Where(fact =>
                     string.Equals(fact.FactTypeId, ActiveEncounterRegistry.JoinedFactType, StringComparison.Ordinal)
                     && HasText(fact, EncounterFrame.Args.Encounter, encounterId)))
        {
            var agent = joined.Args.TryGetValue("agent", out var raw) ? raw as string : null;
            if (string.IsNullOrWhiteSpace(agent))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Encounter '{encounterId}' has a join fact without an agent id.");
            }

            participants.Add(agent);
        }

        return (openFact, participants);
    }

    private static void AddParticipants(Fact fact, ISet<string> participants)
    {
        foreach (var participant in ActiveEncounterRegistry.ParticipantIds(fact))
        {
            participants.Add(participant);
        }
    }

    private static bool HasText(Fact fact, string key, string expected)
        => fact.Args.TryGetValue(key, out var value)
            && value is string text
            && string.Equals(text, expected, StringComparison.Ordinal);

    private static bool IsOrgasmOf(Fact fact, string agentId)
        => (string.Equals(fact.FactTypeId, "wife-orgasm", StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, "orgasm", StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, "sexual-release", StringComparison.Ordinal))
            && TryPair(fact, out var a, out var b)
            && (string.Equals(a, agentId, StringComparison.Ordinal)
                || string.Equals(b, agentId, StringComparison.Ordinal));

    private static bool SameSceneAsThisFinish(Fact orgasm, IReadOnlyList<Fact> newFacts)
    {
        var scene = SceneArg(orgasm);
        if (scene is null)
        {
            return false;
        }

        return newFacts.Any(fact => string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                                    && SceneArg(fact) == scene);
    }

    /// <summary>
    /// The husband's "+3 tension if he saw or nearly saw". A concealed watcher records a <c>watch-response</c> on the step
    /// he responds to, and a sighting records <c>watched</c>/<c>secret-voyeur-watch</c>; any of those naming him with any
    /// participant of this encounter (this step or since this encounter's <c>scene-open</c> clock) counts.
    /// </summary>
    private static bool HusbandSawEncounter(
        IReadOnlyList<Fact> stateFacts,
        IReadOnlyList<Fact> newFacts,
        string husbandId,
        int sceneOpenClock,
        IReadOnlySet<string> participants)
        => newFacts.Any(fact => NamesHusbandSeeing(fact, husbandId, participants))
            || stateFacts.Any(fact => fact.ClockMinute >= sceneOpenClock
                && NamesHusbandSeeing(fact, husbandId, participants));

    private static bool NamesHusbandSeeing(Fact fact, string husbandId, IReadOnlySet<string> participants)
    {
        var type = fact.FactTypeId;
        if (!string.Equals(type, "watched", StringComparison.Ordinal)
            && !string.Equals(type, "secret-voyeur-watch", StringComparison.Ordinal)
            && !string.Equals(type, "watch-response", StringComparison.Ordinal)
            && !string.Equals(type, "near-discovery", StringComparison.Ordinal))
        {
            return false;
        }

        if (!TryPair(fact, out var a, out var b))
        {
            return false;
        }

        if (string.Equals(a, husbandId, StringComparison.Ordinal))
        {
            return participants.Contains(b);
        }

        if (string.Equals(b, husbandId, StringComparison.Ordinal))
        {
            return participants.Contains(a);
        }

        return false;
    }

    private static bool WasAway(IReadOnlyDictionary<string, string?> locations, string wifeId, string husbandId)
    {
        if (!locations.TryGetValue(wifeId, out var wifePlace) || string.IsNullOrWhiteSpace(wifePlace))
        {
            return false;
        }

        if (!locations.TryGetValue(husbandId, out var husbandPlace) || string.IsNullOrWhiteSpace(husbandPlace))
        {
            return false;
        }

        return !string.Equals(wifePlace, husbandPlace, StringComparison.Ordinal);
    }

    private static bool TryPair(Fact fact, out string a, out string b)
    {
        a = string.Empty;
        b = string.Empty;
        if (!fact.Args.TryGetValue("a", out var first) || first is not string one
            || !fact.Args.TryGetValue("b", out var second) || second is not string two)
        {
            return false;
        }

        a = one;
        b = two;
        return true;
    }

    private static bool IsPair(string a, string b, string wifeId, string otherId)
        => (string.Equals(a, wifeId, StringComparison.Ordinal) && string.Equals(b, otherId, StringComparison.Ordinal))
            || (string.Equals(a, otherId, StringComparison.Ordinal) && string.Equals(b, wifeId, StringComparison.Ordinal));

    private static int? SceneOf(Fact fact)
    {
        if (!fact.Args.TryGetValue("scene", out var value))
        {
            return null;
        }

        return value switch
        {
            decimal d => (int)d,
            int i => i,
            double d => (int)d,
            _ => null,
        };
    }

    private static int? SceneArg(Fact fact) => SceneOf(fact);

    private static string? FindRole(DramaState state, string role)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    private static string? FirstOtherMan(DramaState state)
    {
        foreach (var agent in state.Agents.Values)
        {
            if (DramaRoles.IsOtherMan(agent.Role))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

   /// <summary>True when the agent is one of the cast's other men.</summary>
    private static bool IsOtherMan(DramaState state, string agentId)
        => state.Agents.TryGetValue(agentId, out var agent) && DramaRoles.IsOtherMan(agent.Role);

    private static bool Exists(IReadOnlyList<Fact> facts, string factType, string wifeId, string otherId)
        => facts.Any(fact => string.Equals(fact.FactTypeId, factType, StringComparison.Ordinal)
                             && DyadHistory.Names(fact, wifeId, otherId));

    private static Fact Fact(
        string id,
        string factType,
        SortedDictionary<string, object> args,
        int clockMinute,
        int stepIndex)
        => new(
            id,
            factType,
            args,
            StateCommitter.Provenance,
            FactChannels.Backstory,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);
}
