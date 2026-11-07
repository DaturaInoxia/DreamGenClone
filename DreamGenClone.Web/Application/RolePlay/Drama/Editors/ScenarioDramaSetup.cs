using System.Text.Json.Nodes;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Web.Domain.Scenarios;
using RolePayload = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.RoleDefinition;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-54: one scenario character offered as a Drama cast binding. <see cref="AgentId"/> is the scenario character id
/// the cast row stores; <see cref="DisplayName"/> is what the card shows (never the id).
/// </summary>
public sealed record ScenarioCastSeed(string AgentId, string DisplayName, string LegacyRole, bool IsPersona, bool IsBackground);

/// <summary>One selectable role: the <c>RoleDefinition.roleId</c> the cast stores and the entry title to show.</summary>
public sealed record ScenarioRoleOption(string RoleId, string Label);

/// <summary>
/// B-170 T-S2-54 / EDITORS-S2 section 4.1: the scenario editor's Drama card model. One <c>ScenarioSetup</c> entry belongs
/// to each scenario (scope <c>Scenario:&lt;id&gt;</c>, entry id = the scenario id). When no active setup exists the card
/// starts from an authoring document seeded with the scenario's own characters (never from another scenario's content);
/// saving validates first and appends a new version through <see cref="IDramaCatalogStore.EditAsync"/>.
/// </summary>
public static class ScenarioDramaSetup
{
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

    /// <summary>The scenario's characters in the order the editor lists them, with the persona and background flags the card shows.</summary>
    public static IReadOnlyList<ScenarioCastSeed> CastSeeds(Scenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        var seeds = new List<ScenarioCastSeed>(scenario.Characters.Count);
        foreach (var character in scenario.Characters)
        {
            var displayName = "(unnamed character)";
            if (!string.IsNullOrWhiteSpace(character.Name))
            {
                displayName = character.Name;
            }

            var persona = character.IsPersona;
            if (!persona && !string.IsNullOrWhiteSpace(scenario.DefaultPersonaCharacterId))
            {
                persona = string.Equals(character.Id, scenario.DefaultPersonaCharacterId, StringComparison.Ordinal);
            }

            var background = string.Equals(
                CharacterRoleCatalog.Normalize(character.Role),
                CharacterRoleCatalog.BackgroundCharacters,
                StringComparison.Ordinal);

            seeds.Add(new ScenarioCastSeed(character.Id, displayName, character.Role, persona, background));
        }

        return seeds;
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
    /// The initial authoring document: one cast row per scenario character, with the persona marked operator-controlled
    /// and background characters marked non-principal. Every list is present and empty so the document is a complete
    /// payload; the required reference fields stay empty until the operator picks them, and validation names each one.
    /// </summary>
    public static string CreateInitialPayload(IReadOnlyList<ScenarioCastSeed> cast)
    {
        ArgumentNullException.ThrowIfNull(cast);

        var castRows = new JsonArray();
        foreach (var member in cast)
        {
            var control = CastControl.Engine;
            if (member.IsPersona)
            {
                control = CastControl.OperatorChoice;
            }

            castRows.Add(new JsonObject
            {
                ["agentId"] = member.AgentId,
                ["characterDefinitionId"] = string.Empty,
                ["role"] = string.Empty,
                ["control"] = control.ToString(),
                ["principal"] = !member.IsBackground,
                ["statedFacts"] = new JsonArray(),
            });
        }

        var payload = new JsonObject
        {
            ["timeframeId"] = string.Empty,
            ["writingStyleId"] = string.Empty,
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
