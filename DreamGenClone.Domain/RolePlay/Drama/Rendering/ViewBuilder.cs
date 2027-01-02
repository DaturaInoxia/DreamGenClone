using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>One other agent at the view's location (ARCHITECTURE-V2 section 12.2 "present agents").</summary>
public sealed record PresentAgent(string AgentId, string DisplayName, string Role, bool BodyExposed = false);

/// <summary>
/// ARCHITECTURE-V2 section 12.2 "self frame": the part of an agent's own state a view carries — needs, affect,
/// dispositions, desires, fantasies, limits, attractions, trait tags, and the intentions derived from that state at this
/// step. It is a snapshot: the dictionaries and lists are copies, so a view can never mutate the committed state.
/// </summary>
public sealed record ActorFrame(
    string AgentId,
    string Role,
    string DisplayName,
    string? CharacterDefinitionId,
    string? Voice,
    SortedDictionary<string, decimal> Dims,
    SortedDictionary<string, string> Enums,
    IReadOnlyList<string> Desires,
    IReadOnlyList<string> Fantasies,
    IReadOnlyList<Limit> Limits,
    IReadOnlyList<string> Attractions,
    IReadOnlyList<string> TraitTags,
    IReadOnlyList<AgentIntention> Intentions,
    /// <summary>
    /// B-193 section 8.2: the agent's selected preset lines for this session (personality, sexual self, and circumstance
    /// where one exists), each "label (preset id): description". They are the operator's genesis choice, carried in the
    /// view so the SELF prompt can state who the character is instead of only the numbers that were sampled from it.
    /// Empty only for a caller that builds a view without a genesis seed (unit tests).
    /// </summary>
    IReadOnlyList<string> Preset,
    /// <summary>
    /// D-135 section 3.5: what this character is wearing right now, folded from the session's garment facts (empty when
    /// the state records no garment — a documented absence, so the prompt writes no clothing line and invents none).
    /// </summary>
    IReadOnlyList<WornGarment>? Wardrobe = null);

/// <summary>One relevant belief of the view's holder (DATA-MODEL 4.3 <c>Belief</c>, D-514 optional concrete evidence).</summary>
public sealed record BeliefView(
    string PropositionKey,
    bool BelievedValue,
    decimal Confidence,
    int Level,
    string? AboutAgentId,
    string Pretence,
    string? SourceFactId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Evidence = null);

/// <summary>
/// One entry of a view's perceived interaction history. Facts are ordered by step and clock; a
/// <see cref="ViewClockMarker"/> is inserted whenever the history advances to a later step, so a gap in the window
/// renders as an explicit clock marker (ARCHITECTURE-V2 section 12.2).
/// </summary>
public abstract record ViewSegment;

/// <summary>One fact the holder perceives, in the holder's channel (public, its own covert action, or private/own).</summary>
public sealed record ViewFactSegment(Fact Fact) : ViewSegment;

/// <summary>The clock position between two steps that both have perceived facts.</summary>
public sealed record ViewClockMarker(int ClockMinute, int StepIndex) : ViewSegment;

/// <summary>
/// ARCHITECTURE-V2 section 9 <c>ActorView</c>: one rendering position's view. It carries that agent's own state slice,
/// the facts it perceives in the configured history window, the other agents present at its location, its own
/// beliefs, and its BELIEVED PRESENCE (where it thinks every other agent is, derived at read time by
/// <see cref="BelievedPresenceBuilder"/> — never stored, never the truth unless it saw it).
/// </summary>
public sealed record ActorView(
    string AgentId,
    AgentControl Control,
    ActorFrame Self,
    string? LocationId,
    IReadOnlyList<PresentAgent> Present,
    IReadOnlyList<ViewSegment> PerceivedHistory,
    IReadOnlyList<BeliefView> Beliefs,
    IReadOnlyDictionary<string, string> CastNames,
    IReadOnlyDictionary<string, string> FactHints,
    ScenarioSetup Setup,
    int StepIndex,
    IReadOnlyList<BelievedPresence> BelievedPresence);

/// <summary>
/// The inputs of one view build (ARCHITECTURE-V2 section 7 stage 5).
/// <para>
/// <see cref="StepFacts"/> are the facts of the step being folded into the views (already committed, or being committed
/// by the same step). They are de-duplicated against <see cref="State"/>'s facts by <c>FactId</c>, so a caller that
/// passes the head state plus the just-committed facts does not see them twice.
/// </para>
/// <para>
/// <see cref="SceneLocationId"/> is the step's scene location, exactly as the state committer uses it: a public fact is
/// attributed to that location because <see cref="Fact"/> does not persist a location of its own (DATA-MODEL 6.3).
/// It is also the place every view is built for: the beat commits in this place after any declared movement, so a view
/// must describe it even when the pre-commit state still holds an arriving character at the place he left.
/// </para>
/// <para>
/// <see cref="ArrivedAgentIds"/> are the agents the plan's own declared movement brings into the scene. The movement
/// commits with the beat, so they are present for the beat's views even though the pre-commit state still places them
/// at their old location; the state updates when the step commits, after verification.
/// </para>
/// </summary>
public sealed record ViewRequest(
    DramaState State,
    IReadOnlyList<PositionPlan> Positions,
    IReadOnlyList<Fact> StepFacts,
    IReadOnlyList<ResolvedNoticing> Noticing,
    IReadOnlyDictionary<string, string> Bindings,
    IReadOnlyList<CovertAction> CovertActions,
    IntentionsSnapshot Intentions,
    string SceneLocationId,
    HistoryWindow Window,
    IReadOnlyDictionary<string, string> Voices,
    IReadOnlyList<FactTypeEntry> FactTypes,
    ScenarioSetup Setup,
    IReadOnlyList<string>? ArrivedAgentIds = null,
    int? BeatIndex = null,
    /// <summary>
    /// B-193 section 8.2: agent id to its selected-preset lines, from the accepted genesis seed and the pinned
    /// <c>CharacterPreset</c> entries. The operator path (the step orchestrator) always supplies it; a caller with no
    /// genesis seed (unit tests, view-building fixtures) leaves it null and the frame carries no preset lines.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>>? PresetNotes = null);

/// <summary>
/// B-170 T-S2-34 / ARCHITECTURE-V2 sections 12.1-12.2: builds one <see cref="ActorView"/> per rendering position from
/// the committed state, the step's facts, the resolved noticing results, and the step's role bindings. Pure and
/// deterministic: no I/O, no clock, no randomness, no id generation.
/// <para>
/// Perception rules (ARCHITECTURE-V2 section 12.1):
/// <list type="bullet">
/// <item><b>Public</b>: an agent perceives it when the agent is at the step's scene location.</item>
/// <item><b>Covert</b>: for a fact of the current step, only the covert action's actors (from the role bindings) and the
/// observers whose noticing check succeeded perceive it. A covert fact of an earlier step (which has no persisted
/// perceiver list) is visible to the agents its args name; otherwise it stays invisible — the conservative direction.
/// </item>
/// <item><b>Private</b> and <b>Backstory</b>: only the agents the fact's args name (its own).</item>
/// </list>
/// <see cref="Fact"/> persists neither a location nor a perceiver list (DATA-MODEL 6.3), so public perception uses the
/// step's scene location (exactly as <c>StateCommitter</c> does) and current-step covert perception is step-scoped: an
/// agent that authored or noticed any covert action of the step perceives the step's covert facts. The history window
/// is the intersection of the last N steps and the last M simulated hours (the smaller wins), per B-173 /
/// ARCHITECTURE-V2 section 12.2.
/// </para>
/// </summary>
public static class ViewBuilder
{
    public static IReadOnlyList<ActorView> Build(ViewRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.State);
        ArgumentNullException.ThrowIfNull(request.Positions);
        ArgumentNullException.ThrowIfNull(request.StepFacts);
        ArgumentNullException.ThrowIfNull(request.Noticing);
        ArgumentNullException.ThrowIfNull(request.Bindings);
        ArgumentNullException.ThrowIfNull(request.CovertActions);
        ArgumentNullException.ThrowIfNull(request.Intentions);
        ArgumentNullException.ThrowIfNull(request.Window);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SceneLocationId);

        var stepFactIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in request.StepFacts)
        {
            stepFactIds.Add(fact.FactId);
        }

        var covertActors = CovertActors(request);
        var noticedObservers = NoticedObservers(request.Noticing);

        // D-135 section 3.5: the wardrobe each character is wearing as this step's render begins. It folds the committed
        // facts (this step's garment facts do not exist until its prose is extracted), so the prompt can never be told
        // about clothing the state has not recorded.
        var wardrobe = WardrobeStateFold.Build(request.State.Facts, request.Setup);

        var anchorStep = request.State.StepIndex;
        var anchorClock = request.State.Clock.Minute;
        foreach (var fact in request.StepFacts)
        {
            if (fact.StepIndex > anchorStep)
            {
                anchorStep = fact.StepIndex;
            }

            if (fact.ClockMinute > anchorClock)
            {
                anchorClock = fact.ClockMinute;
            }
        }

        var windowFacts = WindowFacts(request, anchorStep, anchorClock);

        // The beat the views are composed FOR. Views are built before the step commits, so the committed state's
        // StepIndex is the previous beat and the beat being rendered is the next one; an explicit BeatIndex lets a
        // replay/inspection caller ask for the committed beat itself. The index is what the belief decay counts in
        // COMMITTED BEATS (never the clock).
        int beatIndex;
        if (request.BeatIndex is { } requestedBeat)
        {
            beatIndex = requestedBeat;
        }
        else
        {
            beatIndex = request.State.StepIndex + 1;
        }

        var concealment = ConcealmentState.InForce(request.State, beatIndex);

        var castNames = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var agent in request.State.Agents.Values)
        {
            castNames[agent.AgentId] = agent.DisplayName;
        }

        var factHints = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in request.FactTypes)
        {
            factHints[entry.Id] = entry.Payload.ExtractionHint;
        }

        var views = new List<ActorView>(request.Positions.Count);
        foreach (var position in request.Positions)
        {
            if (!request.State.Agents.TryGetValue(position.AgentId, out var agent))
            {
                throw RuntimeError($"position agent '{position.AgentId}' is not in the state.");
            }

            views.Add(BuildView(
                request,
                position,
                agent,
                windowFacts,
                stepFactIds,
                covertActors,
                noticedObservers,
                castNames,
                factHints,
                concealment,
                beatIndex,
                wardrobe));
        }

        return views;
    }

    private static ActorView BuildView(
        ViewRequest request,
        PositionPlan position,
        AgentRuntime agent,
        IReadOnlyList<Fact> windowFacts,
        IReadOnlySet<string> stepFactIds,
        IReadOnlySet<string> covertActors,
        IReadOnlySet<string> noticedObservers,
        IReadOnlyDictionary<string, string> castNames,
        IReadOnlyDictionary<string, string> factHints,
        ConcealmentState concealment,
        int beatIndex,
        IReadOnlyDictionary<string, CharacterWardrobe> wardrobe)
    {
        var history = new List<ViewSegment>();
        int? lastStep = null;
        foreach (var fact in windowFacts)
        {
            // A sighting is engine bookkeeping, not prose: the character perceives it, but it is rendered as a BELIEF
            // below ("you believe Ken is in the living room; you have not seen him for four beats"), not as another
            // history line. Leaving it in the history would flood the window with one line per co-located pair per beat
            // and push the beat's actual events out of it.
            if (string.Equals(fact.FactTypeId, SightingWriter.SeenFactType, StringComparison.Ordinal))
            {
                continue;
            }

            // COHESION STAGE 1: the scene thread's facts are engine bookkeeping for SELECTION, not events a character
            // perceives. They carry the participants' ids (a Private fact), so without this skip every participant's
            // history would gain a "thread-start — \"humiliation\"" line every beat — prompt noise that says nothing the
            // prose should stage.
            if (DreamGenClone.Domain.RolePlay.Drama.Director.SceneThread.IsThreadFactType(fact.FactTypeId))
            {
                continue;
            }

            if (!Perceives(request, fact, agent, stepFactIds, covertActors, noticedObservers))
            {
                continue;
            }

            if (lastStep is not null && lastStep.Value != fact.StepIndex)
            {
                history.Add(new ViewClockMarker(fact.ClockMinute, fact.StepIndex));
            }

            history.Add(new ViewFactSegment(fact));
            lastStep = fact.StepIndex;
        }

        // The view is built for the place the BEAT commits in, not the place the pre-commit state still has the agent
        // at. A plan that moves/relocates characters records that movement as committed with the beat, and the state
        // applies it after verification; reading only agent.LocationId here left an arrived character's prompt in the
        // room he had left ("Location: guest-room / Present: no one else") while the scene he was rendered in was the
        // living-room party. Measured live in session 0ebe1b6b, step 3.
        //
        // STEP 2 (2026-11-23): the same effective presence is what the BELIEF table must be built from. An agent the beat
        // brings into the scene (a rendering position, an arrival, a move_to, an arena's arrival or a relocation) is
        // there for this beat's views, so the belief table's `sight` branch must see it — otherwise a character the beat
        // has just moved is "last known" somewhere else, which is exactly the measured step-17 refusal (session
        // 5e590e3d: Ken moved into the hallway with the beat, believed at the game room seven beats earlier).
        string viewLocationId;
        var explicitArrivals = request.ArrivedAgentIds is not null;
        if (explicitArrivals
            && position.Kind == PositionKind.Scene
            && !string.Equals(agent.LocationId, request.SceneLocationId, StringComparison.Ordinal)
            && !request.ArrivedAgentIds!.Contains(agent.AgentId, StringComparer.Ordinal))
        {
            // D-641: an off-room not-together Scene position (neither at SceneLocationId nor moved there by
            // ArrivedAgentIds) stays in its actual committed room rather than being projected into SceneLocationId.
            viewLocationId = agent.LocationId;
        }
        else
        {
            viewLocationId = request.SceneLocationId;
        }

        var scenePresent = new HashSet<string>(StringComparer.Ordinal)
        {
            agent.AgentId,
        };
        var present = new List<PresentAgent>();
        foreach (var pair in request.State.Agents)
        {
            if (string.Equals(pair.Key, agent.AgentId, StringComparison.Ordinal))
            {
                continue;
            }

            bool inScene;
            if (explicitArrivals)
            {
                if (string.Equals(viewLocationId, request.SceneLocationId, StringComparison.Ordinal))
                {
                    inScene = string.Equals(pair.Value.LocationId, request.SceneLocationId, StringComparison.Ordinal)
                        || request.ArrivedAgentIds!.Contains(pair.Key, StringComparer.Ordinal);
                }
                else
                {
                    inScene = string.Equals(pair.Value.LocationId, viewLocationId, StringComparison.Ordinal)
                        && !request.ArrivedAgentIds!.Contains(pair.Key, StringComparer.Ordinal);
                }
            }
            else
            {
                inScene = string.Equals(pair.Value.LocationId, request.SceneLocationId, StringComparison.Ordinal)
                    || IsRenderingPosition(request, pair.Key);
            }
            if (!inScene)
            {
                continue;
            }

            // Concealment is observer-relative: an agent hidden under a cover is not in this view's present list unless
            // the observer is hidden with them. This is what keeps a concealed watcher out of the pair's brief while the
            // watcher's own prompt still carries the pair (they can see the room they are watching).
            if (!concealment.Perceives(agent.AgentId, pair.Key))
            {
                continue;
            }

            scenePresent.Add(pair.Key);
            present.Add(new PresentAgent(
                pair.Value.AgentId,
                pair.Value.DisplayName,
                pair.Value.Role,
                // D-172: the body is the perception's business. An agent's genitals are known to the viewer only
                // when the recorded wardrobe exposes them (the man's cock out, the woman's cunt bare); a clothed
                // body stays out of another character's BODIES until the scene shows it.
                BodyExposed: WardrobeExposure.BodyExposed(
                    WardrobeStateFold.For(wardrobe, pair.Value.AgentId),
                    string.Equals(pair.Value.Role, "wife", StringComparison.Ordinal))));
        }

        var beliefs = new List<BeliefView>();
        foreach (var pair in request.State.Beliefs)
        {
            var belief = pair.Value;
            if (!string.Equals(belief.HolderId, agent.AgentId, StringComparison.Ordinal))
            {
                continue;
            }

            beliefs.Add(new BeliefView(
                belief.PropositionKey,
                belief.BelievedValue,
                belief.Confidence,
                belief.Level,
                belief.AboutAgentId,
                belief.Pretence,
                belief.SourceFactId,
                belief.Evidence));
        }

        var intentions = new List<AgentIntention>();
        foreach (var intention in request.Intentions.Intentions)
        {
            if (string.Equals(intention.AgentId, agent.AgentId, StringComparison.Ordinal))
            {
                intentions.Add(intention);
            }
        }

        var frame = new ActorFrame(
            agent.AgentId,
            agent.Role,
            agent.DisplayName,
            agent.CharacterDefinitionId,
            Voice(agent.CharacterDefinitionId, request.Voices),
            new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal),
            new SortedDictionary<string, string>(agent.Enums, StringComparer.Ordinal),
            new List<string>(agent.Desires),
            new List<string>(agent.Fantasies),
            new List<Limit>(agent.Limits),
            new List<string>(agent.Attractions),
            new List<string>(agent.TraitTags),
            intentions,
            PresetLines(request, agent.AgentId),
            WardrobeStateFold.For(wardrobe, agent.AgentId).Articles);

        return new ActorView(
            agent.AgentId,
            position.Control,
            frame,
            viewLocationId,
            present,
            history,
            beliefs,
            castNames,
            factHints,
            request.Setup,
            request.State.StepIndex,
            BelievedPresenceBuilder.For(
                request.State,
                viewLocationId,
                agent.AgentId,
                beatIndex,
                concealment,
                scenePresent));
    }

    /// <summary>
    /// The selected-preset lines for one view. A request that supplies preset notes is authoritative: every rendering
    /// agent carries its genesis selection, so a missing agent is a configuration error, not an empty section (B-193
    /// section 8.2). A request with no notes (a fixture with no genesis seed) yields no lines.
    /// </summary>
    private static IReadOnlyList<string> PresetLines(ViewRequest request, string agentId)
    {
        if (request.PresetNotes is not { } notes)
        {
            return [];
        }

        if (!notes.TryGetValue(agentId, out var lines))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"The view for agent '{agentId}' has no selected-preset note, but the request supplies preset notes. "
                + "Every rendering agent carries its genesis preset selection (B-193 section 8.2).");
        }

        return lines;
    }

    /// <summary>
    /// The facts inside the B-173 window, de-duplicated by <c>FactId</c> and ordered by step, clock, and original
    /// append order. The window is the intersection of the step bound and the hour bound (the smaller of the two).
    /// </summary>
    private static IReadOnlyList<Fact> WindowFacts(ViewRequest request, int anchorStep, int anchorClock)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var all = new List<(Fact Fact, int Order)>();
        foreach (var fact in request.State.Facts)
        {
            if (seen.Add(fact.FactId))
            {
                all.Add((fact, all.Count));
            }
        }

        foreach (var fact in request.StepFacts)
        {
            if (seen.Add(fact.FactId))
            {
                all.Add((fact, all.Count));
            }
        }

        var minStep = anchorStep - request.Window.Steps + 1;
        var minClock = anchorClock - (request.Window.Hours * 60);

        var windowed = new List<(Fact Fact, int Order)>();
        foreach (var entry in all)
        {
            if (entry.Fact.StepIndex < minStep || entry.Fact.ClockMinute < minClock)
            {
                continue;
            }

            windowed.Add(entry);
        }

        windowed.Sort(CompareWindowEntries);

        var facts = new List<Fact>(windowed.Count);
        foreach (var entry in windowed)
        {
            facts.Add(entry.Fact);
        }

        return facts;
    }

    private static int CompareWindowEntries((Fact Fact, int Order) left, (Fact Fact, int Order) right)
    {
        var step = left.Fact.StepIndex.CompareTo(right.Fact.StepIndex);
        if (step != 0)
        {
            return step;
        }

        var clock = left.Fact.ClockMinute.CompareTo(right.Fact.ClockMinute);
        return clock != 0 ? clock : left.Order.CompareTo(right.Order);
    }

    private static IReadOnlySet<string> CovertActors(ViewRequest request)
    {
        var actors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in request.CovertActions)
        {
            if (!request.Bindings.TryGetValue(action.ActorRole, out var actor))
            {
                throw ConfigError(
                    $"covert action '{action.Id}' names actor role '{action.ActorRole}', which the step's role bindings do not bind.");
            }

            actors.Add(actor);
        }

        return actors;
    }

    private static IReadOnlySet<string> NoticedObservers(IReadOnlyList<ResolvedNoticing> noticing)
    {
        var observers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var resolution in noticing)
        {
            if (resolution.Noticed)
            {
                observers.Add(resolution.ObserverAgentId);
            }
        }

        return observers;
    }

    /// <summary>
    /// The character's authored voice from its definition, or null when the definition authors none. The editor descriptor
    /// says "the renderer reads it with the selected presets"; until now nothing did, so every character in every beat came
    /// out in the same register.
    /// </summary>
    private static string? Voice(string? characterDefinitionId, IReadOnlyDictionary<string, string> voices)
    {
        if (characterDefinitionId is not null && voices.TryGetValue(characterDefinitionId, out var voice))
        {
            return voice;
        }

        return null;
    }

    private static bool IsRenderingPosition(ViewRequest request, string agentId)
    {
        foreach (var position in request.Positions)
        {
            if (string.Equals(position.AgentId, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Perceives(
        ViewRequest request,
        Fact fact,
        AgentRuntime agent,
        IReadOnlySet<string> stepFactIds,
        IReadOnlySet<string> covertActors,
        IReadOnlySet<string> noticedObservers)
    {
        switch (fact.Channel)
        {
            case FactChannels.Public:
                return string.Equals(agent.LocationId, request.SceneLocationId, StringComparison.Ordinal);

            case FactChannels.Covert:
                if (stepFactIds.Contains(fact.FactId))
                {
                    return covertActors.Contains(agent.AgentId) || noticedObservers.Contains(agent.AgentId);
                }

                return ArgsNameAgent(fact, agent.AgentId);

            case FactChannels.Private:
            case FactChannels.Backstory:
                // D-621 Slice 1: witness records are the husband's own perception, never the wife's or the other man's,
                // even though the fact names the pair as b/c. The holder is `a`; D-604 Workstream A still leaks Public
                // facts, so these records stay Private/Backstory and are scoped here until that workstream lands.
                if (string.Equals(fact.FactTypeId, "witness-response", StringComparison.Ordinal)
                    || string.Equals(fact.FactTypeId, "observed-interaction", StringComparison.Ordinal))
                {
                    return fact.Args.TryGetValue("a", out var witnessHolder)
                        && witnessHolder is string holder
                        && string.Equals(holder, agent.AgentId, StringComparison.Ordinal);
                }

                return ArgsNameAgent(fact, agent.AgentId);

            default:
                throw ConfigError($"fact '{fact.FactId}' carries unknown channel '{fact.Channel}' (ARCHITECTURE-V2 section 12.1).");
        }
    }

    private static bool ArgsNameAgent(Fact fact, string agentId)
    {
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value && string.Equals(value, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static DramaConfigurationException RuntimeError(string message) => new("DRAMA-CEL-003", message);

    private static DramaConfigurationException ConfigError(string message) => new("DRAMA-CFG-002", message);
}
