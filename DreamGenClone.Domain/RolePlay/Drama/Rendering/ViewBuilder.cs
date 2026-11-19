using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>One other agent at the view's location (ARCHITECTURE-V2 section 12.2 "present agents").</summary>
public sealed record PresentAgent(string AgentId, string DisplayName, string Role);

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
    IReadOnlyList<AgentIntention> Intentions);

/// <summary>One relevant belief of the view's holder (DATA-MODEL 4.3 <c>Belief</c>).</summary>
public sealed record BeliefView(
    string PropositionKey,
    bool BelievedValue,
    decimal Confidence,
    int Level,
    string? AboutAgentId,
    string Pretence,
    string? SourceFactId);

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
/// the facts it perceives in the configured history window, the other agents present at its location, and its own
/// beliefs. It never carries another agent's private or unnoticed covert material.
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
    int StepIndex);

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
    IReadOnlyList<string>? ArrivedAgentIds = null);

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

            views.Add(BuildView(request, position, agent, windowFacts, stepFactIds, covertActors, noticedObservers, castNames, factHints));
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
        IReadOnlyDictionary<string, string> factHints)
    {
        var history = new List<ViewSegment>();
        int? lastStep = null;
        foreach (var fact in windowFacts)
        {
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
        var present = new List<PresentAgent>();
        foreach (var pair in request.State.Agents)
        {
            if (string.Equals(pair.Key, agent.AgentId, StringComparison.Ordinal))
            {
                continue;
            }

            var inScene = string.Equals(pair.Value.LocationId, request.SceneLocationId, StringComparison.Ordinal)
                || IsRenderingPosition(request, pair.Key)
                || (request.ArrivedAgentIds is not null
                    && request.ArrivedAgentIds.Contains(pair.Key, StringComparer.Ordinal));
            if (inScene)
            {
                present.Add(new PresentAgent(pair.Value.AgentId, pair.Value.DisplayName, pair.Value.Role));
            }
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
                belief.SourceFactId));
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
            intentions);

        return new ActorView(
            agent.AgentId,
            position.Control,
            frame,
            request.SceneLocationId,
            present,
            history,
            beliefs,
            castNames,
            factHints,
            request.Setup,
            request.State.StepIndex);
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
