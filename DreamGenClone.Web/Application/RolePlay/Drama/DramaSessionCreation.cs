using System.Security.Cryptography;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;

namespace DreamGenClone.Web.Application.RolePlay.Drama;

/// <summary>
/// B-170 EDITORS-S2 section 4.2 / A-20: where a Drama session-creation value came from. The session-creation step shows it
/// next to every value, so the operator sees which values the scenario states and which ones the engine defaults supply.
/// </summary>
public enum DramaOptionSource
{
    /// <summary>The scenario's <c>ScenarioSetup</c> entry states the value.</summary>
    Scenario,

    /// <summary><c>EngineSettings.sessionDefaults</c> supplies the value.</summary>
    Default,

    /// <summary>The operator chose the value on the session-creation step.</summary>
    Operator,
}

/// <summary>One resolved value and the source that supplied it.</summary>
public sealed record DramaSourceValue<T>(T Value, DramaOptionSource Source);

/// <summary>B-170 T-S2-55 / EDITORS-S2 section 4.2: one tendency the scenario enables, with its weight and source.</summary>
public sealed record DramaTendencyOption(string TendencyId, string Label, decimal Weight, DramaOptionSource Source);

/// <summary>One selectable intensity rung, shown by its number and label (never by a raw id).</summary>
public sealed record DramaRungOption(int Rung, string Label);

/// <summary>
/// B-170 T-S2-55: one Drama cast member offered as the session persona LABEL. <c>Control</c> is always
/// <see cref="AgentControl.Engine"/>: the label has no behavioural effect, and session creation never marks a position
/// operator-controlled.
/// </summary>
public sealed record DramaCastControlOption(string AgentId, string DisplayName, AgentControl Control, DramaOptionSource Source);

/// <summary>
/// D-437 (§0 ruling 11, amended 2026-12-18): the speech axes a cast member's STANDING profile offers the creation step.
/// <summary>One preset the operator may choose for a cast member's layer, shown by its catalog label (never a raw id).</summary>
public sealed record DramaPresetOption(string PresetId, string Label);

/// <summary>
/// D-437 (§0 ruling 11, amended 2026-12-18) / D-512 (2026-12-20) / D-525 (2026-12-21): the speech axes a cast member's
/// STANDING profile offers the creation step. The vocal and explicit selects list the bands inside the standing range;
/// the adoration select lists the role's ladder (cock adoration for the wife, pussy adoration for the other man/husband)
/// up to the standing allowance; the other man's husband-reference select lists that ladder up to his standing
/// allowance. A character with no standing profile offers nothing (documented absence).
/// </summary>
public sealed record DramaCastPresetOptions(
    string AgentId,
    string DisplayName,
    string Role,
    IReadOnlyList<DramaPresetOption> Personality,
    IReadOnlyList<DramaPresetOption> SexualSelf,
    /// <summary>The standing profile's speech axes; null when the character has none (no options offered, no pins accepted).</summary>
    SpeechProfile? SpeechAxes = null);

/// <summary>
/// B-170 T-S2-55 / EDITORS-S2 section 4.2: the Drama options a session is pre-filled from. Every value is resolved from the
/// scenario's setup or from <c>EngineSettings.sessionDefaults</c>; the operator may override the mutable ones on the
/// session-creation step, which records it as <see cref="DramaOptionSource.Operator"/>.
/// </summary>
public sealed record DramaSessionOptionSet(
    string ScenarioId,
    string SetupEntryId,
    int SetupVersion,
    IReadOnlyList<DramaTendencyOption> Tendencies,
    DramaSourceValue<decimal> TendencyInfluence,
    decimal TendencyInfluenceCap,
    DramaSourceValue<decimal> CrossingPropensityScale,
    DramaSourceValue<int> IntensityFloor,
    DramaSourceValue<int> IntensityCeiling,
    IReadOnlyList<DramaRungOption> Rungs,
    IReadOnlyList<DramaCastControlOption> AgentControl,
    DramaSourceValue<string> Arrangement,
    /// <summary>B-193 8.2: per-cast preset choices offered on the creation step (role-filtered).</summary>
    IReadOnlyList<DramaCastPresetOptions> CastPresets);

/// <summary>The created Drama session and the review route it opens.</summary>
public sealed record DramaSessionCreationResult(string SessionId, string Title, string Route);

/// <summary>
/// B-170 T-S2-55: the two parts of the session-creation flow <c>DramaSessionOptions</c> renders. One component serves both
/// steps, so the engine choice and the Drama step cannot disagree about the chosen engine or the scenario.
/// </summary>
public enum DramaSessionOptionsMode
{
    /// <summary>The required Legacy | Drama radio cards (step 1).</summary>
    EngineChoice,

    /// <summary>The Drama session step that replaces the legacy steps 2 and 3.</summary>
    DramaStep,
}

/// <summary>
/// B-170 T-S2-55 / EDITORS-S2 section 4.2 / DATA-MODEL 4.4: the Drama session-creation step behind
/// <c>DramaSessionOptions</c>. It resolves the scenario's Drama setup and the engine's session defaults, validates every
/// required value with a named diagnostic, builds the <see cref="SessionSettings"/>, and writes the session header: the
/// <c>RolePlaySession</c> row with <see cref="RolePlayEngineKind.Drama"/> and the <c>DramaSessions</c> row in
/// <see cref="DramaSessionStatus.Genesis"/>. Creating the genesis draft itself belongs to
/// <see cref="DreamGenClone.Application.RolePlay.Drama.IDramaSessionService"/>; the session-creation step only writes the
/// header, so a missing or invalid setup always blocks before any LLM call.
/// </summary>
public static class DramaSessionCreation
{
    /// <summary>The engine settings row every session reads (DATA-MODEL 3.2).</summary>
    public const string EngineSettingsEntryId = "engine";

    /// <summary>The role binding a generated, non-main-line cast member uses (CONTENT-S2 section 3.13).</summary>
    private const string BackgroundRole = "background";

    /// <summary>The scope a scenario's own catalog entries live in.</summary>
    public static string ScenarioScope(string scenarioId)    {
        if (string.IsNullOrWhiteSpace(scenarioId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='scenarioId': a scenario id is required to resolve its Drama setup.");
        }

        return "Scenario:" + scenarioId;
    }

    /// <summary>
    /// Resolves the scenario's Drama options. Every failure is a <see cref="DramaConfigurationException"/> naming the
    /// catalog kind, entry id, and field, so the creation step can block and show the diagnostic instead of guessing.
    /// </summary>
    public static async Task<DramaSessionOptionSet> LoadOptionsAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scenario);

        var scenarioId = scenario.Id;
        var scope = ScenarioScope(scenarioId);

        var setupEntry = await FindOnlySetupAsync(store, scenarioId, cancellationToken);
        var setup = Parse<ScenarioSetup>(CatalogKinds.ScenarioSetup, setupEntry);

        var (engine, engineEntry) = await LoadEngineSettingsAsync(store, scenarioId, cancellationToken);

        var timeframe = await FindScopedEntryAsync(
            store,
            CatalogKinds.TimeframeProfile,
            setup.TimeframeId,
            scenarioId,
            cancellationToken);
        if (timeframe is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{CatalogKinds.TimeframeProfile}', EntryId='{setup.TimeframeId}', Scope='{scope}' or 'Global': "
                + "the scenario setup names a timeframe that does not exist.");
        }

        // The setup's timeframe must be a readable profile; an invalid payload is a named diagnostic before creation.
        Parse<TimeframeProfile>(CatalogKinds.TimeframeProfile, timeframe);

        var rungs = await LoadRungsAsync(store, scenarioId, cancellationToken);
        var tendencies = await LoadTendenciesAsync(store, scenarioId, setup, cancellationToken);
        var cast = LoadCastControls(scenario, setup);
        ValidateDefaultPersona(scenario, cast);
        var castPresets = await LoadCastPresetOptionsAsync(store, scenarioId, setup, cast, cancellationToken);

        var defaults = engine.SessionDefaults
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='{EngineSettingsEntryId}', Field='sessionDefaults': "
                + "the engine settings row has no session defaults to pre-fill a session from.");
        var floorSource = DramaOptionSource.Default;
        var ceilingSource = DramaOptionSource.Default;
        var floor = defaults.IntensityFloor;
        var ceiling = defaults.IntensityCeiling;
        if (setup.SessionDefaults is not null)
        {
            if (setup.SessionDefaults.IntensityFloor is int setupFloor)
            {
                floor = setupFloor;
                floorSource = DramaOptionSource.Scenario;
            }

            if (setup.SessionDefaults.IntensityCeiling is int setupCeiling)
            {
                ceiling = setupCeiling;
                ceilingSource = DramaOptionSource.Scenario;
            }
        }

        var arrangementSource = DramaOptionSource.Operator;
        var arrangement = string.Empty;
        if (!string.IsNullOrWhiteSpace(setup.Arrangement))
        {
            arrangement = setup.Arrangement;
            arrangementSource = DramaOptionSource.Scenario;
        }

        return new DramaSessionOptionSet(
            scenarioId,
            setupEntry.EntryId,
            setupEntry.Version,
            tendencies,
            new DramaSourceValue<decimal>(defaults.TendencyInfluence, DramaOptionSource.Default),
            engine.TendencyInfluenceCap,
            new DramaSourceValue<decimal>(defaults.CrossingPropensityScale, DramaOptionSource.Default),
            new DramaSourceValue<int>(floor, floorSource),
            new DramaSourceValue<int>(ceiling, ceilingSource),
            rungs,
            cast,
            new DramaSourceValue<string>(arrangement, arrangementSource),
            castPresets);
    }

    /// <summary>
    /// DATA-MODEL 4.4: builds the session settings from the resolved options and the operator's choices. Every required
    /// value is validated here; an out-of-range or missing value is a named diagnostic, never a silent clamp.
    /// <para>
    /// Every cast member is <see cref="AgentControl.Engine"/>: the persona is an optional recorded label with no
    /// behavioural effect, so a session never has an operator position (A-29 remains a dormant invariant).
    /// </para>
    /// <para>
    /// <paramref name="presetOverrides"/> carries the creation step's per-character personality / sexual-self choices
    /// (B-193 8.2). A layer left null is not recorded, so genesis keeps drawing it; a chosen preset must be one of the
    /// role-filtered options the step offered.
    /// </para>
    /// </summary>
    public static SessionSettings BuildSettings(
        DramaSessionOptionSet options,
        decimal tendencyInfluence,
        decimal crossingPropensityScale,
        int intensityFloor,
        int intensityCeiling,
        int? intensityPin,
        IReadOnlyList<DramaTendencyOption> tendencies,
        IReadOnlyList<DramaCastControlOption> castControl,
        string? personaAgentId,
        string? arrangement,
        GenesisMode genesisMode,
        bool autoPlay,
        IReadOnlyDictionary<string, SessionPresetOverride>? presetOverrides = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(tendencies);
        ArgumentNullException.ThrowIfNull(castControl);

        if (tendencyInfluence < 0m || tendencyInfluence > options.TendencyInfluenceCap)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='{EngineSettingsEntryId}', Field='sessionDefaults.tendencyInfluence': "
                + $"{tendencyInfluence} must be between 0 and the engine's cap {options.TendencyInfluenceCap}.");
        }

        if (crossingPropensityScale < 0m)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='{EngineSettingsEntryId}', Field='sessionDefaults.crossingPropensityScale': "
                + $"{crossingPropensityScale} must not be negative.");
        }

        if (options.Rungs.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{CatalogKinds.IntensityRung}': no active intensity rung exists, so the intensity band cannot be chosen.");
        }

        var minRung = options.Rungs[0].Rung;
        var maxRung = options.Rungs[^1].Rung;
        if (intensityFloor < minRung || intensityFloor > maxRung)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='intensity.floor': {intensityFloor} must be a rung between {minRung} and {maxRung}.");
        }

        if (intensityCeiling < minRung || intensityCeiling > maxRung)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='intensity.ceiling': {intensityCeiling} must be a rung between {minRung} and {maxRung}.");
        }

        if (intensityFloor > intensityCeiling)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='intensity': the floor {intensityFloor} must not be above the ceiling {intensityCeiling}.");
        }

        if (intensityPin is int pin && (pin < intensityFloor || pin > intensityCeiling))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='intensity.pin': {pin} must be between the floor {intensityFloor} and the ceiling {intensityCeiling}.");
        }

        if (string.IsNullOrWhiteSpace(arrangement))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='arrangement': choose the starting arrangement; the scenario setup does not state one.");
        }

        var tendencySettings = new List<TendencySetting>(tendencies.Count);
        foreach (var tendency in tendencies)
        {
            if (tendency.Weight < 0m)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.TendencyBundle}', EntryId='{tendency.TendencyId}', Field='weight': "
                    + $"{tendency.Weight} must not be negative.");
            }

            tendencySettings.Add(new TendencySetting(tendency.TendencyId, tendency.Weight));
        }

        // The persona is a recorded LABEL only. Session creation always produces an engine-controlled cast: the player
        // watches the story, and no step ever asks them for text. The label is validated when set so a dangling persona
        // id cannot be recorded, but it never changes control, genesis, prompts, selection, or checks.
        var agentControl = new SortedDictionary<string, AgentControl>(StringComparer.Ordinal);
        foreach (var member in castControl)
        {
            agentControl[member.AgentId] = AgentControl.Engine;
        }

        if (!string.IsNullOrWhiteSpace(personaAgentId))
        {
            var personaFound = false;
            foreach (var member in castControl)
            {
                if (string.Equals(member.AgentId, personaAgentId, StringComparison.Ordinal))
                {
                    personaFound = true;
                    break;
                }
            }

            if (!personaFound)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Scenario='{options.ScenarioId}', Field='persona': '{personaAgentId}' is not a cast member of the "
                    + "scenario setup, so the label cannot be recorded.");
            }
        }

        if (agentControl.Count == 0)
        {
            throw new DramaConfigurationException(
                "GEN-001",
                $"Scenario='{options.ScenarioId}', Kind='{CatalogKinds.ScenarioSetup}', EntryId='{options.SetupEntryId}': "
                + "the setup's cast is empty, so the session has no agents to control.");
        }

        var presetOverrideSettings = BuildPresetOverrides(options, agentControl, presetOverrides);

        return new SessionSettings(
            tendencySettings,
            tendencyInfluence,
            crossingPropensityScale,
            new IntensitySettings(intensityFloor, intensityCeiling, intensityPin),
            agentControl,
            arrangement,
            genesisMode,
            autoPlay,
            PresetOverrides: presetOverrideSettings);
    }

    /// <summary>
    /// B-193 8.2: validates the creation step's per-agent preset choices and records only the chosen layers. A preset that
    /// is not an active option for that cast member's role is <c>DRAMA-CFG-002</c>, never a silently ignored choice.
    /// </summary>
    private static SortedDictionary<string, SessionPresetOverride>? BuildPresetOverrides(
        DramaSessionOptionSet options,
        SortedDictionary<string, AgentControl> agentControl,
        IReadOnlyDictionary<string, SessionPresetOverride>? presetOverrides)
    {
        if (presetOverrides is null || presetOverrides.Count == 0)
        {
            return null;
        }

        var result = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal);
        foreach (var pair in presetOverrides)
        {
            if (!agentControl.ContainsKey(pair.Key))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Field='presetOverrides': '{pair.Key}' is not an agent of this session.");
            }

            var personality = NormalizePreset(pair.Value.PersonalityPresetId);
            var sexualSelf = NormalizePreset(pair.Value.SexualSelfPresetId);
            if (personality is null && sexualSelf is null
                && pair.Value.SpeechVocal is null && pair.Value.SpeechExplicit is null && pair.Value.SpeechAdoration is null
                && pair.Value.SpeechHusbandReference is null)
            {
                continue;
            }

            DramaCastPresetOptions? cast = null;
            foreach (var candidate in options.CastPresets)
            {
                if (string.Equals(candidate.AgentId, pair.Key, StringComparison.Ordinal))
                {
                    cast = candidate;
                    break;
                }
            }

            if (cast is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Field='presetOverrides': the scenario's Drama setup offers no preset choices for agent '{pair.Key}'.");
            }

            if (personality is not null)
            {
                RequirePresetOption(cast, PresetLayer.Personality, personality);
            }

            if (sexualSelf is not null)
            {
                RequirePresetOption(cast, PresetLayer.SexualSelf, sexualSelf);
            }

            if (pair.Value.SpeechVocal is { } pinnedVocal)
            {
                RequireSpeechAxis(cast, pinnedVocal, null, null, null);
            }

            if (pair.Value.SpeechExplicit is { } pinnedExplicit)
            {
                RequireSpeechAxis(cast, null, pinnedExplicit, null, null);
            }

            if (pair.Value.SpeechAdoration is { } pinnedAdoration)
            {
                RequireSpeechAxis(cast, null, null, pinnedAdoration, null);
            }

            if (pair.Value.SpeechHusbandReference is { } pinnedHusbandReference)
            {
                RequireSpeechAxis(cast, null, null, null, pinnedHusbandReference);
            }

            result[pair.Key] = new SessionPresetOverride(
                personality,
                sexualSelf,
                pair.Value.SpeechVocal,
                pair.Value.SpeechExplicit,
                pair.Value.SpeechAdoration,
                pair.Value.SpeechHusbandReference);
        }

        return result.Count == 0 ? null : result;
    }

    /// <summary>
    /// D-437 (§0 ruling 11, amended 2026-12-18) / D-512 (2026-12-20) / D-525 (2026-12-21): a per-axis speech pin must
    /// sit inside the character's standing profile — the vocal and explicit pins within the authored range, the adoration
    /// pin at or below the authored allowance on the role's ladder, and the husband-reference pin at or below the
    /// other-man allowance on its ladder. The pin is the session's baseline; the engine's progression still climbs
    /// inside the range. The standing profile itself must fit the role's ladders (the wife's cock-adoration ladder, the
    /// man's pussy-adoration ladder, the other man's husband-reference ladder); a value above it fails by name, never
    /// silently lowered.
    /// </summary>
    private static void RequireSpeechAxis(
        DramaCastPresetOptions cast,
        int? vocal,
        int? explicitBand,
        SpeechAdoration? adoration,
        SpeechHusbandReference? husbandReference)
    {
        if (cast.SpeechAxes is not { } axes)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Cast member '{cast.DisplayName}', Field='speech': the character has no standing speech profile, so "
                + "there is nothing to pin.");
        }

        SpeechAdorationRules.Validate(cast.Role, axes.Adoration, cast.DisplayName);
        SpeechHusbandReferenceRules.Validate(cast.Role, axes.HusbandReference, cast.DisplayName);

        if (vocal is { } v && (v < axes.VocalMin || v > axes.VocalMax))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Cast member '{cast.DisplayName}', Field='speechVocal': {v} is outside the character's vocal range "
                + $"({axes.VocalMin}-{axes.VocalMax}).");
        }

        if (explicitBand is { } e && (e < axes.ExplicitMin || e > axes.ExplicitMax))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Cast member '{cast.DisplayName}', Field='speechExplicit': {e} is outside the character's explicit "
                + $"range ({axes.ExplicitMin}-{axes.ExplicitMax}).");
        }

        if (adoration is { } a && a > axes.Adoration)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Cast member '{cast.DisplayName}', Field='speechAdoration': {a} exceeds the character's adoration "
                + $"allowance ({axes.Adoration}).");
        }

        if (husbandReference is { } h && h > axes.HusbandReference)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Cast member '{cast.DisplayName}', Field='speechHusbandReference': {h} exceeds the character's "
                + $"husband-reference allowance ({axes.HusbandReference}).");
        }
    }

    private static void RequirePresetOption(DramaCastPresetOptions cast, PresetLayer layer, string presetId)
    {
        var choices = layer == PresetLayer.Personality ? cast.Personality : cast.SexualSelf;
        foreach (var choice in choices)
        {
            if (string.Equals(choice.PresetId, presetId, StringComparison.Ordinal))
            {
                return;
            }
        }

        var field = layer == PresetLayer.Personality ? "personalityPreset" : "sexualSelfPreset";
        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Cast member '{cast.DisplayName}', Field='{field}': '{presetId}' is not an active {layer} preset for role "
            + $"'{cast.Role}'.");
    }

    private static string? NormalizePreset(string? presetId)
        => string.IsNullOrWhiteSpace(presetId) ? null : presetId.Trim();

    /// <summary>
    /// Writes the Drama session header: the <c>RolePlaySession</c> row with <see cref="RolePlayEngineKind.Drama"/> and the
    /// <c>DramaSessions</c> row in <see cref="DramaSessionStatus.Genesis"/> whose settings are the resolved
    /// <see cref="SessionSettings"/>. The returned route is the genesis review page (T-S2-56).
    /// </summary>
    public static async Task<DramaSessionCreationResult> CreateAsync(
        ISessionService sessions,
        IDramaSessionStore dramaSessions,
        string scenarioId,
        string title,
        string? personaCharacterId,
        string personaName,
        SessionSettings settings,
        long seedValue,
        string? resolvedSetupJson = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(dramaSessions);
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(scenarioId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='scenarioId': a Drama session requires a scenario.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='title': a Drama session requires a title.");
        }

        // The header records the persona as a LABEL for display/telemetry. It is optional, and it has no behavioural
        // effect: the settings' control map is authoritative and BuildSettings writes Engine for every agent. When the
        // label is set it must still name an agent of this session, so a dangling id cannot be recorded.
        if (!string.IsNullOrWhiteSpace(personaCharacterId)
            && !settings.AgentControl.ContainsKey(personaCharacterId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='persona': '{personaCharacterId}' is not an agent in the session settings.");
        }

        var session = new RolePlaySession
        {
            Title = title.Trim(),
            EngineKind = RolePlayEngineKind.Drama,
            ScenarioId = scenarioId,
            Status = RolePlaySessionStatus.NotStarted,
            PersonaCharacterId = personaCharacterId,
            PersonaName = string.IsNullOrWhiteSpace(personaName) ? "You" : personaName.Trim(),
            SceneImageProductionSchemaGeneration = SceneImageProductionSchema.CurrentGeneration,
        };

        await sessions.SaveRolePlaySessionAsync(session, cancellationToken);

        var now = DateTime.UtcNow;
        var record = new DramaSessionRecord(
            session.Id,
            scenarioId,
            DramaSessionStatus.Genesis,
            seedValue,
            "{}",
            JsonSerializer.Serialize(settings, DramaJson.Options),
            -1,
            null,
            -1,
            null,
            now,
            now,
            resolvedSetupJson is null ? string.Empty : resolvedSetupJson,
            EngineSchemaVersion: 2);

        await dramaSessions.UpsertSessionAsync(record, cancellationToken);

        return new DramaSessionCreationResult(session.Id, session.Title, RolePlayRoutes.GetDramaGenesis(session.Id));
    }

    /// <summary>A fresh 64-bit session seed (B-193 8.4: every session starts from its own seed).</summary>
    public static long NewSeedValue() => BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8));

    /// <summary>
    /// Loads the scenario's active <see cref="ScenarioSetup"/> payload. The session-creation step uses it as the base
    /// for the location projection; the projection owns the final locations, not this method.
    /// </summary>
    public static async Task<ScenarioSetup> LoadActiveSetupAsync(
        IDramaCatalogStore store,
        string scenarioId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        var entry = await FindOnlySetupAsync(store, scenarioId, cancellationToken);
        return Parse<ScenarioSetup>(CatalogKinds.ScenarioSetup, entry);
    }

    private static async Task<DramaCatalogEntry> FindOnlySetupAsync(
        IDramaCatalogStore store,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var scope = ScenarioScope(scenarioId);
        var active = await store.QueryAsync(CatalogKinds.ScenarioSetup, scope, DramaCatalogStatus.Active, cancellationToken);

        DramaCatalogEntry? found = null;
        foreach (var entry in active)
        {
            if (found is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Scenario='{scenarioId}', Scope='{scope}': more than one active ScenarioSetup entry exists; "
                    + "exactly one is required.");
            }

            found = entry;
        }

        if (found is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{CatalogKinds.ScenarioSetup}', Scope='{scope}': the scenario has no Drama setup, so a Drama "
                + "session cannot be created. Add one in the scenario editor's Drama card.");
        }

        return found;
    }

    private static async Task<(EngineSettings Settings, DramaCatalogEntry Entry)> LoadEngineSettingsAsync(
        IDramaCatalogStore store,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var engineEntry = await FindScopedEntryAsync(
            store,
            CatalogKinds.EngineSettings,
            EngineSettingsEntryId,
            scenarioId,
            cancellationToken);
        if (engineEntry is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='{EngineSettingsEntryId}', Scope='Global': "
                + "the engine settings row every session pre-fills from is missing.");
        }

        return (Parse<EngineSettings>(CatalogKinds.EngineSettings, engineEntry), engineEntry);
    }

    private static async Task<IReadOnlyList<DramaRungOption>> LoadRungsAsync(
        IDramaCatalogStore store,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var entries = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in await store.QueryAsync(CatalogKinds.IntensityRung, "Global", DramaCatalogStatus.Active, cancellationToken))
        {
            entries[entry.EntryId] = entry;
        }

        foreach (var entry in await store.QueryAsync(CatalogKinds.IntensityRung, ScenarioScope(scenarioId), DramaCatalogStatus.Active, cancellationToken))
        {
            entries[entry.EntryId] = entry;
        }

        var rungs = new List<DramaRungOption>(entries.Count);
        foreach (var entry in entries.Values)
        {
            var payload = Parse<IntensityRung>(CatalogKinds.IntensityRung, entry);
            rungs.Add(new DramaRungOption(payload.Rung, payload.Label));
        }

        rungs.Sort((left, right) => left.Rung.CompareTo(right.Rung));
        return rungs;
    }

    private static async Task<IReadOnlyList<DramaTendencyOption>> LoadTendenciesAsync(
        IDramaCatalogStore store,
        string scenarioId,
        ScenarioSetup setup,
        CancellationToken cancellationToken)
    {
        var result = new List<DramaTendencyOption>(setup.Tendencies.Count);
        foreach (var tendency in setup.Tendencies)
        {
            var entry = await FindScopedEntryAsync(
                store,
                CatalogKinds.TendencyBundle,
                tendency.TendencyId,
                scenarioId,
                cancellationToken);
            if (entry is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{CatalogKinds.TendencyBundle}', EntryId='{tendency.TendencyId}': the scenario setup enables a "
                    + "tendency that the catalog does not hold.");
            }

            result.Add(new DramaTendencyOption(
                tendency.TendencyId,
                entry.Title,
                tendency.Weight,
                DramaOptionSource.Scenario));
        }

        return result;
    }

    private static IReadOnlyList<DramaCastControlOption> LoadCastControls(
        Scenario scenario,
        ScenarioSetup setup)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var character in scenario.Characters)
        {
            if (!string.IsNullOrWhiteSpace(character.Name))
            {
                names[character.Id] = character.Name;
            }
        }

        var result = new List<DramaCastControlOption>(setup.Cast.Count);
        foreach (var member in setup.Cast)
        {
            // A background cast member is not part of the main line, so the setup is not required to have a scenario
            // character for it: the engine plays it from its generated character definition. Every other role - the
            // wife, every other man and the persona alike, since a persona is an ordinary character - must name a real
            // character of this scenario. There is no pack-authored exemption (operator correction, 2026-11-24: a
            // pack-authored character must never be cast as a principal; all principals are scenario characters).
            var isBackground = string.Equals(member.Role, BackgroundRole, StringComparison.Ordinal);
            if (!names.TryGetValue(member.AgentId, out var displayName))
            {
                if (!isBackground)
                {
                    throw new DramaConfigurationException(
                        "GEN-011",
                        $"Kind='{CatalogKinds.ScenarioSetup}', Field='cast', AgentId='{member.AgentId}': the setup binds an "
                        + "agent that is not a character of this scenario.");
                }

                displayName = member.AgentId;
            }

            // This list is the roster the operator chooses a persona from. The scenario's stored control is authoring
            // metadata only: the session's chosen persona decides who is operator-controlled.
            result.Add(new DramaCastControlOption(
                member.AgentId,
                displayName,
                AgentControl.Engine,
                DramaOptionSource.Scenario));
        }

        return result;
    }

    /// <summary>
    /// B-193 8.2: the preset choices the creation step offers. They use the same role-filtered lists the genesis review
    /// screen shows (one source for the filtering rule), resolved through the label projection so the picker never shows a
    /// raw preset id.
    /// </summary>
    private static async Task<IReadOnlyList<DramaCastPresetOptions>> LoadCastPresetOptionsAsync(
        IDramaCatalogStore store,
        string scenarioId,
        ScenarioSetup setup,
        IReadOnlyList<DramaCastControlOption> cast,
        CancellationToken cancellationToken)
    {
        var labels = await GenesisReviewLabelsLoader.LoadAsync(store, scenarioId, cancellationToken);
        var roles = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var definitionIds = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var member in setup.Cast)
        {
            roles[member.AgentId] = member.Role;
            definitionIds[member.AgentId] = member.CharacterDefinitionId;
        }

        var result = new List<DramaCastPresetOptions>(cast.Count);
        foreach (var member in cast)
        {
            if (!roles.TryGetValue(member.AgentId, out var role))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.ScenarioSetup}', Field='cast', AgentId='{member.AgentId}': the cast control list "
                    + "names an agent the setup does not carry, so its preset choices cannot be resolved.");
            }

            var speechAxes = await SpeechAxesFor(
                store,
                definitionIds.TryGetValue(member.AgentId, out var definitionId) ? definitionId : null,
                cancellationToken);
            if (speechAxes is not null)
            {
                // D-512 / D-525: the definition is role-agnostic; this cast binding's role decides the ladders.
                SpeechAdorationRules.Validate(role, speechAxes.Adoration, member.DisplayName);
                SpeechHusbandReferenceRules.Validate(role, speechAxes.HusbandReference, member.DisplayName);
            }

            result.Add(new DramaCastPresetOptions(
                member.AgentId,
                member.DisplayName,
                role,
                PresetsFor(labels, PresetLayer.Personality, role),
                PresetsFor(labels, PresetLayer.SexualSelf, role),
                speechAxes));
        }

        return result;
    }

    /// <summary>
    /// D-437 (§0 ruling 11, amended 2026-12-18): the cast member's standing speech axes, offered per-axis on the
    /// creation step. A character with no definition or no standing profile offers none (documented absence, never an
    /// invented list); the pins are validated against these axes at creation.
    /// </summary>
    private static async Task<SpeechProfile?> SpeechAxesFor(
        IDramaCatalogStore store,
        string? definitionId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
        {
            return null;
        }

        var entry = await store.GetCurrentAsync(CatalogKinds.CharacterDefinition, definitionId, cancellationToken);
        if (entry is null)
        {
            return null;
        }

        return PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is CharacterDefinition definition
            ? definition.SpeechProfile
            : null;
    }

    private static IReadOnlyList<DramaPresetOption> PresetsFor(GenesisReviewLabels labels, PresetLayer layer, string role)
    {
        var result = new List<DramaPresetOption>();
        foreach (var pair in labels.PresetsForLayer(layer, role))
        {
            result.Add(new DramaPresetOption(pair.Key, pair.Value));
        }

        return result;
    }

    /// <summary>
    /// <c>Scenario.DefaultPersonaCharacterId</c> is a session-creation DEFAULT, not a control switch: when it is set it
    /// must name a cast member, so the creation step can preselect it. A dangling default fails fast instead of being
    /// silently ignored.
    /// </summary>
    private static void ValidateDefaultPersona(Scenario scenario, IReadOnlyList<DramaCastControlOption> cast)
    {
        var defaultPersona = scenario.DefaultPersonaCharacterId;
        if (string.IsNullOrWhiteSpace(defaultPersona))
        {
            return;
        }

        foreach (var member in cast)
        {
            if (string.Equals(member.AgentId, defaultPersona, StringComparison.Ordinal))
            {
                return;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Scenario='{scenario.Id}', Field='DefaultPersonaCharacterId': '{defaultPersona}' is not a cast member of "
            + "the scenario's Drama setup, so it cannot preselect the session persona.");
    }

    private static async Task<DramaCatalogEntry?> FindScopedEntryAsync(
        IDramaCatalogStore store,
        string kind,
        string entryId,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var scopes = new List<string>();
        if (!string.IsNullOrWhiteSpace(scenarioId))
        {
            scopes.Add(ScenarioScope(scenarioId));
        }

        scopes.Add("Global");

        foreach (var scope in scopes)
        {
            foreach (var entry in await store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken))
            {
                if (string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
                {
                    return entry;
                }
            }
        }

        return null;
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
}
