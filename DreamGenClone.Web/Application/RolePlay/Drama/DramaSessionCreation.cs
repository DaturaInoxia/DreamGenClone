using System.Security.Cryptography;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay;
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

/// <summary>D-527 DQ-14=A: where an other-man candidate at session creation came from.</summary>
public enum DramaCandidateSource
{
    /// <summary>A character declared on this scenario who is not yet in the session cast.</summary>
    ScenarioCharacter,

    /// <summary>An active library <c>CharacterDefinition</c> bound via its stable <c>identity.ref</c>.</summary>
    LibraryCharacterDefinition,
}

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67; DQ-14=A): one real authored character offered in the session-creation other-man
/// candidate pool. Never invented: every entry binds an active <see cref="CharacterDefinition"/>.
/// </summary>
public sealed record DramaOtherManCandidate(
    string AgentId,
    string DisplayName,
    string CharacterDefinitionId,
    DramaCandidateSource Source,
    string SourceLabel,
    SpeechProfile? SpeechAxes = null);

/// <summary>One scenario room offered in the session-creation starting-location picker.</summary>
public sealed record DramaLocationOption(string LocationId, string Label);

/// <summary>One active origin type offered in the session-creation pair-origin picker (DQ-18=A).</summary>
public sealed record DramaOriginOption(string OriginTypeId, string Label);

/// <summary>One per-session cast edit kind applied to the session's projected <see cref="ScenarioSetup"/> copy.</summary>
public enum SessionCastEditKind
{
    Add,
    Remove,
}

/// <summary>
/// One ordered per-session other-man edit applied to the session's projected <see cref="ScenarioSetup"/> snapshot.
/// Applying edits in operator order preserves both capacity (<c>DQ-1</c>) and minimum-1 (<c>DQ-15=B</c>) invariants
/// across swap sequences (remove-then-add or add-then-remove).
/// </summary>
public sealed record SessionCastEdit(
    SessionCastEditKind Kind,
    SessionOtherManAddition? Addition = null,
    string? RemovedAgentId = null)
{
    public static SessionCastEdit Add(SessionOtherManAddition addition)
    {
        ArgumentNullException.ThrowIfNull(addition);
        return new SessionCastEdit(SessionCastEditKind.Add, Addition: addition);
    }

    public static SessionCastEdit Remove(string agentId)
        => new(SessionCastEditKind.Remove, RemovedAgentId: agentId);
}

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67): complete per-session creation request carrying optional other-man additions and
/// removals that edit ONLY the session's projected <see cref="ScenarioSetup"/> snapshot (<c>ResolvedSetupJson</c>).
/// </summary>
public sealed record DramaSessionCreationRequest(
    Scenario Scenario,
    string Title,
    decimal TendencyInfluence,
    decimal CrossingPropensityScale,
    int IntensityFloor,
    int IntensityCeiling,
    int? IntensityPin,
    IReadOnlyList<DramaTendencyOption> Tendencies,
    string? PersonaAgentId,
    string? Arrangement,
    GenesisMode GenesisMode,
    bool AutoPlay,
    long SeedValue,
    IReadOnlyDictionary<string, SessionPresetOverride>? PresetOverrides = null,
    IReadOnlyList<SessionOtherManAddition>? AddedOtherMen = null,
    IReadOnlyList<string>? RemovedOtherManIds = null,
    IReadOnlyList<SessionCastEdit>? CastEdits = null,
    /// <summary>GROK-PROSE-FIRST (2026-12-28): the verification profile the creation step selected (Strict initial).</summary>
    string? VerificationProfileId = null);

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
    IReadOnlyList<DramaCastPresetOptions> CastPresets,
    /// <summary>D-527 Slice 6B: the session's current in-memory projected setup copy (never mutates catalog).</summary>
    ScenarioSetup? EffectiveSetup = null,
    /// <summary>D-527 DQ-1: the scenario setup's configured other-man capacity (1..9).</summary>
    int MaxOtherMen = 0,
    /// <summary>D-527 DQ-14=A: scenario characters + active library CharacterDefinitions not yet in cast.</summary>
    IReadOnlyList<DramaOtherManCandidate>? CandidateOtherMen = null,
    /// <summary>Scenario rooms available for starting-location selection.</summary>
    IReadOnlyList<DramaLocationOption>? Locations = null,
    /// <summary>Active OriginTypes available for optional per-pair origin selection (DQ-18=A).</summary>
    IReadOnlyList<DramaOriginOption>? OriginTypes = null);

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): one selectable verification profile for the shared session-settings form. The form
/// shows the selected profile's acceptance behaviour and repair budget, including the boundaries no profile can relax.
/// </summary>
public sealed record DramaVerificationProfileOption(
    string EntryId,
    string Title,
    string Description,
    VerifierPolicy Policy);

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
    /// GROK-PROSE-FIRST (2026-12-28): the Strict verification profile — the session-creation form's initial selection
    /// and the compatibility profile for sessions whose settings predate the verification-profile field.
    /// </summary>
    public const string StrictVerificationProfileId = "verifier.default";

    /// <summary>
    /// GROK-PROSE-FIRST (2026-12-28): loads every active Global <c>VerifierPolicy</c> as a selectable verification
    /// profile for the shared session-settings form, latest version per entry, Strict first and the rest by id. A
    /// profile whose payload no longer validates fails with the named catalog diagnostic, never a silent skip.
    /// </summary>
    public static async Task<IReadOnlyList<DramaVerificationProfileOption>> LoadVerificationProfilesAsync(
        IDramaCatalogStore store,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);

        var entries = await store.QueryAsync(
            CatalogKinds.VerifierPolicy,
            "Global",
            DramaCatalogStatus.Active,
            cancellationToken);

        // The store orders by EntryId then Version descending, so the first row per entry id is its latest active version.
        var latest = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (!latest.ContainsKey(entry.EntryId))
            {
                latest[entry.EntryId] = entry;
            }
        }

        var options = new List<DramaVerificationProfileOption>(latest.Count);
        foreach (var (entryId, entry) in latest)
        {
            var policy = PayloadSchemaValidator.Validate(CatalogKinds.VerifierPolicy, entryId, entry.PayloadJson)
                as VerifierPolicy
                ?? throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.VerifierPolicy}', EntryId='{entryId}': payload is not a VerifierPolicy.");
            options.Add(new DramaVerificationProfileOption(entryId, entry.Title, entry.Description, policy));
        }

        options.Sort((left, right) => string.CompareOrdinal(left.EntryId, right.EntryId));
        return options;
    }

    /// <summary>
    /// Resolves the scenario's Drama options. Every failure is a <see cref="DramaConfigurationException"/> naming the
    /// catalog kind, entry id, and field, so the creation step can block and show the diagnostic instead of guessing.
    /// </summary>
    public static Task<DramaSessionOptionSet> LoadOptionsAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        CancellationToken cancellationToken = default)
        => LoadOptionsAsync(store, scenario, assets: null, cancellationToken);

    /// <summary>
    /// Resolves the scenario's Drama options, optionally projecting Asset Manager locations so the session-creation
    /// step's room picker and <see cref="SessionCastBuilder"/> validate against the real scenario rooms.
    /// </summary>
    public static async Task<DramaSessionOptionSet> LoadOptionsAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        ISceneAssetService? assets,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scenario);

        var scenarioId = scenario.Id;
        var setupEntry = await FindOnlySetupAsync(store, scenarioId, cancellationToken);
        var baseSetup = Parse<ScenarioSetup>(CatalogKinds.ScenarioSetup, setupEntry);
        var setup = assets is null
            ? baseSetup
            : await DramaLocationsProjector.ProjectAsync(scenario, baseSetup, assets, cancellationToken);

        return await LoadOptionsForSetupAsync(
            store,
            scenario,
            setupEntry.EntryId,
            setupEntry.Version,
            setup,
            validateDefaultPersona: true,
            cancellationToken);
    }

    /// <summary>
    /// D-527 Phase 6 Slice 6B (I-67): adds an operator-selected other man to the session's in-memory option set
    /// (updating <see cref="DramaSessionOptionSet.EffectiveSetup"/>, <see cref="DramaSessionOptionSet.AgentControl"/>,
    /// <see cref="DramaSessionOptionSet.CastPresets"/>, and <see cref="DramaSessionOptionSet.CandidateOtherMen"/>)
    /// without touching catalog persistence.
    /// </summary>
    public static async Task<DramaSessionOptionSet> AddOtherManAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        DramaSessionOptionSet options,
        SessionOtherManAddition addition,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(addition);

        var currentSetup = RequireEffectiveSetup(options);
        await RequireActiveCatalogEntryAsync(
            store,
            CatalogKinds.CharacterDefinition,
            addition.CharacterDefinitionId,
            options.ScenarioId,
            cancellationToken);

        var activeOrigins = await LoadActiveOriginIdsAsync(store, options.ScenarioId, cancellationToken);
        await ValidateExplicitOriginsActiveAsync(store, addition.PairOrigins, activeOrigins, cancellationToken);

        var updatedSetup = SessionCastBuilder.AddOtherMan(
            currentSetup,
            addition,
            options.ScenarioId,
            activeOrigins);

        return await RefreshCastOptionsAsync(store, scenario, options, updatedSetup, cancellationToken);
    }

    /// <summary>
    /// D-527 Phase 6 Slice 6B (I-67; DQ-15=B): removes an other man from the session's in-memory option set (updating
    /// <see cref="DramaSessionOptionSet.EffectiveSetup"/>, <see cref="DramaSessionOptionSet.AgentControl"/>,
    /// <see cref="DramaSessionOptionSet.CastPresets"/>, and <see cref="DramaSessionOptionSet.CandidateOtherMen"/>)
    /// without touching catalog persistence. Fails fast if the agent is a protected role, is pinned as the session
    /// persona, or would drop the starting other-man count below 1.
    /// </summary>
    public static async Task<DramaSessionOptionSet> RemoveOtherManAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        DramaSessionOptionSet options,
        string agentId,
        string? personaAgentId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(options);

        var currentSetup = RequireEffectiveSetup(options);
        var updatedSetup = SessionCastBuilder.RemoveOtherMan(
            currentSetup,
            agentId,
            personaAgentId,
            options.ScenarioId);

        return await RefreshCastOptionsAsync(store, scenario, options, updatedSetup, cancellationToken);
    }

    /// <summary>
    /// D-527 Phase 6 Slice 6B (I-67): applies an ordered sequence of per-session cast edits to an in-memory
    /// <see cref="ScenarioSetup"/> copy, verifying every added <c>CharacterDefinition</c> and explicit
    /// <c>OriginType</c> is active in the catalog. Never mutates <c>DramaCatalogEntries</c>.
    /// </summary>
    public static async Task<ScenarioSetup> ApplyCastEditsAsync(
        IDramaCatalogStore store,
        ScenarioSetup baseSetup,
        string scenarioId,
        IReadOnlyList<SessionCastEdit> edits,
        string? personaAgentId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(baseSetup);
        ArgumentNullException.ThrowIfNull(edits);

        if (edits.Count == 0)
        {
            ScenarioCastValidator.Validate(baseSetup, scenarioId);
            return baseSetup;
        }

        var activeOrigins = await LoadActiveOriginIdsAsync(store, scenarioId, cancellationToken);
        var current = baseSetup;
        foreach (var edit in edits)
        {
            if (edit.Kind == SessionCastEditKind.Add)
            {
                if (edit.Addition is null)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Scenario='{scenarioId}', Field='castEdits': an Add cast edit requires an Addition payload.");
                }

                await RequireActiveCatalogEntryAsync(
                    store,
                    CatalogKinds.CharacterDefinition,
                    edit.Addition.CharacterDefinitionId,
                    scenarioId,
                    cancellationToken);
                await ValidateExplicitOriginsActiveAsync(store, edit.Addition.PairOrigins, activeOrigins, cancellationToken);
                current = SessionCastBuilder.AddOtherMan(current, edit.Addition, scenarioId, activeOrigins);
            }
            else if (edit.Kind == SessionCastEditKind.Remove)
            {
                // Replay intermediate removals without failing on personaAgentId so sequences such as
                // Remove(X) -> Add(X) -> Persona=X succeed; the pinned-persona check is enforced against the final cast.
                current = SessionCastBuilder.RemoveOtherMan(
                    current,
                    edit.RemovedAgentId is null ? string.Empty : edit.RemovedAgentId,
                    personaAgentId: null,
                    scenarioId);
            }
            else
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Scenario='{scenarioId}', Field='castEdits': unknown cast edit kind '{edit.Kind}'.");
            }
        }

        if (!string.IsNullOrWhiteSpace(personaAgentId))
        {
            var personaInFinalCast = false;
            foreach (var member in current.Cast)
            {
                if (string.Equals(member.AgentId, personaAgentId, StringComparison.Ordinal))
                {
                    personaInFinalCast = true;
                    break;
                }
            }

            if (!personaInFinalCast)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ScenarioSetup', EntryId='{scenarioId}', Field='persona': agent '{personaAgentId}' is "
                    + "pinned as the session persona and is absent from the final session cast; clear or change the "
                    + "persona before removing this character (persona is never switched silently).");
            }
        }

        return current;
    }

    /// <summary>
    /// D-527 DQ-14=A: resolves authored body words for library <see cref="CharacterDefinition"/> cast members who are
    /// not in <c>Scenario.Characters</c> (and therefore left with <c>Body = null</c> by
    /// <see cref="DramaCastVoyeurResolver"/>). Characters with no authored physical attributes keep <c>Body = null</c>.
    /// </summary>
    public static async Task<ScenarioSetup> ResolveLibraryBodiesAsync(
        IDramaCatalogStore store,
        string scenarioId,
        ScenarioSetup setup,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(setup);

        var definitions = await LoadActiveCharacterDefinitionsAsync(store, scenarioId, cancellationToken);
        var updatedCast = new List<CastMember>(setup.Cast.Count);
        foreach (var member in setup.Cast)
        {
            if (member.Body is not null)
            {
                updatedCast.Add(member);
                continue;
            }

            CharacterDefinition? definition = null;
            if (definitions.TryGetValue(member.CharacterDefinitionId, out var scoped))
            {
                definition = scoped.Payload;
            }
            else
            {
                var current = await store.GetCurrentAsync(
                    CatalogKinds.CharacterDefinition,
                    member.CharacterDefinitionId,
                    cancellationToken);
                if (current is not null && current.Status == DramaCatalogStatus.Active)
                {
                    definition = Parse<CharacterDefinition>(CatalogKinds.CharacterDefinition, current);
                }
            }

            var body = definition is not null && definition.PhysicalAttributes is { } attributes
                ? CharacterBodyProjection.Line(ProfileWordsFrom(attributes), bandValues: null)
                : null;
            updatedCast.Add(body is null ? member : member with { Body = body });
        }

        return setup with { Cast = updatedCast };
    }

    /// <summary>
    /// D-527 Phase 6 Slice 6B (I-67): validates and builds the initial <c>PinnedCatalogJson</c> for a session's
    /// resolved <see cref="ScenarioSetup"/>, pinning every active <c>CharacterDefinition</c>, <c>BoundaryRule</c>
    /// (Global, Scenario, and <c>Character:&lt;agentId&gt;</c> / <c>Character:&lt;definitionId&gt;</c>), and
    /// <c>OriginType</c> referenced by the session cast. Fails fast with <c>DRAMA-CFG-001</c> if any referenced
    /// entry is missing or inactive.
    /// </summary>
    public static async Task<string> BuildPinnedCatalogJsonAsync(
        IDramaCatalogStore store,
        string scenarioId,
        ScenarioSetup setup,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(setup);

        var characterPins = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in await LoadScopedEntriesAsync(store, CatalogKinds.CharacterDefinition, scenarioId, cancellationToken))
        {
            characterPins[entry.Key] = entry.Value.Version;
        }

        foreach (var member in setup.Cast)
        {
            var active = await RequireActiveCatalogEntryAsync(
                store,
                CatalogKinds.CharacterDefinition,
                member.CharacterDefinitionId,
                scenarioId,
                cancellationToken);
            characterPins[active.EntryId] = active.Version;
        }

        var originPins = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in await LoadScopedEntriesAsync(store, CatalogKinds.OriginType, scenarioId, cancellationToken))
        {
            originPins[entry.Key] = entry.Value.Version;
        }

        foreach (var pair in setup.Pairs)
        {
            if (pair.OriginTypeId is null)
            {
                continue;
            }

            var active = await RequireActiveCatalogEntryAsync(
                store,
                CatalogKinds.OriginType,
                pair.OriginTypeId,
                scenarioId,
                cancellationToken);
            originPins[active.EntryId] = active.Version;
        }

        var characterScopes = new List<string>(setup.Cast.Count * 2);
        foreach (var member in setup.Cast)
        {
            characterScopes.Add("Character:" + member.AgentId);
            characterScopes.Add("Character:" + member.CharacterDefinitionId);
        }

        var boundaryEntries = await LoadScopedEntriesAsync(
            store,
            CatalogKinds.BoundaryRule,
            scenarioId,
            cancellationToken,
            characterScopes);
        var boundaryPins = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in boundaryEntries)
        {
            boundaryPins[entry.Key] = entry.Value.Version;
        }

        foreach (var boundaryId in setup.BoundaryRuleIds)
        {
            if (boundaryPins.ContainsKey(boundaryId))
            {
                continue;
            }

            var active = await RequireActiveCatalogEntryAsync(
                store,
                CatalogKinds.BoundaryRule,
                boundaryId,
                scenarioId,
                cancellationToken);
            boundaryPins[active.EntryId] = active.Version;
        }

        var pinned = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal)
        {
            [CatalogKinds.CharacterDefinition] = characterPins,
            [CatalogKinds.BoundaryRule] = boundaryPins,
            [CatalogKinds.OriginType] = originPins,
        };

        return JsonSerializer.Serialize(pinned, DramaJson.Options);
    }

    private static async Task<DramaSessionOptionSet> LoadOptionsForSetupAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        string setupEntryId,
        int setupVersion,
        ScenarioSetup setup,
        bool validateDefaultPersona,
        CancellationToken cancellationToken)
    {
        var scenarioId = scenario.Id;
        var scope = ScenarioScope(scenarioId);

        ScenarioCastValidator.Validate(setup, scenarioId);

        var (engine, _) = await LoadEngineSettingsAsync(store, scenarioId, cancellationToken);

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

        var activeDefinitions = await LoadActiveCharacterDefinitionsAsync(store, scenarioId, cancellationToken);
        var labels = await GenesisReviewLabelsLoader.LoadAsync(store, scenarioId, cancellationToken);
        var rungs = await LoadRungsAsync(store, scenarioId, cancellationToken);
        var tendencies = await LoadTendenciesAsync(store, scenarioId, setup, cancellationToken);
        var cast = LoadCastControls(scenario, setup, activeDefinitions);
        if (validateDefaultPersona)
        {
            ValidateDefaultPersona(scenario, cast);
        }

        var castPresets = await LoadCastPresetOptionsAsync(store, setup, cast, labels, cancellationToken);
        var candidates = LoadOtherManCandidates(scenario, setup, activeDefinitions, labels);
        var locations = BuildLocationOptions(setup);
        var originTypes = BuildOriginOptions(labels);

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
            setupEntryId,
            setupVersion,
            tendencies,
            new DramaSourceValue<decimal>(defaults.TendencyInfluence, DramaOptionSource.Default),
            engine.TendencyInfluenceCap,
            new DramaSourceValue<decimal>(defaults.CrossingPropensityScale, DramaOptionSource.Default),
            new DramaSourceValue<int>(floor, floorSource),
            new DramaSourceValue<int>(ceiling, ceilingSource),
            rungs,
            cast,
            new DramaSourceValue<string>(arrangement, arrangementSource),
            castPresets,
            EffectiveSetup: setup,
            MaxOtherMen: setup.MaxOtherMen!.Value,
            CandidateOtherMen: candidates,
            Locations: locations,
            OriginTypes: originTypes);
    }

    private static async Task<DramaSessionOptionSet> RefreshCastOptionsAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        DramaSessionOptionSet options,
        ScenarioSetup updatedSetup,
        CancellationToken cancellationToken)
    {
        var activeDefinitions = await LoadActiveCharacterDefinitionsAsync(store, options.ScenarioId, cancellationToken);
        var labels = await GenesisReviewLabelsLoader.LoadAsync(store, options.ScenarioId, cancellationToken);
        var cast = LoadCastControls(scenario, updatedSetup, activeDefinitions);
        var castPresets = await LoadCastPresetOptionsAsync(store, updatedSetup, cast, labels, cancellationToken);
        var candidates = LoadOtherManCandidates(scenario, updatedSetup, activeDefinitions, labels);
        var locations = BuildLocationOptions(updatedSetup);
        var originTypes = BuildOriginOptions(labels);

        return options with
        {
            AgentControl = cast,
            CastPresets = castPresets,
            EffectiveSetup = updatedSetup,
            MaxOtherMen = updatedSetup.MaxOtherMen!.Value,
            CandidateOtherMen = candidates,
            Locations = locations,
            OriginTypes = originTypes,
        };
    }

    private static ScenarioSetup RequireEffectiveSetup(DramaSessionOptionSet options)
    {
        if (options.EffectiveSetup is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Scenario='{options.ScenarioId}', Field='effectiveSetup': options were not loaded with a ScenarioSetup snapshot.");
        }

        return options.EffectiveSetup;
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
        IReadOnlyDictionary<string, SessionPresetOverride>? presetOverrides = null,
        string? verificationProfileId = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(tendencies);
        ArgumentNullException.ThrowIfNull(castControl);

        // GROK-PROSE-FIRST (2026-12-28): the creation step selects the verification profile explicitly (Strict is the
        // initial selection). A null leaves the session on the Strict profile; a blank selection is a named error,
        // never a silent default.
        var profileId = verificationProfileId is null
            ? StrictVerificationProfileId
            : verificationProfileId.Trim();
        if (profileId.Length == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Field='verificationProfile': the session settings form requires a verification profile; the "
                + "selection cannot be blank.");
        }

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
            PresetOverrides: presetOverrideSettings,
            VerificationProfileId: profileId);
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
        CancellationToken cancellationToken = default,
        string? pinnedCatalogJson = null)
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

        var pinsJson = "{}";
        if (!string.IsNullOrWhiteSpace(pinnedCatalogJson))
        {
            pinsJson = pinnedCatalogJson;
        }

        var now = DateTime.UtcNow;
        var record = new DramaSessionRecord(
            session.Id,
            scenarioId,
            DramaSessionStatus.Genesis,
            seedValue,
            pinsJson,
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

    /// <summary>
    /// D-527 Phase 6 Slice 6B (I-67): creates a Drama session with optional per-session other-man additions/removals.
    /// Applies <see cref="SessionCastBuilder"/> strictly to the session's projected <see cref="ScenarioSetup"/> copy
    /// (never mutating <c>DramaCatalogEntries</c>), runs the full projection chain
    /// (<see cref="DramaCastVoyeurResolver"/> → <see cref="ResolveLibraryBodiesAsync"/> →
    /// <see cref="DramaWardrobeResolver"/> → <see cref="DramaLocationsProjector"/>), strips removed agents from
    /// <c>AgentControl</c>/<c>PresetOverrides</c>/speech pins, fails fast if <c>PersonaAgentId</c> names a removed
    /// agent, and pins referenced active <c>CharacterDefinition</c>, <c>BoundaryRule</c> (<c>Character:&lt;id&gt;</c>),
    /// and <c>OriginType</c> versions into <c>PinnedCatalogJson</c>.
    /// </summary>
    public static async Task<DramaSessionCreationResult> CreateAsync(
        IDramaCatalogStore store,
        ISessionService sessions,
        IDramaSessionStore dramaSessions,
        ICharacterProfileService profiles,
        ICharacterWardrobeReadinessResolver wardrobeReadiness,
        ISceneAssetService? assets,
        DramaSessionCreationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(dramaSessions);
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(wardrobeReadiness);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Scenario);

        var scenario = request.Scenario;
        var scenarioId = scenario.Id;
        var setupEntry = await FindOnlySetupAsync(store, scenarioId, cancellationToken);
        var baseSetup = Parse<ScenarioSetup>(CatalogKinds.ScenarioSetup, setupEntry);
        var setupWithLocations = assets is null
            ? baseSetup
            : await DramaLocationsProjector.ProjectAsync(scenario, baseSetup, assets, cancellationToken);

        var edits = BuildOrderedCastEdits(setupWithLocations, request);
        var editedSetup = await ApplyCastEditsAsync(
            store,
            setupWithLocations,
            scenarioId,
            edits,
            request.PersonaAgentId,
            cancellationToken);

        var withVoyeurFlags = await DramaCastVoyeurResolver.ResolveAsync(
            scenario,
            editedSetup,
            profiles,
            cancellationToken);
        var withLibraryBodies = await ResolveLibraryBodiesAsync(
            store,
            scenarioId,
            withVoyeurFlags,
            cancellationToken);
        var withWardrobe = await DramaWardrobeResolver.ResolveCatalogueAsync(
            withLibraryBodies,
            wardrobeReadiness,
            cancellationToken);
        var resolvedSetup = assets is null
            ? withWardrobe
            : await DramaLocationsProjector.ProjectAsync(scenario, withWardrobe, assets, cancellationToken);

        var pinnedCatalogJson = await BuildPinnedCatalogJsonAsync(
            store,
            scenarioId,
            resolvedSetup,
            cancellationToken);

        var effectiveOptions = await LoadOptionsForSetupAsync(
            store,
            scenario,
            setupEntry.EntryId,
            setupEntry.Version,
            resolvedSetup,
            validateDefaultPersona: false,
            cancellationToken);

        var cleanedOverrides = StripRemovedOverrides(
            request.PresetOverrides,
            edits,
            resolvedSetup.Cast);

        var settings = BuildSettings(
            effectiveOptions,
            request.TendencyInfluence,
            request.CrossingPropensityScale,
            request.IntensityFloor,
            request.IntensityCeiling,
            request.IntensityPin,
            request.Tendencies,
            effectiveOptions.AgentControl,
            request.PersonaAgentId,
            request.Arrangement,
            request.GenesisMode,
            request.AutoPlay,
            cleanedOverrides,
            request.VerificationProfileId);

        var personaName = "You";
        if (!string.IsNullOrWhiteSpace(request.PersonaAgentId))
        {
            foreach (var member in effectiveOptions.AgentControl)
            {
                if (string.Equals(member.AgentId, request.PersonaAgentId, StringComparison.Ordinal))
                {
                    personaName = member.DisplayName;
                    break;
                }
            }
        }

        var resolvedSetupJson = JsonSerializer.Serialize(resolvedSetup, DramaJson.Options);
        return await CreateAsync(
            sessions,
            dramaSessions,
            scenarioId,
            request.Title,
            request.PersonaAgentId,
            personaName,
            settings,
            request.SeedValue,
            resolvedSetupJson,
            cancellationToken,
            pinnedCatalogJson);
    }

    private static IReadOnlyList<SessionCastEdit> BuildOrderedCastEdits(
        ScenarioSetup baseSetup,
        DramaSessionCreationRequest request)
    {
        if (request.CastEdits is { Count: > 0 } explicitEdits)
        {
            return explicitEdits;
        }

        var removals = request.RemovedOtherManIds;
        var additions = request.AddedOtherMen;
        var hasRemovals = removals is { Count: > 0 };
        var hasAdditions = additions is { Count: > 0 };
        if (!hasRemovals && !hasAdditions)
        {
            return [];
        }

        var baseOtherCount = 0;
        foreach (var member in baseSetup.Cast)
        {
            if (DramaRoles.IsOtherMan(member.Role))
            {
                baseOtherCount++;
            }
        }

        var removalCount = 0;
        if (removals is not null)
        {
            removalCount = removals.Count;
        }
        var edits = new List<SessionCastEdit>();
        var removalsFirst = !hasAdditions || (baseOtherCount - removalCount >= SessionCastBuilder.MinimumStartingOtherMen);
        if (removalsFirst)
        {
            AppendRemovals(edits, removals);
            AppendAdditions(edits, additions);
        }
        else
        {
            AppendAdditions(edits, additions);
            AppendRemovals(edits, removals);
        }

        return edits;
    }

    private static void AppendRemovals(List<SessionCastEdit> edits, IReadOnlyList<string>? removedIds)
    {
        if (removedIds is null)
        {
            return;
        }

        foreach (var agentId in removedIds)
        {
            edits.Add(SessionCastEdit.Remove(agentId));
        }
    }

    private static void AppendAdditions(List<SessionCastEdit> edits, IReadOnlyList<SessionOtherManAddition>? additions)
    {
        if (additions is null)
        {
            return;
        }

        foreach (var addition in additions)
        {
            edits.Add(SessionCastEdit.Add(addition));
        }
    }

    /// <summary>
    /// Strips preset and speech overrides for agents explicitly removed by per-session cast edits (and not re-added),
    /// while leaving any unknown/unremoved agent keys intact so <see cref="BuildSettings"/> fails fast on invalid ids.
    /// </summary>
    public static IReadOnlyDictionary<string, SessionPresetOverride>? StripRemovedOverrides(
        IReadOnlyDictionary<string, SessionPresetOverride>? presetOverrides,
        IReadOnlyList<SessionCastEdit> edits,
        IReadOnlyList<CastMember> effectiveCast)
    {
        if (presetOverrides is null || presetOverrides.Count == 0)
        {
            return null;
        }

        var castIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in effectiveCast)
        {
            castIds.Add(member.AgentId);
        }

        var removedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edit in edits)
        {
            if (edit.Kind == SessionCastEditKind.Remove
                && !string.IsNullOrWhiteSpace(edit.RemovedAgentId)
                && !castIds.Contains(edit.RemovedAgentId))
            {
                removedIds.Add(edit.RemovedAgentId);
            }
        }

        if (removedIds.Count == 0)
        {
            return presetOverrides;
        }

        var filtered = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal);
        foreach (var pair in presetOverrides)
        {
            if (!removedIds.Contains(pair.Key))
            {
                filtered[pair.Key] = pair.Value;
            }
        }

        return filtered.Count == 0 ? null : filtered;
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

    private sealed record ActiveCharacterDefinitionEntry(DramaCatalogEntry Entry, CharacterDefinition Payload);

    private static IReadOnlyList<DramaCastControlOption> LoadCastControls(
        Scenario scenario,
        ScenarioSetup setup,
        IReadOnlyDictionary<string, ActiveCharacterDefinitionEntry> activeDefinitions)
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
            // character for it: the engine plays it from its generated character definition.
            // D-527 DQ-14=A explicit GEN-011 amendment (2026-12-23): an operator-selected other man backed by an active
            // library CharacterDefinition whose stable identity.ref equals member.AgentId is also valid (zero
            // synthetic/invented characters; O-14 intact). Every other principal must name a real scenario character.
            var isBackground = string.Equals(member.Role, BackgroundRole, StringComparison.Ordinal);
            var source = DramaOptionSource.Scenario;
            if (!names.TryGetValue(member.AgentId, out var displayName))
            {
                if (isBackground)
                {
                    displayName = string.IsNullOrWhiteSpace(member.DisplayName) ? member.AgentId : member.DisplayName;
                }
                else if (IsVerifiedLibraryOtherMan(member, activeDefinitions))
                {
                    displayName = member.DisplayName;
                    source = DramaOptionSource.Operator;
                }
                else
                {
                    throw new DramaConfigurationException(
                        "GEN-011",
                        $"Kind='{CatalogKinds.ScenarioSetup}', Field='cast', AgentId='{member.AgentId}': the setup binds an "
                        + "agent that is neither a character of this scenario nor an active library CharacterDefinition "
                        + "bound by its stable identity.ref (DQ-14=A, O-14).");
                }
            }

            // This list is the roster the operator chooses a persona from. The scenario's stored control is authoring
            // metadata only: the session's chosen persona decides who is operator-controlled.
            result.Add(new DramaCastControlOption(
                member.AgentId,
                displayName,
                AgentControl.Engine,
                source));
        }

        return result;
    }

    private static bool IsVerifiedLibraryOtherMan(
        CastMember member,
        IReadOnlyDictionary<string, ActiveCharacterDefinitionEntry> activeDefinitions)
    {
        if (!DramaRoles.IsOtherMan(member.Role) || string.IsNullOrWhiteSpace(member.DisplayName))
        {
            return false;
        }

        if (!activeDefinitions.TryGetValue(member.CharacterDefinitionId, out var definitionEntry))
        {
            return false;
        }

        var identityRef = definitionEntry.Payload.Identity.Ref;
        return !string.IsNullOrWhiteSpace(identityRef)
            && string.Equals(identityRef.Trim(), member.AgentId, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-527 DQ-14=A: builds the candidate other-man pool — scenario characters not yet in <see cref="ScenarioSetup.Cast"/>
    /// (linked to an active <see cref="CharacterDefinition"/>) PLUS any active library <see cref="CharacterDefinition"/>
    /// whose stable <c>identity.ref</c> is not yet in cast (excluding definitions clearly tagged for non-other roles).
    /// Zero synthetic/invented characters (O-14 intact).
    /// </summary>
    private static IReadOnlyList<DramaOtherManCandidate> LoadOtherManCandidates(
        Scenario scenario,
        ScenarioSetup setup,
        IReadOnlyDictionary<string, ActiveCharacterDefinitionEntry> activeDefinitions,
        GenesisReviewLabels labels)
    {
        var castAgentIds = new HashSet<string>(StringComparer.Ordinal);
        var castDefinitionIds = new HashSet<string>(StringComparer.Ordinal);
        var castIdentityRefs = new HashSet<string>(StringComparer.Ordinal);

        var scenarioCharactersById = new Dictionary<string, Character>(StringComparer.Ordinal);
        foreach (var character in scenario.Characters)
        {
            if (!string.IsNullOrWhiteSpace(character.Id))
            {
                scenarioCharactersById[character.Id] = character;
            }
        }

        foreach (var member in setup.Cast)
        {
            castAgentIds.Add(member.AgentId);
            castDefinitionIds.Add(member.CharacterDefinitionId);
            if (activeDefinitions.TryGetValue(member.CharacterDefinitionId, out var castDef)
                && !string.IsNullOrWhiteSpace(castDef.Payload.Identity.Ref))
            {
                castIdentityRefs.Add(castDef.Payload.Identity.Ref.Trim());
            }

            if (scenarioCharactersById.TryGetValue(member.AgentId, out var castChar)
                && !string.IsNullOrWhiteSpace(castChar.TemplateId))
            {
                castIdentityRefs.Add(castChar.TemplateId.Trim());
            }
        }

        var scenarioCandidates = new List<DramaOtherManCandidate>();
        var offeredAgentIds = new HashSet<string>(StringComparer.Ordinal);
        var offeredDefinitionIds = new HashSet<string>(StringComparer.Ordinal);
        var offeredIdentityRefs = new HashSet<string>(StringComparer.Ordinal);

        foreach (var character in scenario.Characters)
        {
            if (string.IsNullOrWhiteSpace(character.Id) || string.IsNullOrWhiteSpace(character.Name))
            {
                continue;
            }

            if (castAgentIds.Contains(character.Id))
            {
                continue;
            }

            var normalizedRole = CharacterRoleCatalog.Normalize(character.Role);
            if (string.Equals(normalizedRole, CharacterRoleCatalog.Wife, StringComparison.Ordinal)
                || string.Equals(normalizedRole, CharacterRoleCatalog.Husband, StringComparison.Ordinal)
                || string.Equals(normalizedRole, CharacterRoleCatalog.BackgroundCharacters, StringComparison.Ordinal))
            {
                continue;
            }

            var matched = FindScenarioCharacterDefinition(character, activeDefinitions, labels);
            if (matched is null || !IsSpeechCompatibleWithOtherMan(matched.Payload.SpeechProfile))
            {
                continue;
            }

            scenarioCandidates.Add(new DramaOtherManCandidate(
                character.Id,
                character.Name.Trim(),
                matched.Entry.EntryId,
                DramaCandidateSource.ScenarioCharacter,
                "Scenario character",
                matched.Payload.SpeechProfile));
            offeredAgentIds.Add(character.Id);
            offeredDefinitionIds.Add(matched.Entry.EntryId);
            if (!string.IsNullOrWhiteSpace(matched.Payload.Identity.Ref))
            {
                offeredIdentityRefs.Add(matched.Payload.Identity.Ref.Trim());
            }

            if (!string.IsNullOrWhiteSpace(character.TemplateId))
            {
                offeredIdentityRefs.Add(character.TemplateId.Trim());
            }
        }

        var libraryCandidates = new List<DramaOtherManCandidate>();
        foreach (var pair in activeDefinitions)
        {
            var entry = pair.Value.Entry;
            var definition = pair.Value.Payload;

            if (string.IsNullOrWhiteSpace(definition.Identity.Ref))
            {
                continue;
            }

            var agentId = definition.Identity.Ref.Trim();
            if (castAgentIds.Contains(agentId)
                || castDefinitionIds.Contains(entry.EntryId)
                || castIdentityRefs.Contains(agentId)
                || offeredAgentIds.Contains(agentId)
                || offeredDefinitionIds.Contains(entry.EntryId)
                || offeredIdentityRefs.Contains(agentId))
            {
                continue;
            }

            if (!IsLibraryDefinitionEligibleForOtherMan(definition, labels))
            {
                continue;
            }

            if (!IsSpeechCompatibleWithOtherMan(definition.SpeechProfile))
            {
                continue;
            }

            var displayName = string.IsNullOrWhiteSpace(entry.Title) ? entry.EntryId : entry.Title.Trim();
            libraryCandidates.Add(new DramaOtherManCandidate(
                agentId,
                displayName,
                entry.EntryId,
                DramaCandidateSource.LibraryCharacterDefinition,
                "Character library",
                definition.SpeechProfile));
            offeredAgentIds.Add(agentId);
            offeredDefinitionIds.Add(entry.EntryId);
            offeredIdentityRefs.Add(agentId);
        }

        scenarioCandidates.Sort(CompareCandidates);
        libraryCandidates.Sort(CompareCandidates);

        var combined = new List<DramaOtherManCandidate>(scenarioCandidates.Count + libraryCandidates.Count);
        combined.AddRange(scenarioCandidates);
        combined.AddRange(libraryCandidates);
        return combined;
    }

    private static int CompareCandidates(DramaOtherManCandidate left, DramaOtherManCandidate right)
    {
        var byName = string.CompareOrdinal(left.DisplayName, right.DisplayName);
        if (byName != 0)
        {
            return byName;
        }

        return string.CompareOrdinal(left.AgentId, right.AgentId);
    }

    private static ActiveCharacterDefinitionEntry? FindScenarioCharacterDefinition(
        Character character,
        IReadOnlyDictionary<string, ActiveCharacterDefinitionEntry> activeDefinitions,
        GenesisReviewLabels labels)
    {
        ActiveCharacterDefinitionEntry? best = null;
        foreach (var pair in activeDefinitions)
        {
            var candidate = pair.Value;
            var identityRef = candidate.Payload.Identity.Ref;
            var matchesId = !string.IsNullOrWhiteSpace(identityRef)
                && string.Equals(identityRef.Trim(), character.Id, StringComparison.Ordinal);
            var matchesTemplate = !string.IsNullOrWhiteSpace(character.TemplateId)
                && !string.IsNullOrWhiteSpace(identityRef)
                && string.Equals(identityRef.Trim(), character.TemplateId.Trim(), StringComparison.Ordinal);
            var matchesEntryId = string.Equals(pair.Key, "char." + character.Id, StringComparison.Ordinal);
            if (!matchesId && !matchesTemplate && !matchesEntryId)
            {
                continue;
            }

            if (!IsLibraryDefinitionEligibleForOtherMan(candidate.Payload, labels))
            {
                continue;
            }

            if (best is null || string.CompareOrdinal(pair.Key, best.Entry.EntryId) < 0)
            {
                best = candidate;
            }
        }

        return best;
    }

    private static bool IsLibraryDefinitionEligibleForOtherMan(
        CharacterDefinition definition,
        GenesisReviewLabels labels)
    {
        var personalityOptions = definition.Presets.Personality.Options;
        if (personalityOptions is null || personalityOptions.Count == 0 || labels.PresetRoles.Count == 0)
        {
            return true;
        }

        var sawTaggedPreset = false;
        foreach (var option in personalityOptions)
        {
            if (!labels.PresetRoles.TryGetValue(option.PresetId, out var roles))
            {
                continue;
            }

            if (roles.Count == 0)
            {
                return true;
            }

            sawTaggedPreset = true;
            foreach (var role in roles)
            {
                if (DramaRoles.IsOtherMan(role))
                {
                    return true;
                }
            }
        }

        return !sawTaggedPreset;
    }

    private static bool IsSpeechCompatibleWithOtherMan(SpeechProfile? profile)
    {
        if (profile is null)
        {
            return true;
        }

        return profile.Adoration != SpeechAdoration.Compare && profile.Adoration != SpeechAdoration.Claim;
    }

    private static IReadOnlyList<DramaLocationOption> BuildLocationOptions(ScenarioSetup setup)
    {
        var options = new List<DramaLocationOption>(setup.Locations.Count);
        foreach (var location in setup.Locations)
        {
            var label = string.IsNullOrWhiteSpace(location.Label) ? location.Id : location.Label;
            options.Add(new DramaLocationOption(location.Id, label));
        }

        return options;
    }

    private static IReadOnlyList<DramaOriginOption> BuildOriginOptions(GenesisReviewLabels labels)
    {
        var options = new List<DramaOriginOption>(labels.OriginTypes.Count);
        foreach (var pair in labels.OriginTypes)
        {
            var label = string.IsNullOrWhiteSpace(pair.Value) ? pair.Key : pair.Value;
            options.Add(new DramaOriginOption(pair.Key, label));
        }

        options.Sort((left, right) => string.CompareOrdinal(left.Label, right.Label));
        return options;
    }

    private static async Task<SortedDictionary<string, ActiveCharacterDefinitionEntry>> LoadActiveCharacterDefinitionsAsync(
        IDramaCatalogStore store,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var scoped = await LoadScopedEntriesAsync(store, CatalogKinds.CharacterDefinition, scenarioId, cancellationToken);
        var result = new SortedDictionary<string, ActiveCharacterDefinitionEntry>(StringComparer.Ordinal);
        foreach (var pair in scoped)
        {
            var payload = Parse<CharacterDefinition>(CatalogKinds.CharacterDefinition, pair.Value);
            result[pair.Key] = new ActiveCharacterDefinitionEntry(pair.Value, payload);
        }

        return result;
    }

    private static async Task<HashSet<string>> LoadActiveOriginIdsAsync(
        IDramaCatalogStore store,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        var scoped = await LoadScopedEntriesAsync(store, CatalogKinds.OriginType, scenarioId, cancellationToken);
        return new HashSet<string>(scoped.Keys, StringComparer.Ordinal);
    }

    private static async Task ValidateExplicitOriginsActiveAsync(
        IDramaCatalogStore store,
        IReadOnlyDictionary<string, string?>? pairOrigins,
        HashSet<string> activeOriginIds,
        CancellationToken cancellationToken)
    {
        if (pairOrigins is null)
        {
            return;
        }

        foreach (var entry in pairOrigins)
        {
            if (entry.Value is null || string.IsNullOrWhiteSpace(entry.Value))
            {
                continue;
            }

            if (activeOriginIds.Contains(entry.Value))
            {
                continue;
            }

            var current = await store.GetCurrentAsync(CatalogKinds.OriginType, entry.Value, cancellationToken);
            if (current is null || current.Status != DramaCatalogStatus.Active)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{CatalogKinds.OriginType}', EntryId='{entry.Value}': origin is missing or inactive and "
                    + "cannot be pinned for this session.");
            }

            activeOriginIds.Add(current.EntryId);
        }
    }

    private static async Task<DramaCatalogEntry> RequireActiveCatalogEntryAsync(
        IDramaCatalogStore store,
        string kind,
        string entryId,
        string scenarioId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(entryId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{kind}', EntryId='': required catalog entry id is blank.");
        }

        var scoped = await FindScopedEntryAsync(store, kind, entryId, scenarioId, cancellationToken);
        if (scoped is not null)
        {
            return scoped;
        }

        var current = await store.GetCurrentAsync(kind, entryId, cancellationToken);
        if (current is null || current.Status != DramaCatalogStatus.Active)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{kind}', EntryId='{entryId}': required catalog entry is missing or inactive and cannot be pinned.");
        }

        return current;
    }

    private static async Task<SortedDictionary<string, DramaCatalogEntry>> LoadScopedEntriesAsync(
        IDramaCatalogStore store,
        string kind,
        string scenarioId,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? extraScopes = null)
    {
        var result = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);
        foreach (var entry in await store.QueryAsync(kind, "Global", DramaCatalogStatus.Active, cancellationToken))
        {
            result[entry.EntryId] = entry;
        }

        if (!string.IsNullOrWhiteSpace(scenarioId))
        {
            foreach (var entry in await store.QueryAsync(kind, ScenarioScope(scenarioId), DramaCatalogStatus.Active, cancellationToken))
            {
                result[entry.EntryId] = entry;
            }
        }

        if (extraScopes is not null)
        {
            foreach (var scope in extraScopes)
            {
                foreach (var entry in await store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken))
                {
                    result[entry.EntryId] = entry;
                }
            }
        }

        return result;
    }

    private static IReadOnlyDictionary<string, string?> ProfileWordsFrom(CharacterPhysicalAttributes attributes)
        => new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["sex.endowmentLength"] = attributes.EndowmentLength,
            ["sex.endowmentGirth"] = attributes.EndowmentGirth,
            ["sex.stamina"] = attributes.Stamina,
            ["sex.recovery"] = attributes.Recovery,
            ["sex.ejaculationIntensity"] = attributes.EjaculationIntensity,
            ["sex.vaginalTightness"] = attributes.ResolvedFemaleGenitalia(),
            ["sex.lubrication"] = attributes.Lubrication,
            ["sex.sensitivity"] = attributes.Sensitivity,
        };

    /// <summary>
    /// B-193 8.2: the preset choices the creation step offers. They use the same role-filtered lists the genesis review
    /// screen shows (one source for the filtering rule), resolved through the label projection so the picker never shows a
    /// raw preset id.
    /// </summary>
    private static async Task<IReadOnlyList<DramaCastPresetOptions>> LoadCastPresetOptionsAsync(
        IDramaCatalogStore store,
        ScenarioSetup setup,
        IReadOnlyList<DramaCastControlOption> cast,
        GenesisReviewLabels labels,
        CancellationToken cancellationToken)
    {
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
        if (entry is null || entry.Status != DramaCatalogStatus.Active)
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

/// <summary>
/// D-527 Phase 6 Slice 6B (I-67): live stateful model backing <c>DramaSessionOptions.razor</c>'s per-session other-man
/// add/remove and per-<c>AgentId</c> preset/speech pickers. Keeping this state in a single testable model guarantees
/// the Blazor component and automated UI tests exercise the exact same add/remove, bound-checking, and override-cleanup
/// rules without duplicating logic.
/// </summary>
public sealed class DramaSessionOptionsModel
{
    private readonly List<SessionCastEdit> _castEdits = [];
    private readonly Dictionary<string, string> _personalityPreset = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _sexualSelfPreset = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _speechVocal = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _speechExplicit = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _speechAdoration = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _speechHusbandReference = new(StringComparer.Ordinal);

    public DramaSessionOptionsModel(DramaSessionOptionSet options, string? personaAgentId = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        Options = options;
        PersonaAgentId = string.IsNullOrWhiteSpace(personaAgentId) ? null : personaAgentId;
    }

    public DramaSessionOptionSet Options { get; private set; }

    public string? PersonaAgentId { get; set; }

    public IReadOnlyList<SessionCastEdit> CastEdits => _castEdits;

    public IReadOnlyList<CastMember> CurrentOtherMen
    {
        get
        {
            var result = new List<CastMember>();
            if (Options.EffectiveSetup is null)
            {
                return result;
            }

            foreach (var member in Options.EffectiveSetup.Cast)
            {
                if (DramaRoles.IsOtherMan(member.Role))
                {
                    result.Add(member);
                }
            }

            return result;
        }
    }

    public int OtherManCount => CurrentOtherMen.Count;

    public int MaxOtherMen => Options.MaxOtherMen;

    public bool IsAtOtherManCapacity => OtherManCount >= MaxOtherMen;

    public IReadOnlyList<DramaOtherManCandidate> CandidateOtherMen
        => Options.CandidateOtherMen is null ? [] : Options.CandidateOtherMen;

    public IReadOnlyList<DramaLocationOption> Locations
        => Options.Locations is null ? [] : Options.Locations;

    public IReadOnlyList<DramaOriginOption> OriginTypes
        => Options.OriginTypes is null ? [] : Options.OriginTypes;

    public IReadOnlyList<CastMember> RequiredPairPartners
        => Options.EffectiveSetup is null ? [] : SessionCastBuilder.RequiredPairPartners(Options.EffectiveSetup);

    public bool CanRemoveOtherMan(string agentId)
    {
        if (OtherManCount <= SessionCastBuilder.MinimumStartingOtherMen)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(PersonaAgentId)
            && string.Equals(PersonaAgentId, agentId, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var member in CurrentOtherMen)
        {
            if (string.Equals(member.AgentId, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public string? StartLocationLabel(string agentId)
    {
        if (Options.EffectiveSetup is null)
        {
            return null;
        }

        string? locationId = null;
        foreach (var presence in Options.EffectiveSetup.StartPresence)
        {
            if (string.Equals(presence.AgentId, agentId, StringComparison.Ordinal))
            {
                locationId = presence.LocationId;
                break;
            }
        }

        if (locationId is null)
        {
            return null;
        }

        foreach (var location in Locations)
        {
            if (string.Equals(location.LocationId, locationId, StringComparison.Ordinal))
            {
                return location.Label;
            }
        }

        return locationId;
    }

    public async Task<DramaSessionOptionSet> AddOtherManAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        SessionOtherManAddition addition,
        CancellationToken cancellationToken = default)
    {
        var updated = await DramaSessionCreation.AddOtherManAsync(store, scenario, Options, addition, cancellationToken);
        Options = updated;
        _castEdits.Add(SessionCastEdit.Add(addition));
        return updated;
    }

    public async Task<DramaSessionOptionSet> RemoveOtherManAsync(
        IDramaCatalogStore store,
        Scenario scenario,
        string agentId,
        CancellationToken cancellationToken = default)
    {
        var updated = await DramaSessionCreation.RemoveOtherManAsync(
            store,
            scenario,
            Options,
            agentId,
            PersonaAgentId,
            cancellationToken);
        Options = updated;
        _castEdits.Add(SessionCastEdit.Remove(agentId));
        ClearAgentOverrides(agentId);
        return updated;
    }

    public void SetPersonalityPreset(string agentId, string? value) => SetValue(_personalityPreset, agentId, value);

    public void SetSexualSelfPreset(string agentId, string? value) => SetValue(_sexualSelfPreset, agentId, value);

    public void SetSpeechVocal(string agentId, string? value) => SetValue(_speechVocal, agentId, value);

    public void SetSpeechExplicit(string agentId, string? value) => SetValue(_speechExplicit, agentId, value);

    public void SetSpeechAdoration(string agentId, string? value) => SetValue(_speechAdoration, agentId, value);

    public void SetSpeechHusbandReference(string agentId, string? value) => SetValue(_speechHusbandReference, agentId, value);

    public string GetPersonalityPreset(string agentId) => GetValue(_personalityPreset, agentId);

    public string GetSexualSelfPreset(string agentId) => GetValue(_sexualSelfPreset, agentId);

    public string GetSpeechVocal(string agentId) => GetValue(_speechVocal, agentId);

    public string GetSpeechExplicit(string agentId) => GetValue(_speechExplicit, agentId);

    public string GetSpeechAdoration(string agentId) => GetValue(_speechAdoration, agentId);

    public string GetSpeechHusbandReference(string agentId) => GetValue(_speechHusbandReference, agentId);

    public void ClearAgentOverrides(string agentId)
    {
        _personalityPreset.Remove(agentId);
        _sexualSelfPreset.Remove(agentId);
        _speechVocal.Remove(agentId);
        _speechExplicit.Remove(agentId);
        _speechAdoration.Remove(agentId);
        _speechHusbandReference.Remove(agentId);
    }

    public IReadOnlyDictionary<string, SessionPresetOverride>? BuildPresetOverrides()
    {
        var result = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal);
        foreach (var character in Options.CastPresets)
        {
            _personalityPreset.TryGetValue(character.AgentId, out var personality);
            _sexualSelfPreset.TryGetValue(character.AgentId, out var sexualSelf);
            _speechVocal.TryGetValue(character.AgentId, out var vocal);
            _speechExplicit.TryGetValue(character.AgentId, out var explicitBand);
            _speechAdoration.TryGetValue(character.AgentId, out var adoration);
            _speechHusbandReference.TryGetValue(character.AgentId, out var husbandReference);
            if (string.IsNullOrEmpty(personality) && string.IsNullOrEmpty(sexualSelf)
                && string.IsNullOrEmpty(vocal) && string.IsNullOrEmpty(explicitBand)
                && string.IsNullOrEmpty(adoration) && string.IsNullOrEmpty(husbandReference))
            {
                continue;
            }

            result[character.AgentId] = new SessionPresetOverride(
                string.IsNullOrEmpty(personality) ? null : personality,
                string.IsNullOrEmpty(sexualSelf) ? null : sexualSelf,
                int.TryParse(vocal, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var vocalBand) ? vocalBand : null,
                int.TryParse(explicitBand, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var explicitValue) ? explicitValue : null,
                string.IsNullOrEmpty(adoration) ? null : Enum.Parse<SpeechAdoration>(adoration),
                string.IsNullOrEmpty(husbandReference) ? null : Enum.Parse<SpeechHusbandReference>(husbandReference));
        }

        return result.Count == 0 ? null : result;
    }

    private static void SetValue(Dictionary<string, string> map, string agentId, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            map.Remove(agentId);
            return;
        }

        map[agentId] = value;
    }

    private static string GetValue(IReadOnlyDictionary<string, string> map, string agentId)
        => map.TryGetValue(agentId, out var value) ? value : string.Empty;
}
