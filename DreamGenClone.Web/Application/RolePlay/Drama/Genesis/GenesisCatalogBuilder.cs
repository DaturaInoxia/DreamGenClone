using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DomainGenesisMode = DreamGenClone.Domain.RolePlay.Drama.Genesis.GenesisSeedMode;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

/// <summary>Everything genesis reads from the pinned catalog for one scenario.</summary>
public sealed record GenesisCatalogSnapshot(
    GenesisInput Input,
    ScenarioSetup Setup,
    TimeframeProfile Timeframe,
    SessionSettings Settings);

/// <summary>
/// B-193 8.1 step 1 / B-170 DATA-MODEL 2.1: loads the scenario's current catalog entries with scope inheritance
/// (<c>Scenario:&lt;id&gt;</c> overrides <c>Global</c>), pins the resolved versions, and builds the pure
/// <see cref="GenesisInput"/>. Every missing entry is <c>DRAMA-CFG-001</c>; every invalid payload is the schema
/// validator's own diagnostic. There are no implicit defaults: the scenario setup must exist in its scenario scope and
/// the engine settings row must be <c>engine</c>.
/// </summary>
public sealed class GenesisCatalogBuilder
{
    private const string GlobalScope = "Global";
    private const string EngineSettingsId = "engine";

    private readonly IDramaCatalogStore _store;

    public GenesisCatalogBuilder(IDramaCatalogStore store)
    {
        _store = store;
    }

    /// <summary>
    /// The same pin map with every version moved to whatever is active now. A pinned catalog is authoritative, so a
    /// content fix never reaches an existing session on its own - the engine fails with DRAMA-CFG-001 version drift and
    /// names re-pinning as the operator action that resolves it. Only versions move: the seed, its facts and its
    /// diagnostics are untouched. An entry that is no longer active fails rather than being dropped, because a session
    /// cannot be re-pinned onto an entry that no longer exists.
    /// </summary>
    public async Task<SortedDictionary<string, SortedDictionary<string, int>>> RepinToActiveAsync(
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pinned);

        var repinned = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal);
        foreach (var pair in pinned)
        {
            var versions = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in pair.Value)
            {
                var current = await _store.GetCurrentAsync(pair.Key, entry.Key, cancellationToken);
                if (current is null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-001",
                        $"Session '{sessionId}' pins {pair.Key}/{entry.Key} at version {entry.Value}, but no version of "
                        + "it is active, so the session cannot be re-pinned onto it.");
                }

                versions[entry.Key] = current.Version;
            }

            repinned[pair.Key] = versions;
        }

        return repinned;
    }

    public async Task<GenesisCatalogSnapshot> LoadAsync(
        DramaSessionRecord session,
        SessionSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(settings);

        var scenarioId = session.ScenarioId;

        var setupEntries = await LoadScopedAsync(CatalogKinds.ScenarioSetup, scenarioId, cancellationToken);
        var characterEntries = await LoadScopedAsync(CatalogKinds.CharacterDefinition, scenarioId, cancellationToken);
        var presetEntries = await LoadScopedAsync(CatalogKinds.CharacterPreset, scenarioId, cancellationToken);
        var originEntries = await LoadScopedAsync(CatalogKinds.OriginType, scenarioId, cancellationToken);
        var genesisRuleEntries = await LoadScopedAsync(CatalogKinds.GenesisRule, scenarioId, cancellationToken);
        var compatibilityEntries = await LoadScopedAsync(CatalogKinds.CompatibilityRule, scenarioId, cancellationToken);
        var factTypeEntries = await LoadScopedAsync(CatalogKinds.FactType, scenarioId, cancellationToken);
        var roleEntries = await LoadScopedAsync(CatalogKinds.RoleDefinition, scenarioId, cancellationToken);
        var reasonEntries = await LoadScopedAsync(CatalogKinds.ReasonDefinition, scenarioId, cancellationToken);
        var storyletEntries = await LoadScopedAsync(CatalogKinds.Storylet, scenarioId, cancellationToken);
        var recognizerEntries = await LoadScopedAsync(CatalogKinds.ArcRecognizer, scenarioId, cancellationToken);
        var timeframeEntries = await LoadScopedAsync(CatalogKinds.TimeframeProfile, scenarioId, cancellationToken);
        var engineEntries = await LoadScopedAsync(CatalogKinds.EngineSettings, scenarioId, cancellationToken);
        // D-379/D-379B: the encounter frame's budget authority travels with the session's pin. Genesis does not read the
        // tables itself, but it must pin them so a step cannot resolve a different cell after the pack changes.
        var budgetPolicyEntries = await LoadScopedAsync(CatalogKinds.ActBudgetPolicy, scenarioId, cancellationToken);
        var budgetPacketEntries = await LoadScopedAsync(CatalogKinds.ActBudgetPolicyPacket, scenarioId, cancellationToken);
        var encounterPolicyEntries = await LoadScopedAsync(CatalogKinds.EncounterPolicy, scenarioId, cancellationToken);
        // GROK-PROSE-FIRST (2026-12-28): every verification profile travels with the session's pin, so the profile the
        // session selects keeps its pinned version stable and a mid-session switch never mutates the shared catalog.
        var policyEntries = await LoadScopedAsync(CatalogKinds.VerifierPolicy, scenarioId, cancellationToken);

        var setupEntry = FindScenarioSetup(setupEntries, scenarioId);
        var setup = string.IsNullOrWhiteSpace(session.ResolvedSetupJson)
            ? ApplySessionControls(Parse<ScenarioSetup>(CatalogKinds.ScenarioSetup, setupEntry), settings)
            : ApplySessionControls(
                JsonSerializer.Deserialize<ScenarioSetup>(session.ResolvedSetupJson, DramaJson.Options)
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has an unreadable projected ScenarioSetup snapshot."),
                settings);

        // D-527 DQ-14=A / DQ-18=A: ensure any active library CharacterDefinition, OriginType, and Character:<id>
        // BoundaryRule referenced by the session's projected cast snapshot is loaded and version-pinned into
        // PinnedCatalog (failing DRAMA-CFG-001 if a referenced entry is retired).
        await PinReferencedEntriesAsync(
            CatalogKinds.CharacterDefinition,
            setup.Cast.Select(member => member.CharacterDefinitionId),
            characterEntries,
            cancellationToken);
        await PinReferencedEntriesAsync(
            CatalogKinds.OriginType,
            setup.Pairs.Where(pair => pair.OriginTypeId is not null).Select(pair => pair.OriginTypeId!),
            originEntries,
            cancellationToken);

        var characterBoundaryScopes = new List<string>(setup.Cast.Count * 2);
        foreach (var member in setup.Cast)
        {
            characterBoundaryScopes.Add("Character:" + member.AgentId);
            characterBoundaryScopes.Add("Character:" + member.CharacterDefinitionId);
        }

        var boundaryEntries = await LoadScopedAsync(
            CatalogKinds.BoundaryRule,
            scenarioId,
            cancellationToken,
            characterBoundaryScopes);

        if (!engineEntries.TryGetValue(EngineSettingsId, out var engineEntry))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.EngineSettings}', EntryId='{EngineSettingsId}'.");
        }

        if (!timeframeEntries.TryGetValue(setup.TimeframeId, out var timeframeEntry))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.TimeframeProfile}', EntryId='{setup.TimeframeId}'.");
        }

        var characters = ParseAll<CharacterDefinition>(CatalogKinds.CharacterDefinition, characterEntries);
        var presets = ParseAll<CharacterPreset>(CatalogKinds.CharacterPreset, presetEntries);
        var originTypes = ParseAll<OriginType>(CatalogKinds.OriginType, originEntries);
        var genesisRules = ParseAll<GenesisRule>(CatalogKinds.GenesisRule, genesisRuleEntries);
        var compatibilityRules = ParseAll<CompatibilityRule>(CatalogKinds.CompatibilityRule, compatibilityEntries);
        var factTypes = ParseAll<FactType>(CatalogKinds.FactType, factTypeEntries);
        var roles = ParseAll<RoleDefinition>(CatalogKinds.RoleDefinition, roleEntries);
        var reasons = ParseAll<ReasonDefinition>(CatalogKinds.ReasonDefinition, reasonEntries);
        var storylets = ParseAll<Storylet>(CatalogKinds.Storylet, storyletEntries);
        var recognizers = ParseAll<ArcRecognizer>(CatalogKinds.ArcRecognizer, recognizerEntries);
        var engine = Parse<EngineSettings>(CatalogKinds.EngineSettings, engineEntry);
        var timeframe = Parse<TimeframeProfile>(CatalogKinds.TimeframeProfile, timeframeEntry);

        var boundRoles = CollectBoundRoles(storylets, recognizers);
        var pinned = BuildPinned(
            (CatalogKinds.ScenarioSetup, setupEntries),
            (CatalogKinds.CharacterDefinition, characterEntries),
            (CatalogKinds.CharacterPreset, presetEntries),
            (CatalogKinds.OriginType, originEntries),
            (CatalogKinds.BoundaryRule, boundaryEntries),
            (CatalogKinds.GenesisRule, genesisRuleEntries),
            (CatalogKinds.CompatibilityRule, compatibilityEntries),
            (CatalogKinds.FactType, factTypeEntries),
            (CatalogKinds.RoleDefinition, roleEntries),
            (CatalogKinds.ReasonDefinition, reasonEntries),
            (CatalogKinds.Storylet, storyletEntries),
            (CatalogKinds.ArcRecognizer, recognizerEntries),
            (CatalogKinds.TimeframeProfile, timeframeEntries),
            (CatalogKinds.EngineSettings, engineEntries),
            (CatalogKinds.ActBudgetPolicy, budgetPolicyEntries),
            (CatalogKinds.ActBudgetPolicyPacket, budgetPacketEntries),
            (CatalogKinds.EncounterPolicy, encounterPolicyEntries),
            (CatalogKinds.VerifierPolicy, policyEntries));

        var input = new GenesisInput(
            session.SessionId,
            session.ScenarioId,
            setupEntry.Version,
            pinned,
            session.SeedValue,
            MapMode(settings.GenesisMode),
            setup,
            settings,
            characters,
            presets,
            originTypes,
            genesisRules,
            compatibilityRules,
            factTypes,
            roles,
            reasons,
            engine,
            boundRoles);

        return new GenesisCatalogSnapshot(input, setup, timeframe, settings);
    }

    /// <summary>
    /// The session's persona is the authority for control, not the scenario's stored cast flag. Genesis builds the
    /// agents from <see cref="ScenarioSetup.Cast"/>, so the setup it sees is the pinned payload with each member's
    /// control replaced by the session settings' <c>Operator</c>/<c>Engine</c> value. The catalog entry itself is not
    /// modified (pinning stays intact); only this in-memory view is. The persona was chosen at session creation and is
    /// already encoded in <see cref="SessionSettings.AgentControl"/>; a cast agent the session does not know about is a
    /// configuration failure rather than a silent engine default.
    /// </summary>
    private static ScenarioSetup ApplySessionControls(ScenarioSetup setup, SessionSettings settings)
    {
        var cast = new List<CastMember>(setup.Cast.Count);
        foreach (var member in setup.Cast)
        {
            if (settings.AgentControl is null || !settings.AgentControl.TryGetValue(member.AgentId, out var control))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.ScenarioSetup}', Field='cast', AgentId='{member.AgentId}': the session "
                    + "settings have no control for this agent, so the session persona cannot be the authority.");
            }

            cast.Add(member with
            {
                Control = control switch
                {
                    AgentControl.Operator => CastControl.OperatorChoice,
                    AgentControl.Engine => CastControl.Engine,
                    _ => throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Session settings agentControl for agent '{member.AgentId}' is invalid: '{control}'."),
                },
            });
        }

        return setup with { Cast = cast };
    }

    private async Task PinReferencedEntriesAsync(
        string kind,
        IEnumerable<string> entryIds,
        SortedDictionary<string, DramaCatalogEntry> target,
        CancellationToken cancellationToken)
    {
        foreach (var entryId in entryIds)
        {
            if (string.IsNullOrWhiteSpace(entryId) || target.ContainsKey(entryId))
            {
                continue;
            }

            var current = await _store.GetCurrentAsync(kind, entryId, cancellationToken);
            if (current is null)
            {
                continue;
            }

            if (current.Status != DramaCatalogStatus.Active)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Referenced catalog entry is inactive: Kind='{kind}', EntryId='{entryId}', Status='{current.Status}'.");
            }

            target[current.EntryId] = current;
        }
    }

    private async Task<SortedDictionary<string, DramaCatalogEntry>> LoadScopedAsync(
        string kind,
        string scenarioId,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? extraScopes = null)
    {
        var result = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);

        var global = await _store.QueryAsync(kind, GlobalScope, DramaCatalogStatus.Active, cancellationToken);
        foreach (var entry in global)
        {
            if (!result.ContainsKey(entry.EntryId))
            {
                result[entry.EntryId] = entry;
            }
        }

        var scenario = await _store.QueryAsync(kind, "Scenario:" + scenarioId, DramaCatalogStatus.Active, cancellationToken);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in scenario)
        {
            if (!seen.Add(entry.EntryId))
            {
                continue;
            }

            result[entry.EntryId] = entry;
        }

        if (extraScopes is not null)
        {
            foreach (var scope in extraScopes)
            {
                var scoped = await _store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken);
                foreach (var entry in scoped)
                {
                    result[entry.EntryId] = entry;
                }
            }
        }

        return result;
    }

    private static DramaCatalogEntry FindScenarioSetup(
        SortedDictionary<string, DramaCatalogEntry> entries,
        string scenarioId)
    {
        var scope = "Scenario:" + scenarioId;
        DramaCatalogEntry? found = null;
        foreach (var entry in entries.Values)
        {
            if (!string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                continue;
            }

            if (found is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Scenario '{scenarioId}' has more than one active ScenarioSetup entry; exactly one is required.");
            }

            found = entry;
        }

        if (found is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.ScenarioSetup}', Scope='{scope}'.");
        }

        return found;
    }

    private static SortedDictionary<string, T> ParseAll<T>(
        string kind,
        SortedDictionary<string, DramaCatalogEntry> entries)
        where T : class
    {
        var result = new SortedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            if (!result.TryAdd(entry.EntryId, Parse<T>(kind, entry)))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Catalog kind '{kind}' has duplicate entry '{entry.EntryId}'.");
            }
        }

        return result;
    }

    private static T Parse<T>(string kind, DramaCatalogEntry entry)
        where T : class
    {
        var payload = PayloadSchemaValidator.Validate(kind, entry.EntryId, entry.PayloadJson);
        if (payload is T typed)
        {
            return typed;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{kind}', EntryId='{entry.EntryId}': payload is not a {typeof(T).Name}.");
    }

    private static IReadOnlyList<string> CollectBoundRoles(
        SortedDictionary<string, Storylet> storylets,
        SortedDictionary<string, ArcRecognizer> recognizers)
    {
        var roles = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var storylet in storylets.Values)
        {
            if (storylet.Initiator.Role is not null)
            {
                roles.Add(storylet.Initiator.Role);
            }

            foreach (var role in storylet.Roles)
            {
                roles.Add(role.Name);
            }
        }

        foreach (var recognizer in recognizers.Values)
        {
            foreach (var role in recognizer.Roles)
            {
                roles.Add(role.Name);
            }
        }

        return roles.ToList();
    }

    private static SortedDictionary<string, SortedDictionary<string, int>> BuildPinned(
        params (string Kind, SortedDictionary<string, DramaCatalogEntry> Entries)[] kinds)
    {
        var pinned = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal);
        foreach (var kind in kinds)
        {
            var inner = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in kind.Entries)
            {
                inner[entry.Key] = entry.Value.Version;
            }

            pinned[kind.Kind] = inner;
        }

        return pinned;
    }

    private static DomainGenesisMode MapMode(GenesisMode mode)
    {
        return mode switch
        {
            GenesisMode.AutoAccept => DomainGenesisMode.AutoAccept,
            GenesisMode.Review => DomainGenesisMode.Review,
            _ => throw new DramaConfigurationException("DRAMA-CFG-002", $"Unknown genesis mode '{mode}'."),
        };
    }
}

