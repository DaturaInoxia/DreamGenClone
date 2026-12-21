using CoreAutoSaveCoordinator = DreamGenClone.Application.Sessions.IAutoSaveCoordinator;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Scenarios;
using DreamGenClone.Web.Domain.Story;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Domain.StoryAnalysis;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay;

internal static class RolePlayTestFactory
{
    internal static RolePlayEngineService CreateEngineService(
        IRolePlayContinuationService? continuationService = null,
        IRolePlayIdentityOptionsService? identityOptionsService = null,
        IScenarioService? scenarioService = null,
        ICharacterProfileService? characterProfileService = null,
        IRolePlayStateRepository? stateRepository = null,
        IRPThemeService? rpThemeService = null,
        IRolePlayAdaptiveStateService? adaptiveStateService = null,
        IRolePlayDebugEventSink? debugEventSink = null)
    {
        var sessionService = new FakeSessionService();
        var coreAutoSave = new FakeCoreAutoSaveCoordinator();
        var autoSave = new AutoSaveCoordinator(coreAutoSave, sessionService, NullLogger<AutoSaveCoordinator>.Instance);
        var behaviorMode = new BehaviorModeService(NullLogger<BehaviorModeService>.Instance);
        var validator = new RolePlayCommandValidator(behaviorMode);

        return new RolePlayEngineService(
            continuationService ?? new FakeContinuationService(),
            behaviorMode,
            new RolePlayPromptRouter(),
            identityOptionsService ?? new DefaultIdentityOptionsService(),
            adaptiveStateService ?? new RolePlayAdaptiveStateService(new FakeThemeCatalogService()),
            validator,
            sessionService,
            scenarioService ?? new NullScenarioService(),
            characterProfileService ?? new FakeCharacterProfileService(),
            autoSave,
            debugEventSink ?? new NullRolePlayDebugEventSink(),
                NullLogger<RolePlayEngineService>.Instance,
                stateRepository: stateRepository,
                rpThemeService: rpThemeService);
    }

    internal sealed class FakeContinuationService : IRolePlayContinuationService
    {
        public Task<RolePlayInteraction> ContinueAsync(
            RolePlaySession session,
            ContinueAsActor actor,
            string? customActorName,
            PromptIntent intent,
            string promptText,
            Func<string, Task>? onChunk = null,
            CancellationToken cancellationToken = default,
            int? turnIndex = null,
            int? positionInTurn = null,
            int? turnActorCount = null)
        {
            return Task.FromResult(new RolePlayInteraction
            {
                InteractionType = actor switch
                {
                    ContinueAsActor.You => InteractionType.User,
                    ContinueAsActor.Npc => InteractionType.Npc,
                    ContinueAsActor.Custom => InteractionType.Custom,
                    _ => InteractionType.System
                },
                ActorName = actor.ToString(),
                Content = $"{intent}:{promptText.Trim()}"
            });
        }

        public Task<ContinueAsResult> ContinueBatchAsync(
            RolePlaySession session,
            IReadOnlyList<ContinueAsActor> actors,
            bool includeNarrative,
            string? customActorName,
            string promptText,
            CancellationToken cancellationToken = default)
        {
            var result = new ContinueAsResult { Success = true };
            foreach (var actor in ContinueAsOrdering.OrderDistinct(actors))
            {
                result.ParticipantOutputs.Add(new RolePlayInteraction
                {
                    InteractionType = actor switch
                    {
                        ContinueAsActor.You => InteractionType.User,
                        ContinueAsActor.Npc => InteractionType.Npc,
                        ContinueAsActor.Custom => InteractionType.Custom,
                        _ => InteractionType.System
                    },
                    ActorName = actor.ToString(),
                    Content = $"continue:{promptText}"
                });
            }

            if (includeNarrative)
            {
                result.NarrativeOutput = new RolePlayInteraction
                {
                    InteractionType = InteractionType.System,
                    ActorName = "Narrative",
                    Content = "Narrative continuation"
                };
            }

            return Task.FromResult(result);
        }

        public Task<RolePlayInteraction> ContinueNarrativeAsync(
            RolePlaySession session,
            string actorName,
            string promptText,
            CancellationToken cancellationToken = default,
            int? turnIndex = null,
            int? turnActorCount = null)
        {
            return Task.FromResult(new RolePlayInteraction
            {
                InteractionType = InteractionType.System,
                ActorName = actorName,
                Content = promptText,
                GeneratedByCommand = "Narrative"
            });
        }

        public Task<RolePlayInteraction> ContinueNarrativeAsAlternativeAsync(
            RolePlaySession session,
            string actorName,
            string promptText,
            DreamGenClone.Domain.ModelManager.ResolvedModel resolved,
            string command,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new RolePlayInteraction
            {
                InteractionType = InteractionType.System,
                ActorName = actorName,
                Content = promptText,
                GeneratedByCommand = command,
                GeneratedVariant = PromptVariant.Narrative
            });
        }
    }

    internal sealed class DefaultIdentityOptionsService : IRolePlayIdentityOptionsService
    {
        public Task<IReadOnlyList<IdentityOption>> GetIdentityOptionsAsync(RolePlaySession session, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<IdentityOption> options =
            [
                new IdentityOption
                {
                    Id = "persona:you",
                    DisplayName = "You",
                    SourceType = IdentityOptionSource.Persona,
                    Actor = ContinueAsActor.You,
                    IsAvailable = true
                },
                new IdentityOption
                {
                    Id = "char:npc",
                    DisplayName = "NPC",
                    SourceType = IdentityOptionSource.SceneCharacter,
                    Actor = ContinueAsActor.Npc,
                    IsAvailable = true
                },
                new IdentityOption
                {
                    Id = "custom:manual",
                    DisplayName = "Custom",
                    SourceType = IdentityOptionSource.CustomCharacter,
                    Actor = ContinueAsActor.Custom,
                    IsAvailable = true
                }
            ];

            return Task.FromResult(options);
        }

        public bool IsIdentityAvailableForIntent(RolePlaySession session, IdentityOption option, PromptIntent intent, out string? availabilityReason)
        {
            availabilityReason = null;
            return option.IsAvailable;
        }
    }

    internal sealed class NullRolePlayDebugEventSink : IRolePlayDebugEventSink
    {
        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    internal sealed class FakeCharacterProfileService : ICharacterProfileService
    {
        private readonly Dictionary<string, CharacterProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);

        public CharacterProfile Add(string name, IReadOnlyDictionary<string, int> characterStats, string targetRole = "Any")
        {
            var profile = new CharacterProfile
            {
                Name = name,
                TargetRole = targetRole,
                TargetGender = "Any",
                CharacterStats = new Dictionary<string, int>(characterStats, StringComparer.OrdinalIgnoreCase)
            };
            _profiles[profile.Id] = profile;
            return profile;
        }

        public Task<CharacterProfile?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            _profiles.TryGetValue(id, out var profile);
            return Task.FromResult(profile);
        }

        public Task<IReadOnlyList<CharacterProfile>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CharacterProfile>>(_profiles.Values.OrderBy(x => x.Name).ToList());

        public Task<IReadOnlyList<CharacterProfile>> GetByRoleAsync(string targetRole, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CharacterProfile> results = _profiles.Values
                .Where(p => string.Equals(p.TargetRole, targetRole, StringComparison.OrdinalIgnoreCase)
                         || string.Equals(p.TargetRole, "Any", StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.Name).ToList();
            return Task.FromResult(results);
        }

        public Task SaveAsync(CharacterProfile profile, CancellationToken cancellationToken = default)
        {
            _profiles[profile.Id] = profile;
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_profiles.Remove(id));

        public Task EnsureDefaultsAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    internal sealed class FakeBaseStatProfileService : IBaseStatProfileService
    {
        private readonly Dictionary<string, BaseStatProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);

        public Task<BaseStatProfile> CreateAsync(string name, string description, IReadOnlyDictionary<string, int> defaultStats, string targetGender, string targetRole, CancellationToken cancellationToken = default)
        {
            var profile = new BaseStatProfile
            {
                Name = name,
                Description = description,
                TargetGender = CharacterGenderCatalog.NormalizeForProfile(targetGender),
                TargetRole = CharacterRoleCatalog.Normalize(targetRole),
                DefaultStats = new Dictionary<string, int>(defaultStats, StringComparer.OrdinalIgnoreCase)
            };

            _profiles[profile.Id] = profile;
            return Task.FromResult(profile);
        }

        public Task<List<BaseStatProfile>> ListAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_profiles.Values.OrderBy(x => x.Name).ToList());

        public Task<BaseStatProfile?> GetAsync(string id, CancellationToken cancellationToken = default)
        {
            _profiles.TryGetValue(id, out var profile);
            return Task.FromResult(profile);
        }

        public Task<BaseStatProfile?> UpdateAsync(string id, string name, string description, IReadOnlyDictionary<string, int> defaultStats, string targetGender, string targetRole, CancellationToken cancellationToken = default)
        {
            if (!_profiles.TryGetValue(id, out var existing))
            {
                return Task.FromResult<BaseStatProfile?>(null);
            }

            existing.Name = name;
            existing.Description = description;
            existing.TargetGender = CharacterGenderCatalog.NormalizeForProfile(targetGender);
            existing.TargetRole = CharacterRoleCatalog.Normalize(targetRole);
            existing.DefaultStats = new Dictionary<string, int>(defaultStats, StringComparer.OrdinalIgnoreCase);
            return Task.FromResult<BaseStatProfile?>(existing);
        }

        public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_profiles.Remove(id));
    }

    internal sealed class FakeCoreAutoSaveCoordinator : CoreAutoSaveCoordinator
    {
        public void RequestSave(string reason, Func<CancellationToken, Task> saveAction)
            => _ = saveAction(CancellationToken.None);

        public Task FlushAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    internal sealed class FakeSessionService : ISessionService
    {
        private readonly Dictionary<string, RolePlaySession> _sessions = [];

        public Task SaveStorySessionAsync(StorySession session, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SaveRolePlaySessionAsync(RolePlaySession session, CancellationToken cancellationToken = default)
        {
            _sessions[session.Id] = session;
            return Task.CompletedTask;
        }

        public Task<StorySession?> LoadStorySessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult<StorySession?>(null);

        public Task<RolePlaySession?> LoadRolePlaySessionAsync(string sessionId, CancellationToken cancellationToken = default)
        {
            _sessions.TryGetValue(sessionId, out var session);
            return Task.FromResult(session);
        }

        public Task<IReadOnlyList<SessionListItem>> GetSessionsByTypeAsync(string sessionType, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SessionListItem>>([]);

        public Task<SessionExportEnvelope?> GetExportEnvelopeAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult<SessionExportEnvelope?>(null);

        public Task<bool> DeleteAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult(_sessions.Remove(sessionId));
    }

    /// <summary>
    /// Scenario service that returns no scenarios. Used by engine service tests 
    /// that don't need scenario-aware multi-actor continue behavior.
    /// </summary>
    internal sealed class NullScenarioService : IScenarioService
    {
        public Task<Scenario> CreateScenarioAsync(string name, string? description = null) => throw new NotImplementedException();
        public Task<Scenario?> GetScenarioAsync(string id) => Task.FromResult<Scenario?>(null);
        public Task<List<Scenario>> GetAllScenariosAsync() => Task.FromResult(new List<Scenario>());
        public Task<Scenario> SaveScenarioAsync(Scenario scenario) => throw new NotImplementedException();
        public Task<bool> DeleteScenarioAsync(string id) => throw new NotImplementedException();
        public Task<Scenario> CloneScenarioAsync(string id, string newName) => throw new NotImplementedException();
    }

    internal sealed class FakeThemeCatalogService : IThemeCatalogService
    {
        private static readonly List<ThemeCatalogEntry> DefaultEntries =
        [
            new() { Id = "intimacy", Label = "Intimacy", Keywords = ["close", "touch", "tender", "soft", "gentle", "warm"], Weight = 3, Category = "Emotional", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "trust-building", Label = "Trust Building", Keywords = ["trust", "safe", "reassure", "honest", "promise"], Weight = 3, Category = "Emotional", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "power-dynamics", Label = "Power Dynamics", Keywords = ["control", "command", "obey", "submit", "claim"], Weight = 4, Category = "Power", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "jealousy-triangle", Label = "Jealousy Triangle", Keywords = ["jealous", "envy", "comparison", "rival"], Weight = 4, Category = "Emotional", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "forbidden-risk", Label = "Forbidden Risk", Keywords = ["secret", "hide", "risk", "danger", "caught", "forbidden"], Weight = 4, Category = "Power", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "confession", Label = "Confession", Keywords = ["confess", "admit", "truth", "reveal", "tell you"], Weight = 3, Category = "Emotional", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "voyeurism", Label = "Voyeurism", Keywords = ["watch", "hidden", "shadows", "peek", "observed"], Weight = 4, Category = "Power", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "infidelity", Label = "Infidelity", Keywords = ["cheat", "betray", "affair", "husband", "wife"], Weight = 4, Category = "Power", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "humiliation", Label = "Humiliation", Keywords = ["humiliate", "inferior", "embarrass", "degrade", "shame"], Weight = 4, Category = "Power", IsEnabled = true, IsBuiltIn = true },
            new() { Id = "dominance", Label = "Dominance", Keywords = ["dominate", "command", "control", "kneel", "order"], Weight = 4, Category = "Power", IsEnabled = true, IsBuiltIn = true }
        ];

        public Task<ThemeCatalogEntry?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(DefaultEntries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<ThemeCatalogEntry>> GetAllAsync(bool includeDisabled = false, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ThemeCatalogEntry>>(DefaultEntries);

        public Task SaveAsync(ThemeCatalogEntry entry, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteAsync(string id, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task SeedDefaultsAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    /// <summary>
    /// Shared IRPThemeService test double returning a fixed theme dictionary. Promoted from
    /// RolePlayContinuationNarrativeValidationTests so multiple test classes can reuse it.
    /// </summary>
    internal sealed class StubRpThemeService : IRPThemeService
    {
        private readonly Dictionary<string, RPTheme> _themes;

        public StubRpThemeService(params RPTheme[] themes)
        {
            _themes = themes
                .Where(x => !string.IsNullOrWhiteSpace(x.Id))
                .ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        }

        public Task<RPThemeProfile> SaveProfileAsync(RPThemeProfile profile, CancellationToken cancellationToken = default)
            => Task.FromResult(profile);

        public Task<IReadOnlyList<RPThemeProfile>> ListProfilesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPThemeProfile>>([]);

        public Task<RPThemeProfile?> GetProfileAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult<RPThemeProfile?>(null);

        public Task<bool> DeleteProfileAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<RPTheme> SaveThemeAsync(RPTheme theme, CancellationToken cancellationToken = default)
            => Task.FromResult(theme);

        public Task<RPTheme> CloneThemeAsync(string sourceThemeId, string newThemeId, string newThemeLabel, CancellationToken cancellationToken = default)
        {
            var source = _themes.Values.First();
            return Task.FromResult(new RPTheme
            {
                Id = newThemeId,
                Label = newThemeLabel,
                Description = source.Description,
                Category = source.Category,
                Weight = source.Weight,
                IsEnabled = source.IsEnabled
            });
        }

        public Task<IReadOnlyList<RPTheme>> ListThemesAsync(bool includeDisabled = false, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPTheme>>(_themes.Values.ToList());

        public Task<IReadOnlyList<RPTheme>> ListThemesByProfileAsync(string profileId, bool includeDisabled = false, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPTheme>>(_themes.Values.ToList());

        public Task<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticEventMapping>>> ResolveSemanticEventMappingsByProfileAsync(string profileId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticEventMapping>>>(new Dictionary<string, IReadOnlyList<RPSemanticEventMapping>>(StringComparer.OrdinalIgnoreCase));

        public Task<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticStatMapping>>> ResolveSemanticStatMappingsByProfileAsync(string profileId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticStatMapping>>>(new Dictionary<string, IReadOnlyList<RPSemanticStatMapping>>(StringComparer.OrdinalIgnoreCase));

        public Task<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticEventMapping>>> ResolveSemanticEventMappingsByThemeIdsAsync(IEnumerable<string> themeIds, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticEventMapping>>>(new Dictionary<string, IReadOnlyList<RPSemanticEventMapping>>(StringComparer.OrdinalIgnoreCase));

        public Task<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticStatMapping>>> ResolveSemanticStatMappingsByThemeIdsAsync(IEnumerable<string> themeIds, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<RPSemanticStatMapping>>>(new Dictionary<string, IReadOnlyList<RPSemanticStatMapping>>(StringComparer.OrdinalIgnoreCase));

        public Task<RPTheme?> GetThemeAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(_themes.TryGetValue(id, out var theme) ? theme : null);

        public Task<bool> DeleteThemeAsync(string id, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<RPThemeMachineDefinition> SaveMachineDefinitionAsync(RPThemeMachineDefinition definition, CancellationToken cancellationToken = default)
            => Task.FromResult(definition);

        public Task<IReadOnlyList<RPThemeMachineDefinition>> ListMachineDefinitionsAsync(string themeId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPThemeMachineDefinition>>([]);

        public Task<RPThemeMachineDefinition?> GetMachineDefinitionAsync(string definitionId, CancellationToken cancellationToken = default)
            => Task.FromResult<RPThemeMachineDefinition?>(null);

        public Task ActivateMachineDefinitionAsync(string themeId, string machineKey, int version, string actorId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<MachineDefinitionValidationResult> ValidateMachineDefinitionAsync(string definitionId, CancellationToken cancellationToken = default)
            => Task.FromResult(new MachineDefinitionValidationResult { IsValid = true });

        public Task MigrateSessionMachineVersionAsync(string sessionId, string themeId, string machineKey, int targetVersion, string actorId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<RPThemeProfileThemeAssignment> SaveProfileAssignmentAsync(RPThemeProfileThemeAssignment assignment, CancellationToken cancellationToken = default)
            => Task.FromResult(assignment);

        public Task<IReadOnlyList<RPThemeProfileThemeAssignment>> ListProfileAssignmentsAsync(string profileId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPThemeProfileThemeAssignment>>([]);

        public Task<bool> DeleteProfileAssignmentAsync(string assignmentId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<RPFinishingMoveMatrixRow> SaveFinishingMoveMatrixRowAsync(RPFinishingMoveMatrixRow row, CancellationToken cancellationToken = default)
            => Task.FromResult(row);

        public Task<IReadOnlyList<RPFinishingMoveMatrixRow>> ListFinishingMoveMatrixRowsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPFinishingMoveMatrixRow>>([]);

        public Task<bool> DeleteFinishingMoveMatrixRowAsync(string rowId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<int> ImportFinishingMoveMatrixRowsFromJsonAsync(string json, bool replaceExisting = false, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<RPSteerPositionMatrixRow> SaveSteerPositionMatrixRowAsync(RPSteerPositionMatrixRow row, CancellationToken cancellationToken = default)
            => Task.FromResult(row);

        public Task<IReadOnlyList<RPSteerPositionMatrixRow>> ListSteerPositionMatrixRowsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPSteerPositionMatrixRow>>([]);

        public Task<bool> DeleteSteerPositionMatrixRowAsync(string rowId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<int> ImportSteerPositionMatrixRowsFromJsonAsync(string json, bool replaceExisting = false, CancellationToken cancellationToken = default)
            => Task.FromResult(0);

        public Task<IReadOnlyList<RPThemeImportResult>> ImportFromMarkdownAsync(IReadOnlyList<RPThemeImportFile> files, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPThemeImportResult>>([]);

        public Task<IReadOnlyList<RPThemeImportResult>> SyncFromMarkdownDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RPThemeImportResult>>([]);

        public Task TruncateRolePlayAndScenarioDataAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<RPPosition> SavePositionAsync(RPPosition entry, CancellationToken cancellationToken = default) => Task.FromResult(entry);
        public Task<IReadOnlyList<RPPosition>> ListPositionsAsync(bool includeDisabled = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RPPosition>>([]);
        public Task<IReadOnlyList<RPPosition>> ListPositionsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RPPosition>>([]);
        public Task<bool> DeletePositionAsync(string entryId, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<RPFinishLocation> SaveFinishLocationAsync(RPFinishLocation entry, CancellationToken cancellationToken = default) => Task.FromResult(entry);
        public Task<IReadOnlyList<RPFinishLocation>> ListFinishLocationsAsync(bool includeDisabled = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RPFinishLocation>>([]);
        public Task<bool> DeleteFinishLocationAsync(string entryId, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<RPFinishFacialType> SaveFinishFacialTypeAsync(RPFinishFacialType entry, CancellationToken cancellationToken = default) => Task.FromResult(entry);
        public Task<IReadOnlyList<RPFinishFacialType>> ListFinishFacialTypesAsync(bool includeDisabled = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RPFinishFacialType>>([]);
        public Task<bool> DeleteFinishFacialTypeAsync(string entryId, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<RPFinishReceptivityLevel> SaveFinishReceptivityLevelAsync(RPFinishReceptivityLevel entry, CancellationToken cancellationToken = default) => Task.FromResult(entry);
        public Task<IReadOnlyList<RPFinishReceptivityLevel>> ListFinishReceptivityLevelsAsync(bool includeDisabled = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RPFinishReceptivityLevel>>([]);
        public Task<bool> DeleteFinishReceptivityLevelAsync(string entryId, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<RPFinishHisControlLevel> SaveFinishHisControlLevelAsync(RPFinishHisControlLevel entry, CancellationToken cancellationToken = default) => Task.FromResult(entry);
        public Task<IReadOnlyList<RPFinishHisControlLevel>> ListFinishHisControlLevelsAsync(bool includeDisabled = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RPFinishHisControlLevel>>([]);
        public Task<bool> DeleteFinishHisControlLevelAsync(string entryId, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<RPFinishTransitionAction> SaveFinishTransitionActionAsync(RPFinishTransitionAction entry, CancellationToken cancellationToken = default) => Task.FromResult(entry);
        public Task<IReadOnlyList<RPFinishTransitionAction>> ListFinishTransitionActionsAsync(bool includeDisabled = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RPFinishTransitionAction>>([]);
        public Task<bool> DeleteFinishTransitionActionAsync(string entryId, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
