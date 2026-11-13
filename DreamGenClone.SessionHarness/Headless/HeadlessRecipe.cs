using System.Text.Json;
using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.SessionHarness.Headless;

/// <summary>
/// The headless recipe: the scenario wiring and the accepted-genesis-equivalent starting state. The catalog entries
/// themselves are not in the recipe; they are resolved from the database scopes (<c>Global</c> and
/// <c>Scenario:&lt;scenarioId&gt;</c>). Every field is required: the loader fails fast instead of inventing a value.
/// <c>TempoId</c> is the opening beat's tempo (the orchestrator takes the first advance from the opening storylet);
/// after the first step the advance uses the previous selected storylet's declared tempo, as the real step does.
/// </summary>
public sealed record HeadlessRecipe(
    string ScenarioId,
    string SessionId,
    string TempoId,
    string TimeframeId,
    IReadOnlyList<LocationDefinition> Locations,
    decimal TendencyInfluenceCap,
    IReadOnlyDictionary<string, decimal> LocationPrivacy,
    SessionSettings Settings,
    HeadlessInitialState State);

/// <summary>One cooldown entry of the starting state (the counter only suppresses repetition, I-18).</summary>
public sealed record HeadlessCooldown(string Key, int? UntilMinute, int? UntilStep);

/// <summary>
/// A starting fact. <see cref="Args"/> is read as JSON so a recipe can carry the DATA-MODEL
/// <c>string | number</c> union without a typed wrapper per key.
/// </summary>
public sealed record HeadlessFact(
    string FactId,
    string FactTypeId,
    SortedDictionary<string, JsonElement> Args,
    string Provenance,
    string Channel,
    bool Truth,
    int ClockMinute,
    int StepIndex,
    bool IsMilestone,
    string? PlannedCheckId,
    string? EvidenceSpan);

/// <summary>
/// The accepted genesis state of a headless session, expressed without any value that the headless loop would have to
/// invent. It names the cast, so a run can never fabricate an agent (I-19, NS-8).
/// </summary>
public sealed record HeadlessInitialState(
    int StepIndex,
    int ClockMinute,
    IReadOnlyList<AgentRuntime> Agents,
    IReadOnlyList<DyadRuntime> Dyads,
    IReadOnlyList<CoupleRuntime> Couples,
    IReadOnlyList<ReasonTrack> Reasons,
    IReadOnlyList<Belief> Beliefs,
    IReadOnlyList<HeadlessFact> Facts,
    IReadOnlyList<ArcInstance> Arcs,
    IReadOnlyList<HeadlessCooldown> Cooldowns,
    string Arrangement);

/// <summary>
/// Loads and validates a headless recipe and turns its declared starting state into a <see cref="DramaState"/>. The
/// conversion is pure; the recipe is data, never a place where behavior is defaulted.
/// </summary>
public static class HeadlessRecipeLoader
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    public static HeadlessRecipe Load(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        HeadlessRecipe? recipe;
        try
        {
            recipe = JsonSerializer.Deserialize<HeadlessRecipe>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"headless recipe is not valid JSON: {ex.Message}");
        }

        if (recipe is null)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", "headless recipe is null.");
        }

        Require(recipe.ScenarioId, "scenarioId");
        Require(recipe.SessionId, "sessionId");
        Require(recipe.TempoId, "tempoId");
        Require(recipe.TimeframeId, "timeframeId");
        Require(recipe.Locations, "locations");
        Require(recipe.State, "state");
        Require(recipe.Settings, "settings");
        Require(recipe.State.Arrangement, "state.arrangement");
        Require(recipe.LocationPrivacy, "locationPrivacy");

        if (recipe.TendencyInfluenceCap < 0m || recipe.TendencyInfluenceCap > 1m)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"headless recipe field 'tendencyInfluenceCap': {recipe.TendencyInfluenceCap} is outside 0..1.");
        }

        // ARCHITECTURE-V2 section 16.1: the place map is scenario data, so a recipe declares it once and every other
        // location reference (privacy, the cast's starting presence) must resolve against it. A missing declaration
        // cannot be defaulted to "no adjacency", which would silently make every prose move unreachable.
        if (recipe.Locations.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "headless recipe field 'locations' is empty: the scenario's declared places are required.");
        }

        var declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (var location in recipe.Locations)
        {
            Require(location.Id, "locations[].id");
            if (!declared.Add(location.Id))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe declares the location '{location.Id}' more than once.");
            }
        }

        foreach (var pair in recipe.LocationPrivacy)
        {
            if (!declared.Contains(pair.Key))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe locationPrivacy names '{pair.Key}', which the recipe's 'locations' do not declare.");
            }
        }

        foreach (var agent in recipe.State.Agents)
        {
            if (agent.LocationId is not null && !declared.Contains(agent.LocationId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe agent '{agent.AgentId}' starts at '{agent.LocationId}', which the recipe's "
                    + "'locations' do not declare.");
            }
        }

        Require(recipe.State.Agents, "state.agents");
        if (recipe.State.Agents.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "headless recipe state.agents is empty: a run starts from the accepted genesis state and never invents a cast (I-19).");
        }

        Require(recipe.State.Dyads, "state.dyads");
        Require(recipe.State.Couples, "state.couples");
        Require(recipe.State.Reasons, "state.reasons");
        Require(recipe.State.Beliefs, "state.beliefs");
        Require(recipe.State.Facts, "state.facts");
        Require(recipe.State.Arcs, "state.arcs");
        Require(recipe.State.Cooldowns, "state.cooldowns");

        return recipe;
    }

    public static DramaState BuildState(HeadlessRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        var agents = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var agent in recipe.State.Agents)
        {
            Require(agent, "state.agents[]");
            Require(agent.AgentId, "state.agents[].agentId");
            Require(agent.Role, "state.agents[].role");
            Require(agent.Dims, "state.agents[].dims");
            Require(agent.Enums, "state.agents[].enums");
            Require(agent.Desires, "state.agents[].desires");
            Require(agent.Fantasies, "state.agents[].fantasies");
            Require(agent.Limits, "state.agents[].limits");
            Require(agent.Attractions, "state.agents[].attractions");
            Require(agent.TraitTags, "state.agents[].traitTags");
            if (!agents.TryAdd(agent.AgentId, agent))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe state.agents has duplicate agent '{agent.AgentId}'.");
            }
        }

        var dyads = new SortedDictionary<string, DyadRuntime>(StringComparer.Ordinal);
        foreach (var dyad in recipe.State.Dyads)
        {
            Require(dyad, "state.dyads[]");
            var key = $"{dyad.A}|{dyad.B}";
            if (!dyads.TryAdd(key, dyad))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe state.dyads has duplicate pair '{key}'.");
            }
        }

        var couples = new SortedDictionary<string, CoupleRuntime>(StringComparer.Ordinal);
        foreach (var couple in recipe.State.Couples)
        {
            Require(couple, "state.couples[]");
            var key = StateCelView.CoupleKey(couple.A, couple.B);
            if (!couples.TryAdd(key, couple))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe state.couples has duplicate pair '{key}'.");
            }
        }

        var reasons = new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal);
        foreach (var reason in recipe.State.Reasons)
        {
            Require(reason, "state.reasons[]");
            var key = $"{reason.AgentId}|{reason.ReasonId}";
            if (!reasons.TryAdd(key, reason))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe state.reasons has duplicate track '{key}'.");
            }
        }

        var beliefs = new SortedDictionary<string, Belief>(StringComparer.Ordinal);
        foreach (var belief in recipe.State.Beliefs)
        {
            Require(belief, "state.beliefs[]");
            var key = $"{belief.HolderId}|{belief.PropositionKey}";
            if (!beliefs.TryAdd(key, belief))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe state.beliefs has duplicate proposition '{key}'.");
            }
        }

        var cooldowns = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal);
        foreach (var cooldown in recipe.State.Cooldowns)
        {
            Require(cooldown, "state.cooldowns[]");
            Require(cooldown.Key, "state.cooldowns[].key");
            if (!cooldowns.TryAdd(cooldown.Key, new Cooldown(cooldown.UntilMinute, cooldown.UntilStep)))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"headless recipe state.cooldowns has duplicate key '{cooldown.Key}'.");
            }
        }

        var facts = new List<Fact>();
        foreach (var fact in recipe.State.Facts)
        {
            Require(fact, "state.facts[]");
            Require(fact.FactId, "state.facts[].factId");
            Require(fact.FactTypeId, "state.facts[].factTypeId");
            Require(fact.Provenance, "state.facts[].provenance");
            Require(fact.Channel, "state.facts[].channel");
            facts.Add(new Fact(
                fact.FactId,
                fact.FactTypeId,
                NormalizeArgs(fact),
                fact.Provenance,
                fact.Channel,
                fact.Truth,
                fact.ClockMinute,
                fact.StepIndex,
                fact.IsMilestone,
                fact.PlannedCheckId,
                fact.EvidenceSpan));
        }

        var arcs = new List<ArcInstance>(recipe.State.Arcs);

        return new DramaState(
            recipe.SessionId,
            recipe.State.StepIndex,
            new WorldClock(recipe.State.ClockMinute),
            agents,
            dyads,
            couples,
            reasons,
            beliefs,
            facts,
            arcs,
            cooldowns,
            new SortedDictionary<string, long>(StringComparer.Ordinal),
            recipe.State.Arrangement,
            null);
    }

    private static SortedDictionary<string, object> NormalizeArgs(HeadlessFact fact)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in fact.Args)
        {
            switch (pair.Value.ValueKind)
            {
                case JsonValueKind.String:
                    args[pair.Key] = pair.Value.GetString() ?? throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"headless recipe fact '{fact.FactId}' arg '{pair.Key}' is a null string.");
                    break;

                case JsonValueKind.Number:
                    args[pair.Key] = pair.Value.GetDecimal();
                    break;

                default:
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"headless recipe fact '{fact.FactId}' arg '{pair.Key}' must be a string or a number, got {pair.Value.ValueKind}.");
            }
        }

        return args;
    }

    private static void Require(object? value, string field)
    {
        if (value is null)
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"headless recipe field '{field}' is required.");
        }
    }

    private static void Require(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DramaConfigurationException("DRAMA-CFG-002", $"headless recipe field '{field}' is required.");
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
        };

        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
