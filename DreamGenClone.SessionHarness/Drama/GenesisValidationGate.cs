using System.Globalization;
using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;

namespace DreamGenClone.SessionHarness.Drama;

/// <summary>One check produced by <see cref="GenesisValidationGate"/> before step 1 runs.</summary>
internal sealed record GenesisValidationCheck(
    string CheckId,
    string Category,
    bool Passed,
    string Detail);

/// <summary>
/// D-527 Phase 7 Slice 7B (Handoff 09 §5.3): mandatory pre-step-1 validation result for fresh-genesis harness sessions.
/// Any failure yields <see cref="VerdictFailed"/> (<c>GenesisValidationFailed</c>) so the run stops before burning any
/// LLM render call.
/// </summary>
internal sealed record GenesisValidationReport(
    string SessionId,
    string Verdict,
    bool Passed,
    IReadOnlyList<GenesisValidationCheck> Checks,
    IReadOnlyList<string> Failures)
{
    internal const string VerdictPassed = "Passed";
    internal const string VerdictFailed = "GenesisValidationFailed";
}

/// <summary>Caller expectations checked by <see cref="GenesisValidationGate.ValidateAsync"/>.</summary>
internal sealed record GenesisValidationExpectations(
    IReadOnlyList<string>? ExpectedAgentIds = null,
    IReadOnlyDictionary<string, SessionPresetOverride>? RequestedPresetOverrides = null,
    bool RequireBodyForCast = false,
    bool RequireWardrobeForCast = false);

/// <summary>
/// D-527 Phase 7 Slice 7B (I-66, Handoff 09 §5.3): mandatory five-part gate executed after
/// <c>AcceptGenesisAsync</c> and strictly BEFORE step 1 plays:
/// <list type="number">
/// <item>Cast completeness &amp; capacity (<see cref="ScenarioCastValidator"/>, exact requested <c>AgentId</c>s,
/// <c>Role</c>, <c>CharacterDefinitionId</c>, <c>Body</c>, <c>Wardrobe</c>);</item>
/// <item>Preset landing &amp; range compliance (<c>PresetRefs</c> matches every requested preset; sampled dimensions
/// inside merged preset ranges);</item>
/// <item>Dyad &amp; origin completeness (every required pair seeded with non-null <c>OriginTypeId</c> and finite
/// attraction vector);</item>
/// <item>Catalog pin completeness (every required kind pinned &amp; active, explicitly verifying
/// <see cref="CatalogKinds.EncounterPolicy"/> — I-57 guard);</item>
/// <item>Step-0 determinism (<see cref="DramaReplayer.ReplayToAsync"/> at step 0 matches
/// <see cref="DramaSessionRecord.HeadStateHash"/>).</item>
/// </list>
/// Zero fallbacks: any missing session, seed, setup, pin, preset, or hash match records a named failure and produces
/// <see cref="GenesisValidationReport.VerdictFailed"/>.
/// </summary>
internal static class GenesisValidationGate
{
    internal static readonly string[] RequiredPinnedKinds =
    [
        CatalogKinds.EngineSettings,
        CatalogKinds.ScenarioSetup,
        CatalogKinds.TimeframeProfile,
        CatalogKinds.CharacterDefinition,
        CatalogKinds.CharacterPreset,
        CatalogKinds.OriginType,
        CatalogKinds.FactType,
        CatalogKinds.Storylet,
        CatalogKinds.ActBudgetPolicy,
        CatalogKinds.ActBudgetPolicyPacket,
        CatalogKinds.EncounterPolicy,
    ];

    internal static async Task<GenesisValidationReport> ValidateAsync(
        IDramaSessionStore sessionStore,
        IDramaJournalStore journal,
        IDramaCatalogStore catalog,
        DramaReplayer replayer,
        string sessionId,
        GenesisValidationExpectations? expectations = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sessionStore);
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(replayer);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var checks = new List<GenesisValidationCheck>(5);
        var failures = new List<string>();

        var session = await sessionStore.GetSessionAsync(sessionId, cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            Record(checks, failures, "genesis.session", "Session", false,
                $"Drama session '{sessionId}' does not exist in session store.");
            return BuildReport(sessionId, checks, failures);
        }

        var seedRecord = await sessionStore.GetSeedAsync(sessionId, cancellationToken).ConfigureAwait(false);
        if (seedRecord is null || seedRecord.Status != GenesisSeedStatus.Accepted)
        {
            var statusText = seedRecord is null ? "missing" : seedRecord.Status.ToString();
            Record(checks, failures, "genesis.seed", "Seed", false,
                $"Session '{sessionId}' does not have an Accepted genesis seed (actual: {statusText}).");
            return BuildReport(sessionId, checks, failures);
        }

        GenesisSeed? seed;
        try
        {
            seed = JsonSerializer.Deserialize<GenesisSeed>(seedRecord.SeedJson, DramaJson.Options);
        }
        catch (JsonException ex)
        {
            Record(checks, failures, "genesis.seed", "Seed", false,
                $"Session '{sessionId}' has unreadable SeedJson: {ex.Message}");
            return BuildReport(sessionId, checks, failures);
        }

        if (seed is null)
        {
            Record(checks, failures, "genesis.seed", "Seed", false,
                $"Session '{sessionId}' SeedJson deserialized to null.");
            return BuildReport(sessionId, checks, failures);
        }

        SessionSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize<SessionSettings>(session.SettingsJson, DramaJson.Options);
        }
        catch (JsonException ex)
        {
            Record(checks, failures, "genesis.settings", "Settings", false,
                $"Session '{sessionId}' has unreadable SettingsJson: {ex.Message}");
            return BuildReport(sessionId, checks, failures);
        }

        if (settings is null)
        {
            Record(checks, failures, "genesis.settings", "Settings", false,
                $"Session '{sessionId}' SettingsJson deserialized to null.");
            return BuildReport(sessionId, checks, failures);
        }

        var (setup, setupError) = await LoadSetupAsync(session, catalog, cancellationToken).ConfigureAwait(false);
        if (setup is null)
        {
            Record(checks, failures, "genesis.setup", "Setup", false, setupError!);
            return BuildReport(sessionId, checks, failures);
        }

        // Check 5 runs early enough to provide step-0 replayed state to checks 1 & 3 without assuming replay succeeds.
        var (replayCheck, replayedState) = await ValidateStepZeroDeterminismAsync(
            session, journal, replayer, cancellationToken).ConfigureAwait(false);

        var castCheck = await ValidateCastCompletenessAsync(
            session, setup, seed, replayedState, catalog, expectations, cancellationToken).ConfigureAwait(false);
        var presetCheck = await ValidatePresetLandingAndRangesAsync(
            seed, settings, catalog, expectations, cancellationToken).ConfigureAwait(false);
        var dyadCheck = await ValidateDyadsAndOriginsAsync(
            setup, seed, replayedState, catalog, cancellationToken).ConfigureAwait(false);
        var pinCheck = await ValidateCatalogPinsAsync(
            session, setup, seed, catalog, cancellationToken).ConfigureAwait(false);

        AddResult(checks, failures, castCheck);
        AddResult(checks, failures, presetCheck);
        AddResult(checks, failures, dyadCheck);
        AddResult(checks, failures, pinCheck);
        AddResult(checks, failures, replayCheck);

        return BuildReport(sessionId, checks, failures);
    }

    private static async Task<(ScenarioSetup? Setup, string? Error)> LoadSetupAsync(
        DramaSessionRecord session,
        IDramaCatalogStore catalog,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(session.ResolvedSetupJson))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<ScenarioSetup>(session.ResolvedSetupJson, DramaJson.Options);
                if (parsed is null)
                {
                    return (null, $"Session '{session.SessionId}' ResolvedSetupJson deserialized to null.");
                }

                return (parsed, null);
            }
            catch (JsonException ex)
            {
                return (null, $"Session '{session.SessionId}' ResolvedSetupJson is unreadable: {ex.Message}");
            }
        }

        var scope = "Scenario:" + session.ScenarioId;
        var entries = await catalog.QueryAsync(
            CatalogKinds.ScenarioSetup, scope, DramaCatalogStatus.Active, cancellationToken).ConfigureAwait(false);
        var exact = entries.Where(e => string.Equals(e.Scope, scope, StringComparison.Ordinal)).ToList();
        if (exact.Count != 1)
        {
            return (null,
                $"Session '{session.SessionId}' has no ResolvedSetupJson and catalog has {exact.Count} active ScenarioSetup entries in scope '{scope}'.");
        }

        try
        {
            var payload = PayloadSchemaValidator.Validate(exact[0].Kind, exact[0].EntryId, exact[0].PayloadJson);
            return payload is ScenarioSetup setup
                ? (setup, null)
                : (null, $"Catalog entry '{exact[0].EntryId}' is not a ScenarioSetup payload.");
        }
        catch (DramaConfigurationException ex)
        {
            return (null, $"{ex.Code}: {ex.Message}");
        }
    }

    private static async Task<GenesisValidationCheck> ValidateCastCompletenessAsync(
        DramaSessionRecord session,
        ScenarioSetup setup,
        GenesisSeed seed,
        DramaState? stepZeroState,
        IDramaCatalogStore catalog,
        GenesisValidationExpectations? expectations,
        CancellationToken cancellationToken)
    {
        var issues = new List<string>();
        try
        {
            ScenarioCastValidator.Validate(setup, session.ScenarioId);
        }
        catch (DramaConfigurationException ex)
        {
            issues.Add($"{ex.Code}: {ex.Message}");
        }

        var otherCount = setup.Cast.Count(member => DramaRoles.IsOtherMan(member.Role));
        if (otherCount < SessionCastBuilder.MinimumStartingOtherMen)
        {
            issues.Add(
                $"Other-man cast count is {otherCount}, below DQ-15=B minimum {SessionCastBuilder.MinimumStartingOtherMen}.");
        }

        var setupById = new Dictionary<string, CastMember>(StringComparer.Ordinal);
        foreach (var member in setup.Cast)
        {
            if (string.IsNullOrWhiteSpace(member.AgentId)
                || string.IsNullOrWhiteSpace(member.Role)
                || string.IsNullOrWhiteSpace(member.CharacterDefinitionId))
            {
                issues.Add(
                    $"CastMember '{member.AgentId}' has blank AgentId, Role, or CharacterDefinitionId.");
                continue;
            }

            if (!setupById.TryAdd(member.AgentId, member))
            {
                issues.Add($"Duplicate CastMember AgentId '{member.AgentId}' in ScenarioSetup.Cast.");
            }
        }

        var seedById = new Dictionary<string, AgentSeed>(StringComparer.Ordinal);
        foreach (var agent in seed.Agents)
        {
            if (!seedById.TryAdd(agent.AgentId, agent))
            {
                issues.Add($"Duplicate AgentSeed AgentId '{agent.AgentId}' in accepted GenesisSeed.");
            }

            if (!setupById.TryGetValue(agent.AgentId, out var member))
            {
                issues.Add(
                    $"GEN-011: seed agent '{agent.AgentId}' is not in ScenarioSetup.Cast (genesis must never invent cast).");
                continue;
            }

            if (!string.Equals(agent.Role, member.Role, StringComparison.Ordinal))
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' seed role '{agent.Role}' disagrees with cast role '{member.Role}'.");
            }

            if (!string.Equals(agent.CharacterDefinitionId, member.CharacterDefinitionId, StringComparison.Ordinal))
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' seed CharacterDefinitionId '{agent.CharacterDefinitionId}' disagrees with cast '{member.CharacterDefinitionId}'.");
            }
        }

        foreach (var member in setup.Cast)
        {
            if (member.Principal && !seedById.ContainsKey(member.AgentId))
            {
                issues.Add($"Principal cast member '{member.AgentId}' is missing from GenesisSeed.Agents.");
            }

            if (stepZeroState is not null && member.Principal && !stepZeroState.Agents.ContainsKey(member.AgentId))
            {
                issues.Add($"Principal cast member '{member.AgentId}' is missing from step-0 DramaState.Agents.");
            }

            if (expectations is not null && expectations.RequireBodyForCast && string.IsNullOrWhiteSpace(member.Body))
            {
                issues.Add($"Cast member '{member.AgentId}' has no resolved Body line.");
            }

            if (expectations is not null
                && expectations.RequireWardrobeForCast
                && (member.Wardrobe is null || member.Wardrobe.Catalogue.Count == 0))
            {
                issues.Add($"Cast member '{member.AgentId}' has no resolved Wardrobe catalogue.");
            }

            if (member.Wardrobe is not null)
            {
                foreach (var garment in member.Wardrobe.Catalogue)
                {
                    if (string.IsNullOrWhiteSpace(garment.AssetId) || string.IsNullOrWhiteSpace(garment.Name))
                    {
                        issues.Add(
                            $"Cast member '{member.AgentId}' has a Wardrobe garment entry with blank AssetId or Name.");
                    }
                }
            }

            var defEntry = await catalog.GetCurrentAsync(
                CatalogKinds.CharacterDefinition, member.CharacterDefinitionId, cancellationToken).ConfigureAwait(false);
            if (defEntry is null || defEntry.Status != DramaCatalogStatus.Active)
            {
                issues.Add(
                    $"Cast member '{member.AgentId}' references CharacterDefinition '{member.CharacterDefinitionId}' which is missing or inactive.");
            }
            else if (seedById.TryGetValue(member.AgentId, out var seededAgent))
            {
                var defPayload = PayloadSchemaValidator.Validate(defEntry.Kind, defEntry.EntryId, defEntry.PayloadJson);
                if (defPayload is CharacterDefinition definition)
                {
                    var seededHard = seededAgent.Limits.Where(l => l.Hard).Select(l => l.Tag).ToList();
                    if (!seededHard.SequenceEqual(definition.HardLimits, StringComparer.Ordinal))
                    {
                        issues.Add(
                            $"O-16: agent '{member.AgentId}' hard limits [{string.Join(", ", seededHard)}] do not match CharacterDefinition [{string.Join(", ", definition.HardLimits)}].");
                    }
                }
            }
        }

        if (expectations is not null && expectations.ExpectedAgentIds is { Count: > 0 } expectedIds)
        {
            foreach (var expectedId in expectedIds)
            {
                if (!setupById.ContainsKey(expectedId))
                {
                    issues.Add($"Expected cast agent '{expectedId}' is missing from ScenarioSetup.Cast.");
                }

                if (!seedById.ContainsKey(expectedId))
                {
                    issues.Add($"Expected cast agent '{expectedId}' is missing from GenesisSeed.Agents.");
                }
            }

            var expectedSet = new HashSet<string>(expectedIds, StringComparer.Ordinal);
            foreach (var member in setup.Cast)
            {
                if (member.Principal && !expectedSet.Contains(member.AgentId))
                {
                    issues.Add($"Unexpected principal cast agent '{member.AgentId}' was not in requested cast.");
                }
            }
        }

        var bodyCount = setup.Cast.Count(m => !string.IsNullOrWhiteSpace(m.Body));
        var wardrobeCount = setup.Cast.Count(m => m.Wardrobe is { Catalogue.Count: > 0 });
        return issues.Count == 0
            ? new GenesisValidationCheck(
                "genesis.cast",
                "CastCompletenessAndCapacity",
                true,
                $"Cast valid: {setup.Cast.Count} member(s), {otherCount}/{setup.MaxOtherMen} other man/men, "
                + $"body resolved={bodyCount}/{setup.Cast.Count}, wardrobe resolved={wardrobeCount}/{setup.Cast.Count}.")
            : new GenesisValidationCheck(
                "genesis.cast",
                "CastCompletenessAndCapacity",
                false,
                string.Join(" | ", issues));
    }

    private static async Task<GenesisValidationCheck> ValidatePresetLandingAndRangesAsync(
        GenesisSeed seed,
        SessionSettings settings,
        IDramaCatalogStore catalog,
        GenesisValidationExpectations? expectations,
        CancellationToken cancellationToken)
    {
        var issues = new List<string>();

        foreach (var diagnostic in seed.Diagnostics)
        {
            if (diagnostic.BlocksStart)
            {
                issues.Add($"Blocking genesis diagnostic {diagnostic.Code}: {diagnostic.Message}");
            }
        }

        var expectedOverrides = MergeExpectedOverrides(settings.PresetOverrides, expectations?.RequestedPresetOverrides);
        var seedById = seed.Agents.ToDictionary(agent => agent.AgentId, StringComparer.Ordinal);

        foreach (var pair in expectedOverrides)
        {
            if (!seedById.TryGetValue(pair.Key, out var agent))
            {
                issues.Add($"Requested preset override agent '{pair.Key}' is absent from GenesisSeed.Agents.");
                continue;
            }

            var requested = pair.Value;
            if (!string.IsNullOrWhiteSpace(requested.PersonalityPresetId)
                && !string.Equals(agent.PresetRefs.Personality, requested.PersonalityPresetId, StringComparison.Ordinal))
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' requested Personality preset '{requested.PersonalityPresetId}', but landed '{agent.PresetRefs.Personality}'.");
            }

            if (!string.IsNullOrWhiteSpace(requested.SexualSelfPresetId)
                && !string.Equals(agent.PresetRefs.SexualSelf, requested.SexualSelfPresetId, StringComparison.Ordinal))
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' requested SexualSelf preset '{requested.SexualSelfPresetId}', but landed '{agent.PresetRefs.SexualSelf}'.");
            }

            if (requested.SpeechVocal is int expectedVocal && agent.SpeechVocal != expectedVocal)
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' requested SpeechVocal={expectedVocal}, but landed '{agent.SpeechVocal}'.");
            }

            if (requested.SpeechExplicit is int expectedExplicit && agent.SpeechExplicit != expectedExplicit)
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' requested SpeechExplicit={expectedExplicit}, but landed '{agent.SpeechExplicit}'.");
            }

            if (requested.SpeechAdoration is SpeechAdoration expectedAdoration && agent.SpeechAdoration != expectedAdoration)
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' requested SpeechAdoration={expectedAdoration}, but landed '{agent.SpeechAdoration}'.");
            }

            if (requested.SpeechHusbandReference is SpeechHusbandReference expectedHusbandRef
                && agent.SpeechHusbandReference != expectedHusbandRef)
            {
                issues.Add(
                    $"Agent '{agent.AgentId}' requested SpeechHusbandReference={expectedHusbandRef}, but landed '{agent.SpeechHusbandReference}'.");
            }
        }

        foreach (var agent in seed.Agents)
        {
            var selections = new List<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)>();
            await AddPresetSelectionAsync(agent, agent.PresetRefs.Personality, PresetLayer.Personality, catalog, selections, issues, cancellationToken)
                .ConfigureAwait(false);
            await AddPresetSelectionAsync(agent, agent.PresetRefs.SexualSelf, PresetLayer.SexualSelf, catalog, selections, issues, cancellationToken)
                .ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(agent.PresetRefs.Circumstance))
            {
                await AddPresetSelectionAsync(agent, agent.PresetRefs.Circumstance, PresetLayer.Circumstance, catalog, selections, issues, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (selections.Count == 0)
            {
                continue;
            }

            SortedDictionary<string, EffectivePresetRange> merged;
            try
            {
                merged = GenesisPresetRanges.Merge(selections);
            }
            catch (DramaConfigurationException ex)
            {
                issues.Add($"Agent '{agent.AgentId}' preset merge failed ({ex.Code}): {ex.Message}");
                continue;
            }

            var narrow = new SortedDictionary<string, DimensionRange>(StringComparer.Ordinal);
            var defEntry = await catalog.GetCurrentAsync(
                CatalogKinds.CharacterDefinition, agent.CharacterDefinitionId, cancellationToken).ConfigureAwait(false);
            if (defEntry is not null && defEntry.Status == DramaCatalogStatus.Active)
            {
                var payload = PayloadSchemaValidator.Validate(defEntry.Kind, defEntry.EntryId, defEntry.PayloadJson);
                if (payload is CharacterDefinition definition && definition.Narrow is not null)
                {
                    foreach (var n in definition.Narrow)
                    {
                        narrow[n.Path] = n;
                    }
                }
            }

            foreach (var dim in agent.Dimensions)
            {
                var spec = DimensionRegistry.ResolveNumericSpec("agent", dim.Key.Split('.'));
                if (spec is null)
                {
                    issues.Add($"Agent '{agent.AgentId}' has unknown dimension '{dim.Key}'.");
                    continue;
                }

                if (dim.Value < spec.Min || dim.Value > spec.Max)
                {
                    issues.Add(
                        $"Agent '{agent.AgentId}' dimension '{dim.Key}'={dim.Value.ToString(CultureInfo.InvariantCulture)} outside registry [{spec.Min}, {spec.Max}].");
                    continue;
                }

                if (!merged.TryGetValue(dim.Key, out var effective))
                {
                    continue;
                }

                var range = effective.Range;
                if (narrow.TryGetValue(dim.Key, out var narrowed))
                {
                    range = narrowed;
                }

                if (dim.Value < range.Min || dim.Value > range.Max)
                {
                    issues.Add(
                        $"Agent '{agent.AgentId}' dimension '{dim.Key}'={dim.Value.ToString(CultureInfo.InvariantCulture)} "
                        + $"outside preset '{effective.PresetId}' range [{range.Min}, {range.Max}].");
                }
            }
        }

        return issues.Count == 0
            ? new GenesisValidationCheck(
                "genesis.presets",
                "PresetLandingAndRangeCompliance",
                true,
                $"All {seed.Agents.Count} agent(s) matched requested presets ({expectedOverrides.Count} override(s)) and landed inside merged preset ranges.")
            : new GenesisValidationCheck(
                "genesis.presets",
                "PresetLandingAndRangeCompliance",
                false,
                string.Join(" | ", issues));
    }

    private static async Task<GenesisValidationCheck> ValidateDyadsAndOriginsAsync(
        ScenarioSetup setup,
        GenesisSeed seed,
        DramaState? stepZeroState,
        IDramaCatalogStore catalog,
        CancellationToken cancellationToken)
    {
        var issues = new List<string>();
        var seedDyads = new Dictionary<string, DyadSeed>(StringComparer.Ordinal);
        foreach (var dyad in seed.Dyads)
        {
            var key = GenesisCollections.DirectedKey(dyad.A, dyad.B);
            if (!seedDyads.TryAdd(key, dyad))
            {
                issues.Add($"Duplicate DyadSeed '{key}'.");
            }

            if (dyad.Vector.Count == 0)
            {
                issues.Add($"Dyad '{key}' has an empty attraction/relationship vector.");
            }
            else
            {
                foreach (var dim in GenesisDimensions.SymmetricDyadDimensions)
                {
                    if (!dyad.Vector.ContainsKey(dim))
                    {
                        issues.Add($"Dyad '{key}' is missing required symmetric dimension '{dim}'.");
                    }
                }

                foreach (var dim in GenesisDimensions.DirectedDyadDimensions)
                {
                    if (string.Equals(dim, "power", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!dyad.Vector.ContainsKey(dim))
                    {
                        issues.Add($"Dyad '{key}' is missing required directed dimension '{dim}'.");
                    }
                }

                foreach (var entry in dyad.Vector)
                {
                    if (entry.Value < 0m || entry.Value > 100m)
                    {
                        issues.Add(
                            $"Dyad '{key}' dimension '{entry.Key}'={entry.Value.ToString(CultureInfo.InvariantCulture)} is outside 0..100.");
                    }
                }
            }

            if (stepZeroState is not null && !stepZeroState.Dyads.ContainsKey(key))
            {
                issues.Add($"Dyad '{key}' is present in GenesisSeed but missing from step-0 DramaState.Dyads.");
            }
        }

        // Every configured pair in setup.Pairs must have BOTH directed dyads with non-null active OriginTypeId.
        foreach (var pair in setup.Pairs)
        {
            var forwardKey = GenesisCollections.DirectedKey(pair.A, pair.B);
            var reverseKey = GenesisCollections.DirectedKey(pair.B, pair.A);

            if (!seedDyads.TryGetValue(forwardKey, out var forward))
            {
                issues.Add($"Required pair '{forwardKey}' is missing from GenesisSeed.Dyads.");
            }
            else
            {
                await ValidateOriginActiveAsync(forwardKey, forward.OriginTypeId, catalog, issues, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (!seedDyads.TryGetValue(reverseKey, out var reverse))
            {
                issues.Add($"Required reverse pair '{reverseKey}' is missing from GenesisSeed.Dyads.");
            }
            else
            {
                await ValidateOriginActiveAsync(reverseKey, reverse.OriginTypeId, catalog, issues, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        // Every marriage couple must have both directed spouse dyads in seed and step-0 state.
        foreach (var couple in setup.Couples)
        {
            var ab = GenesisCollections.DirectedKey(couple.A, couple.B);
            var ba = GenesisCollections.DirectedKey(couple.B, couple.A);
            if (!seedDyads.ContainsKey(ab))
            {
                issues.Add($"Required couple dyad '{ab}' is missing from GenesisSeed.Dyads.");
            }

            if (!seedDyads.ContainsKey(ba))
            {
                issues.Add($"Required couple dyad '{ba}' is missing from GenesisSeed.Dyads.");
            }
        }

        // Every other man must have both directed dyads with the wife; every additional pair in setup.Pairs
        // (including all DQ-18=A husband/other-man pairs added by SessionCastBuilder) was already verified above
        // in both directions with non-null active OriginTypeId.
        var wives = setup.Cast.Where(m => string.Equals(m.Role, DramaRoles.Wife, StringComparison.Ordinal)).ToList();
        var otherMen = setup.Cast.Where(m => DramaRoles.IsOtherMan(m.Role)).ToList();
        foreach (var wife in wives)
        {
            foreach (var man in otherMen)
            {
                var ab = GenesisCollections.DirectedKey(wife.AgentId, man.AgentId);
                var ba = GenesisCollections.DirectedKey(man.AgentId, wife.AgentId);
                if (!seedDyads.ContainsKey(ab))
                {
                    issues.Add($"Required wife/other-man directed dyad '{ab}' is missing from GenesisSeed.Dyads.");
                }

                if (!seedDyads.ContainsKey(ba))
                {
                    issues.Add($"Required other-man/wife directed dyad '{ba}' is missing from GenesisSeed.Dyads.");
                }
            }
        }

        return issues.Count == 0
            ? new GenesisValidationCheck(
                "genesis.dyads",
                "DyadAndOriginCompleteness",
                true,
                $"All {setup.Pairs.Count} setup pair(s) and {seed.Dyads.Count} directed dyad(s) have active OriginTypeIds and complete finite vectors.")
            : new GenesisValidationCheck(
                "genesis.dyads",
                "DyadAndOriginCompleteness",
                false,
                string.Join(" | ", issues));
    }

    private static async Task<GenesisValidationCheck> ValidateCatalogPinsAsync(
        DramaSessionRecord session,
        ScenarioSetup setup,
        GenesisSeed seed,
        IDramaCatalogStore catalog,
        CancellationToken cancellationToken)
    {
        var issues = new List<string>();
        SortedDictionary<string, SortedDictionary<string, int>>? pinned;
        try
        {
            pinned = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
                session.PinnedCatalogJson, DramaJson.Options);
        }
        catch (JsonException ex)
        {
            return new GenesisValidationCheck(
                "genesis.pins",
                "CatalogPinCompleteness",
                false,
                $"PinnedCatalogJson is unreadable: {ex.Message}");
        }

        if (pinned is null || pinned.Count == 0)
        {
            return new GenesisValidationCheck(
                "genesis.pins",
                "CatalogPinCompleteness",
                false,
                "PinnedCatalogJson is empty; no catalog kinds are pinned.");
        }

        foreach (var kind in RequiredPinnedKinds)
        {
            if (!pinned.TryGetValue(kind, out var entries) || entries.Count == 0)
            {
                var hint = string.Equals(kind, CatalogKinds.EncounterPolicy, StringComparison.Ordinal)
                    ? " (I-57 EncounterPolicy pin guard)"
                    : string.Empty;
                issues.Add($"Required catalog kind '{kind}' is missing or empty in PinnedCatalogJson{hint}.");
            }
        }

        // Verify every cast CharacterDefinition, every agent's chosen presets, and every dyad OriginTypeId are pinned.
        foreach (var member in setup.Cast)
        {
            RequirePinnedEntry(pinned, CatalogKinds.CharacterDefinition, member.CharacterDefinitionId, issues);
        }

        foreach (var agent in seed.Agents)
        {
            RequirePinnedEntry(pinned, CatalogKinds.CharacterPreset, agent.PresetRefs.Personality, issues);
            RequirePinnedEntry(pinned, CatalogKinds.CharacterPreset, agent.PresetRefs.SexualSelf, issues);
            if (!string.IsNullOrWhiteSpace(agent.PresetRefs.Circumstance))
            {
                RequirePinnedEntry(pinned, CatalogKinds.CharacterPreset, agent.PresetRefs.Circumstance, issues);
            }
        }

        foreach (var dyad in seed.Dyads)
        {
            if (!string.IsNullOrWhiteSpace(dyad.OriginTypeId))
            {
                RequirePinnedEntry(pinned, CatalogKinds.OriginType, dyad.OriginTypeId, issues);
            }
        }

        // Verify every pinned entry is active at its pinned version (zero drift or retired entries) and validate
        // EncounterPolicy coverage if EngineSettings.Encounter is configured.
        EngineSettings? engineSettings = null;
        var encounterPolicies = new List<EncounterPolicy>();
        foreach (var kindPair in pinned)
        {
            foreach (var entryPair in kindPair.Value)
            {
                var current = await catalog.GetCurrentAsync(kindPair.Key, entryPair.Key, cancellationToken)
                    .ConfigureAwait(false);
                if (current is null || current.Status != DramaCatalogStatus.Active)
                {
                    issues.Add(
                        $"Pinned catalog entry {kindPair.Key}/{entryPair.Key}@v{entryPair.Value} is missing or not Active.");
                    continue;
                }

                if (current.Version != entryPair.Value)
                {
                    issues.Add(
                        $"Pinned catalog entry {kindPair.Key}/{entryPair.Key} is pinned at v{entryPair.Value}, but active catalog is v{current.Version}.");
                }

                if (string.Equals(kindPair.Key, CatalogKinds.EngineSettings, StringComparison.Ordinal)
                    && string.Equals(entryPair.Key, "engine", StringComparison.Ordinal))
                {
                    if (PayloadSchemaValidator.Validate(current.Kind, current.EntryId, current.PayloadJson) is EngineSettings parsedEngine)
                    {
                        engineSettings = parsedEngine;
                    }
                }
                else if (string.Equals(kindPair.Key, CatalogKinds.EncounterPolicy, StringComparison.Ordinal))
                {
                    if (PayloadSchemaValidator.Validate(current.Kind, current.EntryId, current.PayloadJson) is EncounterPolicy parsedPolicy)
                    {
                        encounterPolicies.Add(parsedPolicy);
                    }
                }
            }
        }

        if (engineSettings?.Encounter is { } encounterConfig && encounterPolicies.Count > 0)
        {
            try
            {
                var resolver = new EncounterPolicyResolver(encounterPolicies, encounterConfig);
                resolver.ValidateCoverage();
            }
            catch (DramaConfigurationException ex)
            {
                issues.Add($"EncounterPolicy coverage failed ({ex.Code}): {ex.Message}");
            }
        }

        return issues.Count == 0
            ? new GenesisValidationCheck(
                "genesis.pins",
                "CatalogPinCompleteness",
                true,
                $"All {RequiredPinnedKinds.Length} required catalog kinds pinned & active (including EncounterPolicy: {encounterPolicies.Count} entries).")
            : new GenesisValidationCheck(
                "genesis.pins",
                "CatalogPinCompleteness",
                false,
                string.Join(" | ", issues));
    }

    private static async Task<(GenesisValidationCheck Check, DramaState? State)> ValidateStepZeroDeterminismAsync(
        DramaSessionRecord session,
        IDramaJournalStore journal,
        DramaReplayer replayer,
        CancellationToken cancellationToken)
    {
        var committed = await journal.LoadCommittedStepsAsync(session.SessionId, cancellationToken).ConfigureAwait(false);
        var step0 = committed.FirstOrDefault(s => s.StepIndex == 0 && s.Kind == DramaStepKind.Genesis);
        if (step0 is null)
        {
            return (new GenesisValidationCheck(
                "genesis.replay",
                "StepZeroDeterminism",
                false,
                $"Session '{session.SessionId}' has no committed step-0 Genesis row in the journal."), null);
        }

        try
        {
            var replayed = await replayer.ReplayToAsync(session.SessionId, 0, cancellationToken).ConfigureAwait(false);
            var issues = new List<string>();
            if (!string.Equals(replayed.StateHash, step0.StateHashAfter, StringComparison.Ordinal))
            {
                issues.Add(
                    $"Step-0 replay hash '{replayed.StateHash}' does not match journal Step0.StateHashAfter '{step0.StateHashAfter}'.");
            }

            if (session.HeadStepIndex == 0
                && !string.Equals(replayed.StateHash, session.HeadStateHash, StringComparison.Ordinal))
            {
                issues.Add(
                    $"Step-0 replay hash '{replayed.StateHash}' does not match session.HeadStateHash '{session.HeadStateHash}'.");
            }

            return issues.Count == 0
                ? (new GenesisValidationCheck(
                    "genesis.replay",
                    "StepZeroDeterminism",
                    true,
                    $"Step-0 replay hash '{replayed.StateHash}' matches journal and HeadStateHash."), replayed.State)
                : (new GenesisValidationCheck(
                    "genesis.replay",
                    "StepZeroDeterminism",
                    false,
                    string.Join(" | ", issues)), replayed.State);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (new GenesisValidationCheck(
                "genesis.replay",
                "StepZeroDeterminism",
                false,
                $"Step-0 replay threw {ex.GetType().Name}: {ex.Message}"), null);
        }
    }

    private static async Task AddPresetSelectionAsync(
        AgentSeed agent,
        string presetId,
        PresetLayer expectedLayer,
        IDramaCatalogStore catalog,
        List<(string PresetId, PresetLayer Layer, IReadOnlyList<DimensionRange> Ranges)> selections,
        List<string> issues,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(presetId))
        {
            issues.Add($"Agent '{agent.AgentId}' has blank {expectedLayer} preset reference.");
            return;
        }

        var entry = await catalog.GetCurrentAsync(CatalogKinds.CharacterPreset, presetId, cancellationToken)
            .ConfigureAwait(false);
        if (entry is null || entry.Status != DramaCatalogStatus.Active)
        {
            issues.Add($"Agent '{agent.AgentId}' references {expectedLayer} preset '{presetId}' which is missing or inactive.");
            return;
        }

        if (PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson) is not CharacterPreset preset)
        {
            issues.Add($"Catalog entry '{presetId}' is not a CharacterPreset payload.");
            return;
        }

        if (preset.Layer != expectedLayer)
        {
            issues.Add($"Agent '{agent.AgentId}' preset '{presetId}' has layer {preset.Layer}, expected {expectedLayer}.");
            return;
        }

        selections.Add((presetId, expectedLayer, preset.Ranges));
    }

    private static async Task ValidateOriginActiveAsync(
        string dyadKey,
        string? originTypeId,
        IDramaCatalogStore catalog,
        List<string> issues,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(originTypeId))
        {
            issues.Add($"GEN-004: required dyad '{dyadKey}' has null or blank OriginTypeId.");
            return;
        }

        var entry = await catalog.GetCurrentAsync(CatalogKinds.OriginType, originTypeId, cancellationToken)
            .ConfigureAwait(false);
        if (entry is null || entry.Status != DramaCatalogStatus.Active)
        {
            issues.Add($"Dyad '{dyadKey}' references OriginType '{originTypeId}' which is missing or inactive.");
        }
    }

    private static void RequirePinnedEntry(
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        string kind,
        string entryId,
        List<string> issues)
    {
        if (!pinned.TryGetValue(kind, out var versions) || !versions.ContainsKey(entryId))
        {
            issues.Add($"Referenced entry {kind}/{entryId} is missing from PinnedCatalogJson.");
        }
    }

    private static SortedDictionary<string, SessionPresetOverride> MergeExpectedOverrides(
        IReadOnlyDictionary<string, SessionPresetOverride>? fromSettings,
        IReadOnlyDictionary<string, SessionPresetOverride>? fromExpectations)
    {
        var merged = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal);
        if (fromSettings is not null)
        {
            foreach (var pair in fromSettings)
            {
                merged[pair.Key] = pair.Value;
            }
        }

        if (fromExpectations is not null)
        {
            foreach (var pair in fromExpectations)
            {
                merged[pair.Key] = pair.Value;
            }
        }

        return merged;
    }

    private static void AddResult(
        List<GenesisValidationCheck> checks,
        List<string> failures,
        GenesisValidationCheck check)
    {
        checks.Add(check);
        if (!check.Passed)
        {
            failures.Add($"[{check.CheckId}] {check.Detail}");
        }
    }

    private static void Record(
        List<GenesisValidationCheck> checks,
        List<string> failures,
        string checkId,
        string category,
        bool passed,
        string detail)
        => AddResult(checks, failures, new GenesisValidationCheck(checkId, category, passed, detail));

    private static GenesisValidationReport BuildReport(
        string sessionId,
        List<GenesisValidationCheck> checks,
        List<string> failures)
    {
        var passed = failures.Count == 0 && checks.All(c => c.Passed);
        return new GenesisValidationReport(
            sessionId,
            passed ? GenesisValidationReport.VerdictPassed : GenesisValidationReport.VerdictFailed,
            passed,
            checks,
            failures);
    }
}
