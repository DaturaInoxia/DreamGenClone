using System.Globalization;
using System.Text.Json.Nodes;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Web.Domain.Scenarios;
using RolePayload = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.RoleDefinition;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-54: one scenario character offered as a Drama cast binding. <see cref="AgentId"/> is the scenario character id
/// the cast row stores; <see cref="DisplayName"/> is what the card shows (never the id). There is deliberately no
/// persona flag: the persona is a per-session choice, not an authoring property of a cast row.
/// </summary>
public sealed record ScenarioCastSeed(string AgentId, string DisplayName, string LegacyRole, bool IsBackground);

/// <summary>One selectable role: the <c>RoleDefinition.roleId</c> the cast stores and the entry title to show.</summary>
public sealed record ScenarioRoleOption(string RoleId, string Label);

/// <summary>D-151: what removing one cast member took with it — the relationship, marriage and start-presence rows that
/// named the agent. The card reports this so a cascaded removal is never silent.</summary>
public sealed record CastRemovalResult(int Pairs, int Couples, int StartPresence)
{
    /// <summary>True when anything beyond the cast row itself was removed.</summary>
    public bool RemovedAnything => Pairs > 0 || Couples > 0 || StartPresence > 0;

    /// <summary>The removed rows as one sentence fragment, e.g. <c>2 relationship rows and 1 start-presence row</c>.</summary>
    public string Describe()
    {
        var parts = new List<string>(3);
        Add(parts, Pairs, "relationship row");
        Add(parts, Couples, "marriage row");
        Add(parts, StartPresence, "start-presence row");
        return string.Join(" and ", parts);

        static void Add(List<string> parts, int count, string noun)
        {
            if (count <= 0)
            {
                return;
            }

            parts.Add(count.ToString(CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? string.Empty : "s"));
        }
    }
}

/// <summary>
/// B-170 T-S2-54 / EDITORS-S2 section 4.1: the scenario editor's Drama card model. One <c>ScenarioSetup</c> entry belongs
/// to each scenario (scope <c>Scenario:&lt;id&gt;</c>, entry id = the scenario id). When no active setup exists the card
/// starts from an authoring document seeded with the scenario's own characters (never from another scenario's content);
/// saving validates first and appends a new version through <see cref="IDramaCatalogStore.EditAsync"/>.
/// </summary>
public static class ScenarioDramaSetup
{
    /// <summary>The authored upper bound for <c>maxOtherMen</c> (1..9), sourced directly from <see cref="ScenarioCastValidator"/>.</summary>
    public static int MaximumConfiguredOtherMen => ScenarioCastValidator.MaximumConfiguredOtherMen;

    /// <summary>
    /// Live cast/capacity check against <see cref="ScenarioCastValidator.Validate"/>. Throws
    /// <see cref="DramaConfigurationException"/> (<c>DRAMA-CFG-002</c>) immediately whenever <c>maxOtherMen</c> is
    /// missing, non-integer, outside 1..9, or smaller than the cast's other-man count — even while other setup fields
    /// are still incomplete.
    /// </summary>
    public static void ValidateCast(DramaEditorModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var raw = model.GetNumberText("maxOtherMen");
        int? maxOtherMen = null;
        if (!string.IsNullOrWhiteSpace(raw))
        {
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.ScenarioSetup}', EntryId='{model.EntryId}', Field='maxOtherMen': "
                    + $"'{raw}' must be an integer between 1 and {ScenarioCastValidator.MaximumConfiguredOtherMen}; "
                    + "no capacity default is used.");
            }

            maxOtherMen = parsed;
        }

        var cast = new List<CastMember>();
        foreach (var index in model.GetRowIndexes("cast"))
        {
            var agentId = model.GetText(DramaFieldPath.Child("cast", index, "agentId"));
            var definitionId = model.GetText(DramaFieldPath.Child("cast", index, "characterDefinitionId"));
            var role = model.GetText(DramaFieldPath.Child("cast", index, "role"));
            var principal = model.GetBool(DramaFieldPath.Child("cast", index, "principal"));
            cast.Add(new CastMember(agentId, agentId, definitionId, role, CastControl.Engine, principal, []));
        }

        var probe = new ScenarioSetup(
            TimeframeId: string.Empty,
            WritingStyleId: string.Empty,
            Cast: cast,
            Pairs: [],
            Couples: [],
            Arrangement: null,
            Locations: [],
            StartPresence: [],
            OpeningStoryletIds: [],
            Tendencies: [],
            BoundaryRuleIds: [],
            SessionDefaults: null,
            SettingAnchor: string.Empty,
            MaxOtherMen: maxOtherMen);

        ScenarioCastValidator.Validate(probe, model.EntryId);
    }

    /// <summary>The catalog scope a scenario's Drama setup lives in.</summary>
    public static string Scope(string scenarioId)
    {
        if (string.IsNullOrWhiteSpace(scenarioId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='scenarioId': a scenario id is required to address its Drama setup.");
        }

        return "Scenario:" + scenarioId;
    }

    /// <summary>
    /// The scenario's characters in the order the editor lists them, with the background flag the card shows. The legacy
    /// <c>Character.IsPersona</c> flag is deliberately not read here: the session persona is chosen per session, and the
    /// scenario's <see cref="Scenario.DefaultPersonaCharacterId"/> is only a default for that choice.
    /// </summary>
    public static IReadOnlyList<ScenarioCastSeed> CastSeeds(Scenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ValidateDefaultPersona(scenario);

        var seeds = new List<ScenarioCastSeed>(scenario.Characters.Count);
        foreach (var character in scenario.Characters)
        {
            var displayName = "(unnamed character)";
            if (!string.IsNullOrWhiteSpace(character.Name))
            {
                displayName = character.Name;
            }

            var background = string.Equals(
                CharacterRoleCatalog.Normalize(character.Role),
                CharacterRoleCatalog.BackgroundCharacters,
                StringComparison.Ordinal);

            seeds.Add(new ScenarioCastSeed(character.Id, displayName, character.Role, background));
        }

        return seeds;
    }

    /// <summary>
    /// <c>Scenario.DefaultPersonaCharacterId</c> is only a default for the per-session persona choice. When it is set it
    /// must name one of the scenario's characters; a dangling id fails fast instead of vanishing from the UI.
    /// </summary>
    public static void ValidateDefaultPersona(Scenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        var defaultPersona = scenario.DefaultPersonaCharacterId;
        if (string.IsNullOrWhiteSpace(defaultPersona))
        {
            return;
        }

        foreach (var character in scenario.Characters)
        {
            if (string.Equals(character.Id, defaultPersona, StringComparison.Ordinal))
            {
                return;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Scenario='{scenario.Id}', Field='DefaultPersonaCharacterId': '{defaultPersona}' does not name a character "
            + "of this scenario, so it cannot preselect the session persona.");
    }

    /// <summary>
    /// Loads the scenario's current active setup, or starts a new authoring document seeded from the scenario's cast.
    /// More than one active setup entry in the scenario scope is a configuration error (genesis requires exactly one).
    /// </summary>
    public static async Task<DramaEditorModel> LoadAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scenario);

        var scope = Scope(scenario.Id);
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.ScenarioSetup);

        DramaCatalogEntry? current = null;
        var active = await store.QueryAsync(CatalogKinds.ScenarioSetup, scope, DramaCatalogStatus.Active, cancellationToken);
        foreach (var entry in active)
        {
            if (current is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Scenario='{scenario.Id}', Scope='{scope}': more than one active ScenarioSetup entry exists; exactly one is required.");
            }

            current = entry;
        }

        if (current is not null)
        {
            return DramaEditorModel.ForExisting(descriptor, current);
        }

        var seeds = CastSeeds(scenario);
        var payloadJson = CreateInitialPayload(seeds);

        var scenarioName = "(untitled scenario)";
        if (!string.IsNullOrWhiteSpace(scenario.Name))
        {
            scenarioName = scenario.Name;
        }

        var template = new DramaCatalogEntry(
            CatalogKinds.ScenarioSetup,
            scenario.Id,
            0,
            scope,
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.Operator,
            null,
            "Drama setup: " + scenarioName,
            "The scenario's Drama section: cast role bindings, timeline, prose style, openings, tendencies, and hard boundaries.",
            "[{\"type\":\"generated\",\"ref\":\"scenario-editor\"}]",
            payloadJson,
            ContentPackFormat.Sha256Hex(payloadJson),
            DateTime.UtcNow,
            "operator");

        var model = DramaEditorModel.ForNew(descriptor, template, scope);
        model.EntryId = scenario.Id;
        return model;
    }

    /// <summary>The active role definitions visible in <paramref name="scope"/>, by the role id a cast row stores.</summary>
    public static async Task<IReadOnlyList<ScenarioRoleOption>> RoleOptionsAsync(
        IDramaCatalogStore store,
        string scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var visible = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in await store.QueryAsync(CatalogKinds.RoleDefinition, "Global", DramaCatalogStatus.Active, cancellationToken))
        {
            visible[RoleId(entry)] = entry.Title;
        }

        if (!string.Equals(scope, "Global", StringComparison.Ordinal))
        {
            foreach (var entry in await store.QueryAsync(CatalogKinds.RoleDefinition, scope, DramaCatalogStatus.Active, cancellationToken))
            {
                visible[RoleId(entry)] = entry.Title;
            }
        }

        var options = new List<ScenarioRoleOption>(visible.Count);
        foreach (var pair in visible)
        {
            options.Add(new ScenarioRoleOption(pair.Key, pair.Value));
        }

        return options;
    }

    /// <summary>
    /// The initial authoring document: one cast row per scenario character, with background characters marked
    /// non-principal. Every row starts engine-controlled: who the player speaks for is a per-session choice, so the
    /// scenario does not bake an operator into its cast. Every list is present and empty so the document is a complete
    /// payload; the required reference fields stay empty until the operator picks them, and validation names each one.
    /// </summary>
    public static string CreateInitialPayload(IReadOnlyList<ScenarioCastSeed> cast)
    {
        ArgumentNullException.ThrowIfNull(cast);

        var castRows = new JsonArray();
        foreach (var member in cast)
        {
            castRows.Add(new JsonObject
            {
                ["agentId"] = member.AgentId,
                ["characterDefinitionId"] = string.Empty,
                ["role"] = string.Empty,
                ["control"] = CastControl.Engine.ToString(),
                ["principal"] = !member.IsBackground,
                ["statedFacts"] = new JsonArray(),
            });
        }

        var payload = new JsonObject
        {
            ["timeframeId"] = string.Empty,
            ["writingStyleId"] = string.Empty,
            // A5-02: required, like the two references above; the operator must state what and where the story is.
            ["settingAnchor"] = string.Empty,
            ["cast"] = castRows,
            ["pairs"] = new JsonArray(),
            ["couples"] = new JsonArray(),
            ["locations"] = new JsonArray(),
            ["startPresence"] = new JsonArray(),
            ["openingStoryletIds"] = new JsonArray(),
            ["tendencies"] = new JsonArray(),
            ["boundaryRuleIds"] = new JsonArray(),
        };

        return payload.ToJsonString(DramaJson.Options);
    }

    /// <summary>
    /// D-151: removes one cast member AND the rows that named them. A cast row is not the only place an agent appears:
    /// the setup's relationships, its marriages and its start presence all name agents, and a row that names an agent
    /// the setup does not cast can never be read (the payload validator refuses it and genesis cannot resolve it).
    /// Removing a character therefore has to take those rows with it, or "Remove" leaves a setup that cannot start a
    /// session while still looking saved.
    /// <para>
    /// The removal is reported, never silent: the card tells the operator exactly how many rows went with the cast
    /// member, and <see cref="CastRemovalResult.RemovedAnything"/> is what it keys that sentence on.
    /// </para>
    /// </summary>
    public static CastRemovalResult RemoveCastMember(DramaEditorModel model, int castRowIndex)
    {
        ArgumentNullException.ThrowIfNull(model);

        var agentId = model.GetText(DramaFieldPath.Child("cast", castRowIndex, "agentId"));
        if (string.IsNullOrWhiteSpace(agentId))
        {
            // A row the operator added but has not bound to a character yet names nobody: it is just a row.
            model.RemoveRow("cast", castRowIndex);
            return new CastRemovalResult(0, 0, 0);
        }

        var pairs = RemoveRowsNamingAgent(model, "pairs", agentId, "a", "b");
        var couples = RemoveRowsNamingAgent(model, "couples", agentId, "a", "b");
        var presence = RemoveRowsNamingAgent(model, "startPresence", agentId, "agentId");
        RemoveRowsNamingAgent(model, "cast", agentId, "agentId");
        return new CastRemovalResult(pairs, couples, presence);
    }

    /// <summary>
    /// Removes every row of <paramref name="listPath"/> whose <paramref name="agentFields"/> name
    /// <paramref name="agentId"/>, and returns how many rows it removed. Rows are removed from the END of the list so the
    /// earlier indexes stay valid while the loop runs.
    /// </summary>
    private static int RemoveRowsNamingAgent(
        DramaEditorModel model,
        string listPath,
        string agentId,
        params string[] agentFields)
    {
        var remove = new List<int>();
        foreach (var index in model.GetRowIndexes(listPath))
        {
            foreach (var field in agentFields)
            {
                var value = model.GetText(DramaFieldPath.Child(listPath, index, field));
                if (string.Equals(value, agentId, StringComparison.Ordinal))
                {
                    remove.Add(index);
                    break;
                }
            }
        }

        for (var i = remove.Count - 1; i >= 0; i--)
        {
            model.RemoveRow(listPath, remove[i]);
        }

        return remove.Count;
    }

    private static string RoleId(DramaCatalogEntry entry)
    {
        var payload = PayloadSchemaValidator.Validate(CatalogKinds.RoleDefinition, entry.EntryId, entry.PayloadJson);
        if (payload is RolePayload role)
        {
            return role.RoleId;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{CatalogKinds.RoleDefinition}', EntryId='{entry.EntryId}': payload is not a RoleDefinition.");
    }
}
