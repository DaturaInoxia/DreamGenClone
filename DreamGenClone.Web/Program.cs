using DreamGenClone.Web.Application.RolePlay.Drama;
using CoreAutoSaveCoordinator = DreamGenClone.Application.Sessions.AutoSaveCoordinator;
using CoreAutoSaveCoordinatorContract = DreamGenClone.Application.Sessions.IAutoSaveCoordinator;
using DreamGenClone.Components;
using DreamGenClone.Application.Administration;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.StoryParser;
using DreamGenClone.Application.Templates;
using DreamGenClone.Application.Validation;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.Logging;
using DreamGenClone.Infrastructure.Models;
using DreamGenClone.Infrastructure.Persistence;
using DreamGenClone.Infrastructure.StoryParser;
using DreamGenClone.Infrastructure.Storage;
using DreamGenClone.Infrastructure.StoryAnalysis;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Web.Application.Assistants;
using DreamGenClone.Web.Application.Export;
using DreamGenClone.Web.Application.Import;
using DreamGenClone.Web.Application.Models;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Application.RolePlay.Evaluation.Gates;
using DreamGenClone.Web.Application.RolePlay.Prompts;
using DreamGenClone.Web.Application.RolePlay.Prompts.Slots;
using DreamGenClone.Web.Application.RolePlay.Spatial;
using DreamGenClone.Infrastructure.RolePlay.Spatial;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Web.Application.Scenarios;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Application.StoryParser;
using DreamGenClone.Web.Application.Story;
using DreamGenClone.Web.Application.StoryAnalysis;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Application.Processing;
using DreamGenClone.Infrastructure.Processing;
using Microsoft.Extensions.Options;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Infrastructure.Administration;
using DreamGenClone.Infrastructure.ModelManager;
using DreamGenClone.Application.PromptTester;
using DreamGenClone.Infrastructure.PromptTester;
using DreamGenClone.Web.Application.Administration;
using DreamGenClone.Web.Application.ModelManager;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Application.StoryAnalysis.Abstractions;
using DreamGenClone.Infrastructure.RolePlay;
using Microsoft.Extensions.FileProviders;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

// Load git-ignored per-instance secrets (Model Manager API keys, e.g. ModelManagerSecrets:RunPod).
// The file is never committed; without it the app simply runs with DB-stored keys only.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.WebHost.UseStaticWebAssets();

LoggingSetup.ConfigureSerilog(builder);

builder.Services.Configure<LmStudioOptions>(builder.Configuration.GetSection(LmStudioOptions.SectionName));
builder.Services.Configure<PersistenceOptions>(builder.Configuration.GetSection(PersistenceOptions.SectionName));

// SQLite's busy timeout defaults to ZERO, so any moment two of this app's own writers overlap — the request that
// queues a body render and a durable worker lane committing — the loser fails INSTANTLY with "database is locked".
// That surfaced as a render that was never queued while the UI showed nothing, and as worker loops faulting every
// few minutes (logs 2026-11-12 20:44-20:49). Waiting is what SQLite expects; give every connection the window.
builder.Services.PostConfigure<PersistenceOptions>(options =>
{
    var connectionString = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(options.ConnectionString);
    if (connectionString.DefaultTimeout <= 0)
    {
        connectionString.DefaultTimeout = 30;
        options.ConnectionString = connectionString.ConnectionString;
    }
});
builder.Services.Configure<StoryParserOptions>(builder.Configuration.GetSection(StoryParserOptions.SectionName));
builder.Services.Configure<StoryAnalysisOptions>(builder.Configuration.GetSection(StoryAnalysisOptions.SectionName));
builder.Services.Configure<ScenarioAdaptationOptions>(builder.Configuration.GetSection(ScenarioAdaptationOptions.SectionName));
builder.Services.Configure<RolePlayDecisionOptions>(builder.Configuration.GetSection(RolePlayDecisionOptions.SectionName));
builder.Services.Configure<RolePlayFeatureFlagsOptions>(builder.Configuration.GetSection(RolePlayFeatureFlagsOptions.SectionName));
// B-169: the image-side flag is separate so the Studio surface rolls back independently of the RP prompt.
builder.Services.Configure<SceneImageFeatureFlagsOptions>(builder.Configuration.GetSection(SceneImageFeatureFlagsOptions.SectionName));
RolePlayMemoryOptionsRegistration.Add(builder.Services, builder.Configuration);
builder.Services.AddDramaEngine(builder.Configuration);
builder.Services.AddScoped<DreamGenClone.Web.Application.RolePlay.Drama.Genesis.DramaCastAdmissionService>();
builder.Services.AddScoped<DreamGenClone.Web.Application.RolePlay.Drama.Genesis.DramaSessionSettingsService>();
builder.Services.Configure<RolePlayPromptOptions>(builder.Configuration.GetSection(RolePlayPromptOptions.SectionName));

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpClient<HtmlFetchClient>((serviceProvider, httpClient) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<StoryParserOptions>>().Value;
    httpClient.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

builder.Services.AddSingleton<ISqlitePersistence, SqlitePersistence>();
builder.Services.AddSingleton<ITemplateImageStorageService, TemplateImageStorageService>();
builder.Services.AddScoped<ITemplateService, TemplateService>();
builder.Services.AddSingleton<SessionImportValidator>();
builder.Services.AddSingleton<CoreAutoSaveCoordinatorContract, CoreAutoSaveCoordinator>();
builder.Services.AddScoped<IScenarioService, ScenarioService>();
builder.Services.AddScoped<IScenarioAdaptationService, ScenarioAdaptationService>();
builder.Services.AddScoped<IScenarioTokenCounter, ScenarioTokenCounter>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<ISessionCloneForkService, SessionCloneForkService>();
builder.Services.AddScoped<DreamGenClone.Web.Domain.RolePlay.WorkspaceSettingsState>();
builder.Services.AddScoped<DreamGenClone.Web.Application.Sessions.AutoSaveCoordinator>();
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<ISessionImportService, SessionImportService>();
builder.Services.AddScoped<IStoryEngineService, StoryEngineService>();
builder.Services.AddScoped<IStoryCommandService, StoryCommandService>();
builder.Services.AddSingleton<IAssistantContextManager, AssistantContextManager>();
builder.Services.AddScoped<IWritingAssistantService, WritingAssistantService>();
builder.Services.AddScoped<IRolePlayAssistantService, RolePlayAssistantService>();
builder.Services.AddScoped<IScenarioAssistantService, ScenarioAssistantService>();
builder.Services.AddScoped<RolePlayPromptComposer>();
builder.Services.AddScoped<IRolePlayEngineService, RolePlayEngineService>();
builder.Services.AddScoped<IRolePlayAutoCompleteService, RolePlayAutoCompleteService>();
builder.Services.AddScoped<IRolePlayContinuationService, RolePlayContinuationService>();
builder.Services.AddScoped<IRolePlayAdaptiveStateService, RolePlayAdaptiveStateService>();
builder.Services.AddScoped<ISemanticEventInferenceService, SemanticEventInferenceService>();
builder.Services.AddScoped<ILocationDetectionService, LocationDetectionService>();
builder.Services.AddScoped<IActorSelectionService, ActorSelectionService>();
builder.Services.AddScoped<IRolePlayPromptRouter, RolePlayPromptRouter>();
builder.Services.AddScoped<IRolePlayIdentityOptionsService, RolePlayIdentityOptionsService>();
builder.Services.AddScoped<IBehaviorModeService, BehaviorModeService>();
builder.Services.AddScoped<IRolePlayCommandValidator, RolePlayCommandValidator>();
builder.Services.AddScoped<IRolePlayBranchService, RolePlayBranchService>();
builder.Services.AddScoped<IInteractionCommandService, InteractionCommandService>();
builder.Services.AddScoped<IInteractionRetryService, InteractionRetryService>();
builder.Services.AddScoped<IScenarioSelectionService, ScenarioSelectionService>();
builder.Services.AddScoped<IScenarioEngineSettingsRepository, ScenarioEngineSettingsRepository>();
builder.Services.AddScoped<IScenarioLifecycleService, ScenarioLifecycleService>();
builder.Services.AddScoped<ICharacterStateScenarioMapper, CharacterStateScenarioMapper>();
builder.Services.AddScoped<IScenarioGuidanceGenerator, ScenarioGuidanceGenerator>();
builder.Services.AddScoped<ScenarioGuidanceTemplateSeedService>();
builder.Services.AddScoped<FinishingMoveMatrixSeedService>();
builder.Services.AddScoped<SteerPositionMatrixSeedService>();
    builder.Services.AddScoped<RPPositionSeedService>();
builder.Services.AddScoped<RPFinishLocationSeedService>();
builder.Services.AddScoped<RPFinishFacialTypeSeedService>();
builder.Services.AddScoped<RPFinishReceptivityLevelSeedService>();
builder.Services.AddScoped<RPFinishHisControlLevelSeedService>();
builder.Services.AddScoped<RPFinishTransitionActionSeedService>();
builder.Services.AddScoped<IConceptInjectionService, ConceptInjectionService>();
builder.Services.AddScoped<IDecisionPointService, DecisionPointService>();
builder.Services.AddScoped<IOverrideAuthorizationService, OverrideAuthorizationService>();
builder.Services.AddScoped<IThemeMachineAuthorizationService, ThemeMachineAuthorizationService>();
builder.Services.AddScoped<IThemeMachineResolutionService, ThemeMachineResolutionService>();
builder.Services.AddScoped<IThemeMachineEvaluator, ThemeMachineEvaluator>();
builder.Services.AddScoped<IRPThemeService, RPThemeService>();
builder.Services.AddScoped<RolePlayStateRepository>();
builder.Services.AddScoped<IRolePlayStateRepository>(sp => sp.GetRequiredService<RolePlayStateRepository>());
builder.Services.AddScoped<IRolePlayTurnReader>(sp => sp.GetRequiredService<RolePlayStateRepository>());

// RP Prompt Redesign (001-rp-prompt-redesign): new prompt architecture
// Phase 1-2: Foundation
builder.Services.AddScoped<IPhaseRuleOfThumbRepository>(sp =>
    new PhaseRuleOfThumbRepository(sp.GetRequiredService<IOptions<PersistenceOptions>>().Value.ConnectionString));
builder.Services.AddScoped<ActorProfileResolver>();
builder.Services.AddScoped<PromptBudgetEnforcer>();
builder.Services.AddScoped<RolePlayPromptBuilder>();

// Phase 3 (US1): Zone A slots + Character Data
builder.Services.AddScoped<IPromptSlot, SystemPrimerSlot>();
builder.Services.AddScoped<IPromptSlot, SceneAnchorSlot>();
builder.Services.AddScoped<IPromptSlot, ActorAssignmentSlot>();
builder.Services.AddScoped<IPromptSlot, TurnContextSlot>();
builder.Services.AddScoped<IPromptSlot, SceneLocationLockSlot>();
builder.Services.AddScoped<IPromptSlot, CharacterDataSlot>();

// Phase 4 (US6): Zone C directive slots (Theme Contract, Behavioral Frames, Final Instruction)
builder.Services.AddScoped<IPromptSlot, ThemeContractSlot>();
builder.Services.AddScoped<IPromptSlot, BehavioralFramesSlot>();
builder.Services.AddScoped<IPromptSlot, FinalInstructionSlot>();

// Phase 6 (US3): Zone B trimmable slots (Scenario Context, Current Location, Writing Style, Scene Continuity Anchor)
builder.Services.AddScoped<IPromptSlot, ScenarioContextSlot>();
builder.Services.AddScoped<IPromptSlot, CurrentLocationSlot>();
builder.Services.AddScoped<IPromptSlot, WritingStyleSlot>();
builder.Services.AddScoped<IPromptSlot, SceneContinuityAnchorSlot>();

// Phase 7 (US4): Zone B tiered-history slots (Interaction History, Session Memory)
builder.Services.AddScoped<IPromptSlot, InteractionHistorySlot>();
builder.Services.AddScoped<IPromptSlot, SessionMemorySlot>();

// Phase 8 (US5): Zone A conditional World State slot (FR-009, B-062)
builder.Services.AddScoped<IPromptSlot, WorldStateSlot>();

// Phase 9 (Polish): Zone C remaining slots (Scenario Guidance, Intensity Pacing, User Direction)
builder.Services.AddScoped<IPromptSlot, PinnedContextSlot>();
builder.Services.AddScoped<IPromptSlot, StagedDirectionsSlot>();
builder.Services.AddScoped<IPromptSlot, ScenarioGuidanceSlot>();
builder.Services.AddScoped<IPromptSlot, IntensityPacingSlot>();
builder.Services.AddScoped<IPromptSlot, UserDirectionSlot>();

// B-082: sticky continuation-settings override slot (Beat Style / Time Shift / Granularity / Scene Presence overrides)
builder.Services.AddScoped<IPromptSlot, ContinuationOverrideSlot>();

builder.Services.AddScoped<IEncounterSummaryService, EncounterSummaryService>();
builder.Services.AddScoped<ISemanticInteractionAnalysisRepository, SemanticInteractionAnalysisRepository>();
builder.Services.AddScoped<IRolePlayDiagnosticsRepository, RolePlayDiagnosticsRepository>();
builder.Services.AddScoped<IRolePlayDiagnosticsService, RolePlayDiagnosticsService>();
builder.Services.AddScoped<RolePlaySessionCompatibilityService>();
builder.Services.AddScoped<RolePlayDebugEventService>();
builder.Services.AddScoped<IRolePlayDebugEventSink>(sp => sp.GetRequiredService<RolePlayDebugEventService>());
builder.Services.AddSingleton<IModelSettingsService, ModelSettingsService>();
builder.Services.AddScoped<IModelRetryService, ModelRetryService>();
builder.Services.AddSingleton<PaginationDiscoveryService>();
builder.Services.AddSingleton<DomainStoryExtractor>();
builder.Services.AddScoped<StoryParserService>();
builder.Services.AddScoped<IStoryParserService>(serviceProvider => serviceProvider.GetRequiredService<StoryParserService>());
builder.Services.AddScoped<IStoryCatalogService>(serviceProvider => serviceProvider.GetRequiredService<StoryParserService>());
builder.Services.AddScoped<StoryParserFacade>();
builder.Services.AddScoped<StoryCatalogFacade>();
builder.Services.AddScoped<IStoryCollectionService, StoryCollectionService>();
builder.Services.AddScoped<ICollectionMatchingService, CollectionMatchingService>();
builder.Services.AddScoped<StoryCollectionFacade>();
builder.Services.AddScoped<IStorySummaryService, StorySummaryService>();
builder.Services.AddScoped<IStoryAnalysisService, StoryAnalysisService>();
builder.Services.AddScoped<IThemeProfileService, ThemeProfileService>();
builder.Services.AddScoped<IThemePreferenceService, ThemePreferenceService>();
builder.Services.AddScoped<IIntensityProfileService, IntensityProfileService>();
builder.Services.AddScoped<ISteeringProfileService, SteeringProfileService>();
builder.Services.AddScoped<IThemeCatalogService, ThemeCatalogService>();
builder.Services.AddScoped<IScenarioDefinitionService, ScenarioDefinitionService>();
builder.Services.AddScoped<IThemeDefinitionParser, ThemeDefinitionParser>();
builder.Services.AddScoped<IThemeDefinitionService, ThemeDefinitionService>();
builder.Services.AddScoped<ICharacterStatPresetImportService, CharacterStatPresetImportService>();
builder.Services.AddScoped<IStatKeywordCategoryService, StatKeywordCategoryService>();
builder.Services.AddScoped<IBaseStatProfileService, BaseStatProfileService>();
builder.Services.AddScoped<IStatWillingnessProfileService, StatWillingnessProfileService>();
builder.Services.AddScoped<IStatResistanceProfileService, StatResistanceProfileService>();
builder.Services.AddScoped<INarrativeGateProfileService, NarrativeGateProfileService>();
builder.Services.AddScoped<IHusbandAwarenessProfileService, HusbandAwarenessProfileService>();
builder.Services.AddScoped<ICharacterProfileService, CharacterProfileService>();
builder.Services.AddScoped<IBehavioralFrameGenerator, CharacterBehavioralFrameGenerator>();
builder.Services.AddScoped<IBackgroundCharacterProfileService, BackgroundCharacterProfileService>();
builder.Services.AddScoped<IRoleDefinitionService, RoleDefinitionService>();
builder.Services.AddScoped<IPromptDealbreakerService, PromptDealbreakerService>();
builder.Services.AddScoped<IScenarioGuidanceContextFactory, ScenarioGuidanceContextFactory>();
builder.Services.AddScoped<IStoryRankingService, StoryRankingService>();
builder.Services.AddScoped<StoryAnalysisFacade>();

// Model Manager services
builder.Services.AddSingleton<IProviderRepository, ProviderRepository>();
builder.Services.AddSingleton<IRegisteredModelRepository, RegisteredModelRepository>();
// B-137 §4: the scene-LoRA catalog. The persisted store of NON-IDENTITY LoRAs (unlock / act / anatomy / style)
// per model family, read by the studio's multi-select picker and by the render resolver. Separate from
// ICharacterLoraRepository, which owns identity LoRAs (they carry a character, a trigger token and a checksum).
builder.Services.AddSingleton<ISceneLoraRepository, SceneLoraRepository>();
builder.Services.AddSingleton<IReferenceStrategyResolver, ReferenceStrategyResolver>();
builder.Services.AddSingleton<IdentityFaceReferenceResolver>();
builder.Services.AddSingleton<IdentityBodyReferenceResolver>();
builder.Services.AddSingleton<IFunctionDefaultRepository, FunctionDefaultRepository>();
builder.Services.AddSingleton<IHealthCheckRepository, HealthCheckRepository>();
builder.Services.AddSingleton<IPromptTestRunRepository, PromptTestRunRepository>();
builder.Services.AddSingleton<IDatabaseBackupRepository, DatabaseBackupRepository>();
builder.Services.AddSingleton<IApiKeyEncryptionService, ApiKeyEncryptionService>();
builder.Services.AddSingleton<ICompletionClient, CompletionClient>();
builder.Services.AddSingleton<IMultimodalCompletionClient, OpenAiMultimodalCompletionClient>();
builder.Services.AddSingleton<IClimaxBeatRepository, ClimaxBeatRepository>();
builder.Services.AddHttpClient("CompletionClient");
builder.Services.AddHttpClient("MultimodalCompletionClient");
builder.Services.AddHttpClient("StructuredTextCompletionClient");
builder.Services.AddScoped<IModelResolutionService, ModelResolutionService>();
builder.Services.AddScoped<IMultimodalModelResolutionService>(serviceProvider =>
    serviceProvider.GetRequiredService<IModelResolutionService>() as ModelResolutionService
    ?? throw new InvalidOperationException("The configured model resolver does not support multimodal resolution."));
builder.Services.AddScoped<ISceneBeatAnalyzerResolver, SceneBeatAnalyzerResolver>();
builder.Services.AddSingleton<OpenAiStructuredTextCompletionClient>();
builder.Services.AddSingleton<IStructuredTextCompletionClient>(
    services => services.GetRequiredService<OpenAiStructuredTextCompletionClient>());
builder.Services.AddSingleton<ISynchronousStructuredTextCompletionClient>(
    services => services.GetRequiredService<OpenAiStructuredTextCompletionClient>());
builder.Services.AddScoped<IImageEditorModelResolver, ImageEditorModelResolver>();
// The identity pass's checkpoint list: identity travels as a reference image, so the only editor rows that can run a
// face-only pass are the ones that can carry one, and the pass defaults to the checkpoint that rendered its source.
builder.Services.AddScoped<IIdentityEditModelCatalog, IdentityEditModelCatalog>();
builder.Services.AddScoped<IHealthCheckService, HealthCheckService>();
builder.Services.AddScoped<ModelManagerFacade>();
builder.Services.AddScoped<AdministrationFacade>();
builder.Services.AddScoped<ProviderTestService>();
builder.Services.AddScoped<ModelAnalysisService>();
builder.Services.AddScoped<ModelMetadataService>();

// Background model processing queue
builder.Services.AddSingleton<ModelProcessingQueue>();
builder.Services.AddSingleton<IModelProcessingQueue>(sp => sp.GetRequiredService<ModelProcessingQueue>());
builder.Services.AddHostedService<ModelProcessingWorker>();

// Generic background jobs queue
builder.Services.AddSingleton<GenericBackgroundJobQueue>();
builder.Services.AddSingleton<IBackgroundJobQueue>(sp => sp.GetRequiredService<GenericBackgroundJobQueue>());
builder.Services.AddScoped<IBackgroundJobHandler, SemanticInteractionAnalysisJobHandler>();
builder.Services.AddScoped<IBackgroundJobHandler, EncounterSummaryJobHandler>();
builder.Services.AddScoped<IBackgroundJobHandler, LocationDetectionJobHandler>();
builder.Services.AddScoped<IBackgroundJobHandler, SteerGenerationJobHandler>();
builder.Services.AddScoped<IBackgroundJobHandler, SceneImagePromptGenerationJobHandler>();
builder.Services.AddScoped<ISceneImageCharacterLoraResolver, SceneImageCharacterLoraResolver>();
// B-137 §4: the scene-LoRA resolver (non-identity LoRAs). Sibling of the character-LoRA resolver above; only asked
// when a render actually selected a scene LoRA.
builder.Services.AddScoped<ISceneLoraResolver, SceneLoraResolver>();
builder.Services.AddScoped<SceneImageRenderingJobHandler>();
builder.Services.AddScoped<IBackgroundJobHandler>(serviceProvider => serviceProvider.GetRequiredService<SceneImageRenderingJobHandler>());
builder.Services.AddScoped<SceneImageEditingJobHandler>();
builder.Services.AddScoped<IBackgroundJobHandler>(serviceProvider => serviceProvider.GetRequiredService<SceneImageEditingJobHandler>());
builder.Services.AddScoped<IBackgroundJobHandler, SceneImageEditCompilationJobHandler>();
builder.Services.AddScoped<IBackgroundJobHandler, SceneImageEditDescriptionJobHandler>();
builder.Services.AddScoped<SceneImageTurnResolver>();
builder.Services.AddScoped<SceneImageBeatAnalysisService>();
builder.Services.AddScoped<SceneBeatCatalogueSnapshotBuilder>();
builder.Services.AddScoped<SceneBeatCatalogueContract>();
// D-135: scoped — it resolves the session's tracked wardrobe per beat (scoped services) when it builds a snapshot.
builder.Services.AddScoped<SceneBeatProductionSnapshotBuilder>();
builder.Services.AddSingleton<SceneBeatProductionContract>();
builder.Services.AddSingleton<SceneBeatProductionParser>();
builder.Services.AddSingleton<SceneMomentDiscoverySnapshotBuilder>();
builder.Services.AddSingleton<SceneMomentDiscoveryContract>();
builder.Services.AddSingleton<SceneMomentDiscoveryParser>();
builder.Services.AddSingleton<SceneMomentEnrichmentSnapshotBuilder>();
builder.Services.AddSingleton<SceneMomentEnrichmentContract>();
builder.Services.AddSingleton<SceneMomentEnrichmentParser>();
builder.Services.AddHostedService<GenericBackgroundJobWorker>();
builder.Services.AddSingleton<SemanticBackgroundJobQueue>();
builder.Services.AddSingleton<ISemanticBackgroundJobQueue>(sp => sp.GetRequiredService<SemanticBackgroundJobQueue>());
builder.Services.AddHostedService<SemanticBackgroundJobWorker>();

// Scene Image Generator (001-scene-image-generator): image pipeline services.
builder.Services.AddSingleton<IModelManagerSecretProvider, ModelManagerSecretProvider>();
builder.Services.AddSingleton<ImageGenerationClient>();
builder.Services.AddSingleton<ComfyUIImageClient>();
builder.Services.AddSingleton<RunPodServerlessImageClient>();
builder.Services.AddSingleton<IImageGenerationClient, ImageGenerationClientDispatcher>();
builder.Services.AddSingleton<IReferenceConditionedImageClient, ReferenceConditionedImageClientDispatcher>();
// MiniMax H3 video render path (B-152): the same ComfyUI conversation, a much longer poll, an mp4 instead of a png.
builder.Services.AddSingleton<MiniMaxH3VideoClient>();
builder.Services.AddSingleton<IVideoGenerationClient>(services => services.GetRequiredService<MiniMaxH3VideoClient>());
builder.Services.AddSingleton<ComfyUIImageEditingClient>();
builder.Services.AddSingleton<RunPodServerlessEditingClient>();
builder.Services.AddSingleton<IImageEditingClient, ImageEditingClientDispatcher>();
builder.Services.AddSingleton<IImageEditorEndpointReadiness, ImageEditorEndpointReadiness>();
builder.Services.AddSingleton<ComfyUIIdentityConditionedClient>();
builder.Services.AddSingleton<RunPodServerlessIdentityClient>();
builder.Services.AddSingleton<IIdentityConditionedImageClient, IdentityConditionedImageClientDispatcher>();
// Pose-conditioned (ControlNet OpenPose) image path: local ComfyUI only (B-117).
builder.Services.AddSingleton<ComfyUIPoseConditionedImageClient>();
builder.Services.AddSingleton<IPoseConditionedImageClient, PoseConditionedImageClientDispatcher>();

// Reading a pose out of an image. Registered with every other ComfyUI workflow client because it is the same
// conversation: it uploads the image, submits the estimator graph and reads the keypoints back.
builder.Services.AddSingleton<IPoseKeypointExtractor, ComfyUIPoseKeypointExtractor>();

// The native image gates (B-135 P3): measure, never block. Stateless, so a singleton beside the extractor it reads
// the DWPose keypoints through.
builder.Services.AddSingleton<IImageGateEvaluator, ImageGateEvaluator>();
builder.Services.AddSingleton<IPoseImageModelResolver, PoseImageModelResolver>();
builder.Services.AddSingleton<ISceneImageRepository, SceneImageRepository>();
builder.Services.AddSingleton<ISceneImageEditRepository, SceneImageEditRepository>();
builder.Services.AddSingleton<ISceneBeatCatalogueRepository, SceneBeatCatalogueRepository>();
builder.Services.AddSingleton<ISceneBeatDiagnosticsRepository, SceneBeatDiagnosticsRepository>();
builder.Services.AddScoped<ISceneBeatDiagnosticsService, SceneBeatDiagnosticsService>();
builder.Services.AddSingleton<ISceneBeatProductionPlanRepository, SceneBeatProductionPlanRepository>();
// B-152: composed scene videos - their own store, storage root and durable lane.
builder.Services.AddSingleton<ISceneVideoRepository, SceneVideoRepository>();
builder.Services.AddSingleton<ISceneMomentSetRepository, SceneMomentSetRepository>();
builder.Services.AddSingleton<ISceneMomentEnrichmentRepository, SceneMomentEnrichmentRepository>();
builder.Services.AddSingleton<CompiledMediaBriefRepository>();
builder.Services.AddSingleton<ICompiledMediaBriefRepository>(sp => sp.GetRequiredService<CompiledMediaBriefRepository>());
builder.Services.AddSingleton<IApprovedMediaDerivativeRepository>(sp => sp.GetRequiredService<CompiledMediaBriefRepository>());
builder.Services.AddSingleton<ISceneImageProductionGroupRepository, SceneImageProductionGroupRepository>();
builder.Services.AddSingleton<ISceneMomentLocationLinkRepository, SceneMomentLocationLinkRepository>();
builder.Services.AddSingleton<IDurableBackgroundJobRepository, DurableBackgroundJobRepository>();
builder.Services.AddSingleton<IDurableBackgroundJobQueue, DurableBackgroundJobQueue>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<DurableBackgroundJobStartupRecovery>();
builder.Services.AddScoped<ISceneBeatPipelineService, SceneBeatPipelineService>();
builder.Services.AddScoped<ISceneBeatProductionPipelineService, SceneBeatProductionPipelineService>();
builder.Services.AddScoped<ISceneMomentDiscoveryPipelineService, SceneMomentDiscoveryPipelineService>();
builder.Services.AddScoped<ISceneMomentEnrichmentPipelineService, SceneMomentEnrichmentPipelineService>();
builder.Services.AddSingleton<ISceneBeatBatchGenerationService, SceneBeatBatchGenerationService>();
builder.Services.AddSingleton<IMultimodalMediaCompiler>(new DeterministicMultimodalMediaCompiler(
    new(MediaProductionKind.StillImage, "canonical", "deterministic", "1",
        new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.FrozenVisualState,
            MediaCompilerCapability.TypedMediaReferences
        })));
builder.Services.AddSingleton<IMultimodalMediaCompiler>(new DeterministicMultimodalMediaCompiler(
    new(MediaProductionKind.Speech, "canonical", "deterministic", "1",
        new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.SpeechText,
            MediaCompilerCapability.SpeechPerformance
        })));
builder.Services.AddSingleton<IMultimodalMediaCompiler>(new DeterministicMultimodalMediaCompiler(
    new(MediaProductionKind.AmbienceEffects, "canonical", "deterministic", "1",
        new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.Ambience,
            MediaCompilerCapability.SoundEffects
        })));
builder.Services.AddSingleton<IMultimodalMediaCompiler>(new DeterministicMultimodalMediaCompiler(
    new(MediaProductionKind.Music, "canonical", "deterministic", "1",
        new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.MusicSections,
            MediaCompilerCapability.TypedMediaReferences
        })));
builder.Services.AddSingleton<IMultimodalMediaCompiler>(new DeterministicMultimodalMediaCompiler(
    new(MediaProductionKind.Video, "canonical", "deterministic", "1",
        new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.VideoKeyStates,
            MediaCompilerCapability.VideoActionArc,
            MediaCompilerCapability.VideoCameraMotion,
            MediaCompilerCapability.TypedMediaReferences,
            MediaCompilerCapability.ExternalAudioReferences
        })));
builder.Services.AddSingleton<IMultimodalMediaCompiler>(new DeterministicMultimodalMediaCompiler(
    new(MediaProductionKind.VideoWithAudio, "canonical", "deterministic", "1",
        new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.VideoKeyStates,
            MediaCompilerCapability.VideoActionArc,
            MediaCompilerCapability.VideoCameraMotion,
            MediaCompilerCapability.TypedMediaReferences,
            MediaCompilerCapability.ExternalAudioReferences,
            MediaCompilerCapability.NativeVideoAudio
        })));
builder.Services.AddSingleton<IMultimodalMediaCompiler>(new DeterministicMultimodalMediaCompiler(
    new(MediaProductionKind.LipSyncPerformance, "canonical", "deterministic", "1",
        new HashSet<MediaCompilerCapability>
        {
            MediaCompilerCapability.LipSyncWindows,
            MediaCompilerCapability.RealizedSpeechAlignment,
            MediaCompilerCapability.SpeechPerformance,
            MediaCompilerCapability.FrozenVisualState,
            MediaCompilerCapability.TypedMediaReferences
        })));
builder.Services.AddSingleton<IMultimodalMediaCompilerRegistry, MultimodalMediaCompilerRegistry>();
builder.Services.AddScoped<IMultimodalMediaCompilationService, MultimodalMediaCompilationService>();
builder.Services.AddScoped<ISceneImageProductionSessionGuard, SceneImageProductionSessionGuard>();
builder.Services.AddScoped<ISceneImageProductionService, SceneImageProductionService>();
builder.Services.AddScoped<ISceneBeatSessionReader, SceneBeatSessionReader>();
builder.Services.AddScoped<ISceneBeatScenarioReader, SceneBeatScenarioReader>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneBeatCatalogueJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneBeatProductionPlanJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneBeatMomentDiscoveryJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneMomentEnrichmentJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneAssetGenerationJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, WardrobeItemPromptGenerationJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, ProducedImageGenerationJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneAssetEditingJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneAssetProfilePackJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneAssetImageEditCompilationJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, SceneAssetImageEditDescriptionJobHandler>();
// B-160: reads a location image so the frame plan knows what is in it (its own job type — see BackgroundJobTypes).
builder.Services.AddScoped<IDurableBackgroundJobHandler, LocationImageAnalysisJobHandler>();
// B-160: the one place that frames a "read this location" request, used by the bind action and the on-demand action.
builder.Services.AddScoped<ILocationImageAnalysisQueue, LocationImageAnalysisQueue>();
builder.Services.AddScoped<IDurableBackgroundJobHandler>(serviceProvider => serviceProvider.GetRequiredService<SceneImageRenderingJobHandler>());
builder.Services.AddScoped<IDurableBackgroundJobHandler>(serviceProvider => serviceProvider.GetRequiredService<SceneImageEditingJobHandler>());
builder.Services.AddScoped<SceneVideoRenderingJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler>(serviceProvider => serviceProvider.GetRequiredService<SceneVideoRenderingJobHandler>());
builder.Services.AddScoped<ISceneVideoService, SceneVideoService>();
builder.Services.AddScoped<SceneVideoChainPolicy>();
builder.Services.AddScoped<SceneVideoDriftRecorder>();
builder.Services.AddScoped<ISceneVideoLaneResolver, SceneVideoLaneResolver>();
builder.Services.AddScoped<TextAnalysisDurableJobExecutor>();
builder.Services.AddSingleton<ISceneImageStorageService, SceneImageStorageService>();
builder.Services.AddSingleton<ISceneVideoStorageService, SceneVideoStorageService>();
builder.Services.AddSingleton<IVideoAudioProcessor, SceneVideoAudioProcessor>();
builder.Services.AddSingleton<ICharacterImageIdentityRepository, CharacterImageIdentityRepository>();
builder.Services.AddSingleton<ISceneIdentityEvaluationRepository, SceneIdentityEvaluationRepository>();
builder.Services.AddSingleton<ICharacterImageAssetStorageService, CharacterImageAssetStorageService>();
builder.Services.AddScoped<IIdentityControlledRequestCompiler, IdentityControlledRequestCompiler>();
builder.Services.AddScoped<ICharacterImageIdentityService, CharacterImageIdentityService>();
builder.Services.AddSingleton<ISceneAssetRepository, SceneAssetRepository>();
// B-160: the same instance behind a second, narrow contract, so the location-image analysis is written by the one job
// that produces it and no ordinary save of an image row can overwrite it.
builder.Services.AddSingleton<ILocationImageAnalysisStore>(sp => (SceneAssetRepository)sp.GetRequiredService<ISceneAssetRepository>());
builder.Services.AddSingleton<ISceneAssetImageEditRepository, SceneAssetImageEditRepository>();
builder.Services.AddSingleton<MediaEditRepository>();
builder.Services.AddSingleton<IMediaEditRepository>(sp => sp.GetRequiredService<MediaEditRepository>());
builder.Services.AddSingleton<IProducedImageRepository, ProducedImageRepository>();
builder.Services.AddSingleton<IReferenceBootstrapRepository, ReferenceBootstrapRepository>();
builder.Services.AddSingleton<IPosePresetRepository, PosePresetRepository>();
// B-128: the pose library the operator searches, extends and picks from. One store, one search path.
builder.Services.Configure<PoseLibraryOptions>(builder.Configuration.GetSection(PoseLibraryOptions.SectionName));
builder.Services.Configure<PoseStudioOptions>(builder.Configuration.GetSection(PoseStudioOptions.SectionName));
builder.Services.AddSingleton<IPoseLibraryService, PoseLibraryService>();
builder.Services.AddScoped<IPoseExtractionService, PoseExtractionService>();
builder.Services.AddSingleton<IPoseLibraryImporter, PoseLibraryImporter>();
builder.Services.AddSingleton<IPosePackDownloader, PosePackDownloader>();
// B-128: a throwaway pose test render. It picks its mechanism through the same resolver and calls the same clients
// as the render path, and persists nothing — a test has no session to file into.
builder.Services.AddScoped<IPoseTestRenderService, PoseTestRenderService>();
builder.Services.AddSingleton<IImageWorkflowRepository, ImageWorkflowRepository>();
// B-135: one compiler profile per CHECKPOINT. The seed rows are reached from the store's own OpenAsync, so any
// read seeds; a checkpoint with no row is refused by name rather than served an in-code fallback profile.
builder.Services.AddSingleton<IImageCompilerProfileRepository, ImageCompilerProfileRepository>();
// B-157: how a render FRAMES its subjects. The placement ladder and the camera fallback live in the row, never in
// resolver code; a surface with no row is refused by name rather than placed by an invented default.
builder.Services.AddSingleton<IImageStagingProfileRepository, ImageStagingProfileRepository>();
// B-135: the Playground's suites and cells. Operator-authored configuration, so nothing is seeded on open.
builder.Services.AddSingleton<IImageSuiteRepository, ImageSuiteRepository>();
// B-135: the Playground's runs — evidence produced by executing a suite. Nothing is seeded; a re-run is a new row.
builder.Services.AddSingleton<IImageRunRepository, ImageRunRepository>();
// B-135: the Playground's compile step and free-layer executor. The compiler reads the checkpoint's OWN profile
// SystemPrompt, so no compiler instruction is composed in code.
builder.Services.AddScoped<IImageCellPromptCompiler, ImageCellPromptCompiler>();
builder.Services.AddScoped<IImageRunExecutor, ImageRunExecutor>();
// B-135: the catalog render driver. It enqueues REAL images from a suite's cells (one prompt per model) into a run
// container, which is the path that lets an operator run the baseline catalog on BigLust, then Juggernaut, and look.
// A POSE-library suite additionally needs the library (the cell names a pose, and the pose's declared direction decides
// which approved face and body angle each cell conditions on) and the identity roster (the run's character).
builder.Services.AddScoped<IImageSuiteRenderDriver>(provider => new ImageSuiteRenderDriver(
    provider.GetRequiredService<IImageSuiteRepository>(),
    provider.GetRequiredService<ISceneAssetService>(),
    provider.GetRequiredService<ILogger<ImageSuiteRenderDriver>>(),
    provider.GetRequiredService<IPoseLibraryService>(),
    provider.GetRequiredService<ICharacterImageIdentityService>()));
// B-135: the POSE LIBRARY as a suite — one cell per pose, derived from the library rather than authored by hand, so a
// new pack or a corrected pose direction changes what the next run sends with no manifest to maintain.
builder.Services.AddScoped<IPoseLibrarySuiteBuilder, PoseLibrarySuiteBuilder>();
// B-135: prompt catalogs are agent-authored files imported into suites. Read-only from the app's side; the root
// resolves against the working directory and its parents so a repo checkout works without configuration.
builder.Services.Configure<PlaygroundOptions>(builder.Configuration.GetSection(PlaygroundOptions.SectionName));
builder.Services.AddSingleton<IImageSuiteImporter, ImageSuiteImporter>();
builder.Services.AddSingleton<ICharacterIdentityBuildRepository, CharacterIdentityBuildRepository>();
builder.Services.AddSingleton<ICharacterBodyCardRepository, CharacterBodyCardRepository>();
// B-127: the explicit character-instance -> character-template links that own identity.
builder.Services.AddSingleton<ICharacterIdentityLinkRepository, CharacterIdentityLinkRepository>();
// The ONE path from any character id (template / scenario character / asset character) to its identity owner.
builder.Services.AddScoped<ICharacterIdentityOwnerResolver, CharacterIdentityOwnerResolver>();
builder.Services.AddScoped<ICharacterIdentityOwnerLinkService, CharacterIdentityOwnerLinkService>();
builder.Services.AddScoped<ICharacterBodyCardDraftModelResolver, CharacterBodyCardDraftModelResolver>();
builder.Services.AddScoped<ICharacterBodyCardPrefillService, CharacterBodyCardPrefillService>();
builder.Services.AddSingleton<IStancePoseSkeletonProvider, StancePoseSkeletonProvider>();
// The canonical-angle skeletons live in the same pose-library folder but answer a different question ("which view"
// rather than "which pose"), so they are their own reader with their own refusal text.
builder.Services.AddSingleton<IBodyAngleSkeletonProvider, BodyAngleSkeletonProvider>();
builder.Services.AddScoped<IBodyReferenceBriefFactory, BodyReferenceBriefFactory>();
builder.Services.AddScoped<ICharacterIdentityBodyService, CharacterIdentityBodyService>();
builder.Services.AddScoped<IReferenceBootstrapService, ReferenceBootstrapService>();
builder.Services.AddScoped<IImageWorkflowTemplateService, ImageWorkflowTemplateService>();
builder.Services.AddScoped<ICharacterIdentityBuildService, CharacterIdentityBuildService>();
// The one reader of a target kind's persisted step plan (steps, order, handler, prompt template).
builder.Services.AddScoped<ICharacterIdentityStepPlanService, CharacterIdentityStepPlanService>();
builder.Services.AddScoped<ICharacterIdentityFrontService, CharacterIdentityFrontService>();
builder.Services.AddScoped<ICharacterIdentityValidationService, CharacterIdentityValidationService>();
builder.Services.AddScoped<ICharacterIdentityGarmentService, CharacterIdentityGarmentService>();
builder.Services.AddScoped<ICharacterIdentityAnglesService, CharacterIdentityAnglesService>();
builder.Services.AddScoped<ICharacterIdentityPromotionService, CharacterIdentityPromotionService>();
// The ONE owner of running the approved measurement tool (identity Validate + head-aware crop).
builder.Services.AddScoped<ICharacterIdentityMeasurementService, CharacterIdentityMeasurementService>();
builder.Services.AddScoped<IMediaEditHeadMeasurementService, MediaEditHeadMeasurementService>();
builder.Services.AddScoped<SceneImageEditWorkspaceService>();
builder.Services.AddScoped<IImageEditWorkspaceService>(sp => sp.GetRequiredService<SceneImageEditWorkspaceService>());
builder.Services.AddScoped<IImageIdentityEditService>(sp => sp.GetRequiredService<SceneImageEditWorkspaceService>());
// The Asset Manager editor implements the same edit AND identity contracts, so one registration answers both
// (a single instance per scope, exactly as the scene adapter above does).
builder.Services.AddScoped<SceneAssetImageEditWorkspaceService>();
builder.Services.AddScoped<IImageEditWorkspaceService>(sp => sp.GetRequiredService<SceneAssetImageEditWorkspaceService>());
builder.Services.AddScoped<IImageIdentityEditService>(sp => sp.GetRequiredService<SceneAssetImageEditWorkspaceService>());
builder.Services.AddScoped<ImageEditWorkspaceServiceResolver>();
builder.Services.AddSingleton<ICharacterIdentityMeasurementRunner, ProcessCharacterIdentityMeasurementRunner>();
builder.Services.AddHostedService<SceneAssetPendingJobRecovery>();
builder.Services.AddHostedService<TextAnalysisDurableWorker>();
builder.Services.AddSingleton<ICharacterAppearanceVersionRepository, CharacterAppearanceVersionRepository>();
builder.Services.AddSingleton<ICharacterWardrobeLinkRepository, CharacterWardrobeLinkRepository>();
builder.Services.AddSingleton<IWardrobeLeanRuleRepository, WardrobeLeanRuleRepository>();
builder.Services.AddScoped<ICharacterWardrobeLinkService, CharacterWardrobeLinkService>();
builder.Services.AddScoped<IWardrobeLeanRuleService, WardrobeLeanRuleService>();
builder.Services.AddScoped<ICharacterWardrobeReadinessResolver, CharacterWardrobeReadinessResolver>();
builder.Services.AddSingleton<ICharacterLoraRepository, CharacterLoraRepository>();
builder.Services.AddScoped<ICharacterLoraCoveragePlanGenerator, CharacterLoraCoveragePlanGenerator>();
builder.Services.AddScoped<ICharacterLoraCellService, CharacterLoraCellService>();
builder.Services.AddScoped<ICharacterLoraDatasetRegistrationService, CharacterLoraDatasetRegistrationService>();
builder.Services.AddScoped<ILocalLoraTrainerInventoryService, LocalLoraTrainerInventoryService>();
builder.Services.AddSingleton<ICharacterLoraTrainingDispatchAdapter, RunPodCharacterLoraTrainingDispatchAdapter>();
builder.Services.AddSingleton<ICharacterLoraTrainingDispatchAdapter, LocalCharacterLoraTrainingDispatchAdapter>();
builder.Services.AddSingleton<ICharacterLoraTrainingDispatchAdapterRegistry, CharacterLoraTrainingDispatchAdapterRegistry>();
builder.Services.AddScoped<ICharacterLoraTrainingService, CharacterLoraTrainingService>();
builder.Services.AddSingleton<IProductionMediaRepository, ProductionMediaRepository>();
builder.Services.AddSingleton<IProductionMediaCompiler, PonyProductionMediaCompiler>();
builder.Services.AddSingleton<IProductionMediaCompiler, SdxlProductionMediaCompiler>();
builder.Services.AddSingleton<IProductionMediaCompiler, Flux2GenerationProductionMediaCompiler>();
builder.Services.AddSingleton<IProductionMediaCompiler, Flux2EditProductionMediaCompiler>();
builder.Services.AddSingleton<IProductionMediaCompiler, QwenImage2512ProductionMediaCompiler>();
builder.Services.AddSingleton<IProductionMediaCompiler, QwenImageEdit2511ProductionMediaCompiler>();
builder.Services.AddSingleton<IProductionMediaCompilerRegistry, ProductionMediaCompilerRegistry>();
builder.Services.AddScoped<IProductionMediaCompilationService, ProductionMediaCompilationService>();
builder.Services.AddScoped<ICharacterAssetGenerationService, CharacterAssetGenerationService>();
builder.Services.AddSingleton<IProductionDispatchAdapter, RunPodProductionDispatchAdapter>();
builder.Services.AddSingleton<IProductionDispatchAdapter, TogetherProductionDispatchAdapter>();
builder.Services.AddSingleton<IProductionDispatchAdapterRegistry, ProductionDispatchAdapterRegistry>();
builder.Services.AddScoped<IProductionReconciliationService, ProductionReconciliationService>();
builder.Services.AddScoped<IProductionWorkloadService, ProductionWorkloadService>();
builder.Services.AddScoped<IProductionStudioService, ProductionStudioService>();
builder.Services.AddSingleton<ISceneAssetStorageService, SceneAssetStorageService>();
builder.Services.AddScoped<ISceneAssetService, SceneAssetService>();
// B-168: resolves the world/current location-node texts for a prompt's actor, including the per-character voyeur gate.
builder.Services.AddScoped<ILocationNodeTextResolver, LocationNodeTextResolver>();
// B-196: resolves each prompt character's KNOWN wardrobe (linked garments + the stat-driven lean line) for the
// character-data slot. No links, no block; a broken link fails the build by name.
builder.Services.AddScoped<ICharacterWardrobeTextResolver, CharacterWardrobeTextResolver>();
// B-169: the spatial graph. The repository is the runtime store; the layout service is the authoring surface and the
// view service is describe_view/describe_path plus the vantage render entry (both flags default false).
builder.Services.AddSingleton<SpatialRepository>();
builder.Services.AddScoped<ISpatialLayoutService, SpatialLayoutService>();
builder.Services.AddScoped<ISpatialViewService, SpatialViewService>();
// B-169: resolves the per-actor View: text (flag-gated). A miss is null, never a guessed vantage.
builder.Services.AddScoped<IActorViewTextResolver, ActorViewTextResolver>();
builder.Services.AddScoped<ISceneMomentLocationService, SceneMomentLocationService>();
builder.Services.AddScoped<IScenarioLocationContainerService, ScenarioLocationContainerService>();
// B-168 maintenance verbs: rename (node + scenario locations), move (reparent with a cycle guard), delete.
builder.Services.AddScoped<ILocationMaintenanceService, LocationMaintenanceService>();
// The image-tag surface (B-140 D2): a narrow interface so a tag editor or a tag search does not have to depend on -
// or stub - the whole asset lifecycle to read and write the tags on one image. It serves BOTH tag stores - the asset
// library and the app's own rendered images - so a surface names the store rather than choosing a writer.
builder.Services.AddScoped<IImageTagService, ImageTagService>();
builder.Services.AddScoped<IWardrobeItemService, WardrobeItemService>();
builder.Services.AddScoped<ISceneAssetTreeService, SceneAssetTreeService>();
builder.Services.AddScoped<ICharacterAssetCatalogService, CharacterAssetCatalogService>();
builder.Services.AddScoped<IReferenceImageQualityAnalyzer, ReferenceImageQualityAnalyzer>();
builder.Services.AddScoped<ISceneImageService, SceneImageService>();
builder.Services.AddScoped<ISceneImageEditCompilationService, SceneImageEditCompilationService>();
builder.Services.AddScoped<ISceneAssetImageEditCompilationService, SceneAssetImageEditCompilationService>();
// B-133: the preset resolver. A picked lighting/expression preset is assembled deterministically from the prompt
// store's image.preset.* rows - never through the vision compiler - so it needs no model and no qualification.
builder.Services.AddScoped<IImagePresetService, ImagePresetService>();
// B-124 B124-012: the ONE edit pipeline. Subject-specific behaviour is only the source seam.
builder.Services.AddSingleton<IMediaEditSubjectSource, SceneImageMediaEditSubjectSource>();
builder.Services.AddSingleton<IMediaEditSubjectSource, SceneAssetMediaEditSubjectSource>();
builder.Services.AddSingleton<MediaEditSubjectSourceResolver>();
builder.Services.AddScoped<IMediaEditCompilationService, MediaEditCompilationService>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, MediaEditCompilationJobHandler>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, MediaEditDescriptionJobHandler>();
// One reference-set builder for every edit surface (was duplicated in each editing handler).
builder.Services.AddScoped<MediaEditReferenceResolver>();
// The ONE image-editing job + the subject writer seam it runs through.
builder.Services.AddScoped<IMediaEditSubjectWriter, SceneAssetMediaEditSubjectWriter>();
builder.Services.AddScoped<IMediaEditSubjectWriter, SceneImageMediaEditSubjectWriter>();
builder.Services.AddScoped<MediaEditSubjectWriterResolver>();
builder.Services.AddScoped<IDurableBackgroundJobHandler, MediaEditImageEditingJobHandler>();
// B-121 crop step: the deterministic crop engine the editing job uses on its operation path. Stateless
// (arithmetic + ImageSharp), and it never touches a model or the image client.
builder.Services.AddSingleton<IImageCropEngine, ImageCropEngine>();
// B-121 enhance step: the ComfyUI upscaler (the same four-node graph the identity test runner proved) and
// the Lanczos scale-down that brings its output back to the configured long edge.
builder.Services.AddSingleton<IImageUpscaleClient, ComfyUIImageUpscaleClient>();
builder.Services.AddSingleton<IImageResizeEngine, ImageResizeEngine>();
// Operations execute through their own executor, so the editing job stays operation-agnostic. They are
// scoped because the enhance executor resolves the configured editor endpoint, which is scoped.
builder.Services.AddScoped<IMediaEditOperationExecutor, CropOperationExecutor>();
builder.Services.AddScoped<IMediaEditOperationExecutor, EnhanceOperationExecutor>();
// The deterministic horizontal mirror is the identity angle remedy; its pixel work is one engine in the
// shared editing namespace rather than a second image-manipulation path.
builder.Services.AddSingleton<IImageMirrorEngine, ImageMirrorEngine>();
// A REGION edit needs a mask (CASE-21): white where the instruction may change the picture, black where the source
// must survive. One engine builds it, from the operation's own rectangle in percent.
builder.Services.AddSingleton<IImageRegionMaskEngine, ImageRegionMaskEngine>();
builder.Services.AddScoped<MediaEditOperationExecutorResolver>();
builder.Services.AddSingleton<PonySceneImagePromptBuilder>();
builder.Services.AddSingleton<IPonySceneImagePromptBuilder>(sp => sp.GetRequiredService<PonySceneImagePromptBuilder>());
// NOTE: there is deliberately NO registration for ISceneImageLLMPromptBuilder. Both the Pony tag builder and the
// natural-language builder implement that interface (it is the compilers' PromptBuilder surface), so a single
// binding can only ever be right for one dialect and silently wrong for the other - it was bound to the Pony
// builder, which compiled Qwen-Image-2.1 and API prompts as Pony tags (reported 2026-09-24). Each compiler now
// names its builder dialect by concrete type, and SceneImagePromptCompilerRegistryTests guards the rule.
builder.Services.AddSingleton<QwenSceneImageEditPromptCompiler>();
builder.Services.AddSingleton<ISceneImageEditPromptCompiler>(sp => sp.GetRequiredService<QwenSceneImageEditPromptCompiler>());
// B135-008 N2: the 2.1 native editor graph has its own compiler, and a resolver selects by ImageEditorGraphKind.
// The interface binding above stays on the 2511 compiler so existing compile sites keep their current behaviour until
// N2's threading phase moves them onto the resolver.
builder.Services.AddSingleton<QwenImage21EditPromptCompiler>();
builder.Services.AddSingleton<ISceneImageEditPromptCompilerResolver, SceneImageEditPromptCompilerResolver>();
builder.Services.AddSingleton<SdxlSceneImagePromptBuilder>();
builder.Services.AddSingleton<ISdxlSceneImagePromptBuilder>(sp => sp.GetRequiredService<SdxlSceneImagePromptBuilder>());
// B-135 B135-008 route 1: Qwen-Image-2.1 has its own long-form builder (its prompt is NOT the SDXL photography
// brief), registered by concrete type for the same reason as the SDXL builder above.
builder.Services.AddSingleton<QwenSceneImagePromptBuilder>();
builder.Services.AddSingleton<IQwenSceneImagePromptBuilder>(sp => sp.GetRequiredService<QwenSceneImagePromptBuilder>());
// B-137: Krea 2 has its own photographic-brief builder, registered by concrete type for the same reason as the SDXL
// and Qwen builders above - two builders implement ISceneImageLLMPromptBuilder and only one binding can be right.
builder.Services.AddSingleton<Krea2SceneImagePromptBuilder>();
builder.Services.AddSingleton<IKrea2SceneImagePromptBuilder>(sp => sp.GetRequiredService<Krea2SceneImagePromptBuilder>());
builder.Services.AddSingleton<ISceneImagePromptCompiler, PonySceneImagePromptCompiler>();
builder.Services.AddSingleton<ISceneImagePromptCompiler, SdxlSceneImagePromptCompiler>();
builder.Services.AddSingleton<ISceneImagePromptCompiler, ApiSceneImagePromptCompiler>();
builder.Services.AddSingleton<ISceneImagePromptCompiler, FluxSceneImagePromptCompiler>();
builder.Services.AddSingleton<ISceneImagePromptCompiler, QwenImage21SceneImagePromptCompiler>();
builder.Services.AddSingleton<ISceneImagePromptCompiler, Krea2SceneImagePromptCompiler>();
builder.Services.AddSingleton<ISceneImagePromptCompilerRegistry, SceneImagePromptCompilerRegistry>();
// B-135: checkpoint -> compiler profile, resolved from the checkpoint the render actually landed on. A checkpoint
// with no profile is refused by name; there is no family-level fallback profile.
builder.Services.AddSingleton<IImageCompilerProfileResolver, ImageCompilerProfileResolver>();
// B-157: surface -> staging profile, resolved from configured data only. Missing configuration fails fast naming the
// surface; nothing in the render path substitutes a placement.
builder.Services.AddSingleton<IImageStagingProfileResolver, ImageStagingProfileResolver>();
// B-157: the frame-space blocking for a still, derived before compilation from the moment plus that profile.
builder.Services.AddSingleton<ISceneBlockingBuilder, SceneBlockingBuilder>();

// The WARDROBE ITEM prompt compiler (2026-09-29): one compiler per natural-language family, because a garment
// reference has its own framing/backdrop rules and is NOT a scene prompt. A family with no registration (Pony tags)
// is refused by name when the tab is used, rather than served by a fallback that would write a garment prompt in a
// dialect its model does not read.
builder.Services.AddSingleton<IWardrobeItemPromptCompiler>(_ => new NaturalLanguageWardrobeItemPromptCompiler(
    SceneImageModelFamily.QwenImage21, SceneImagePromptDialect.NaturalLanguage));
builder.Services.AddSingleton<IWardrobeItemPromptCompiler>(_ => new NaturalLanguageWardrobeItemPromptCompiler(
    SceneImageModelFamily.Sdxl, SceneImagePromptDialect.SdxlNaturalLanguage));
builder.Services.AddSingleton<IWardrobeItemPromptCompiler>(_ => new NaturalLanguageWardrobeItemPromptCompiler(
    SceneImageModelFamily.Flux, SceneImagePromptDialect.FluxNaturalLanguage));
builder.Services.AddSingleton<IWardrobeItemPromptCompiler>(_ => new NaturalLanguageWardrobeItemPromptCompiler(
    SceneImageModelFamily.Api, SceneImagePromptDialect.NaturalLanguage));
// B-137: Krea 2 is a natural-language family with NO reference conditioning, so a garment reference is compiled as
// a text-only brief like the other natural-language families. No reference-image strategy is offered for it.
builder.Services.AddSingleton<IWardrobeItemPromptCompiler>(_ => new NaturalLanguageWardrobeItemPromptCompiler(
    SceneImageModelFamily.Krea2, SceneImagePromptDialect.Krea2NaturalLanguage));
builder.Services.AddSingleton<IWardrobeItemPromptCompilerRegistry, WardrobeItemPromptCompilerRegistry>();

// Prompt-queue navigation resilience (B-027)
builder.Services.AddSingleton<RolePlaySubmissionTracker>();
builder.Services.AddSingleton<IRolePlaySubmissionTracker>(sp => sp.GetRequiredService<RolePlaySubmissionTracker>());

// Increase SignalR message size for large text editing (combined story text)
builder.Services.AddSignalR(o => o.MaximumReceiveMessageSize = 1024 * 1024); // 1 MB

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var sqlitePersistence = scope.ServiceProvider.GetRequiredService<ISqlitePersistence>();
    await sqlitePersistence.InitializeAsync();

    // Pose metadata maintenance (B-136): a headless, one-shot way to fill metadata for poses that are already in
    // the store, without opening the app. It calls the SAME importer path the Pose Library page calls, so there is
    // one place that derives metadata rather than a second implementation for offline use.
    if (args.Contains("--backfill-pose-metadata", StringComparer.OrdinalIgnoreCase))
    {
        var backfill = await scope.ServiceProvider.GetRequiredService<IPoseLibraryImporter>().EnsureMetadataAsync();

        Console.WriteLine(
            $"Pose metadata backfill: {backfill.Examined} examined, {backfill.Filled} filled, "
            + $"{backfill.Unchanged} already had metadata, {backfill.NotDeclared.Count} category/categories "
            + "with no declaration in their pack.json.");

        foreach (var notDeclared in backfill.NotDeclared) Console.WriteLine($"  not declared: {notDeclared}");

        return;
    }

    // Pose direction correction (B-136): re-points poses that are stored as "front" only because the original
    // measurement could not see a 3/4 or a profile — the shoulder ORDERING stays negative all the way through a
    // 45-degree turn. Same importer as the page uses, so there is one implementation of the classification.
    if (args.Contains("--recompute-pose-facing", StringComparer.OrdinalIgnoreCase))
    {
        var recompute = await scope.ServiceProvider.GetRequiredService<IPoseLibraryImporter>().RecomputeFacingAsync();

        Console.WriteLine(
            $"Pose facing recompute: {recompute.Examined} examined, {recompute.Repointed} re-pointed, "
            + $"{recompute.Flagged} flagged for review, {recompute.LeftAlone} left alone.");

        return;
    }

    // B-124 B124-012: the single media edit store. Creates it and runs the one-time backfill out
    // of the two legacy edit stores so both edit surfaces share one schema and one code path.
    var mediaEditReport = await scope.ServiceProvider.GetRequiredService<MediaEditRepository>().EnsureSchemaAsync();
    if (mediaEditReport.Total > 0)
    {
        app.Logger.LogInformation(
            "Media edit store migration copied {Sessions} sessions, {Attempts} attempts and {Revisions} prompt revisions out of the legacy scene/asset edit stores.",
            mediaEditReport.Sessions, mediaEditReport.Attempts, mediaEditReport.Revisions);
    }

    // B-122 Phase 0: the character body card — one row per character, the single owner of the invariant
    // body description. Created at startup like the other reference stores.
    await scope.ServiceProvider.GetRequiredService<ICharacterBodyCardRepository>().EnsureSchemaAsync();

    // B-127: the explicit identity links (character instance -> character template).
    await scope.ServiceProvider.GetRequiredService<ICharacterIdentityLinkRepository>().EnsureSchemaAsync();

    // The identity build store owns the shipped step plans (Face and, since B-122 Phase 0, Body). Ensuring it at
    // startup keeps the seeded plans in the database from the moment the app is up, instead of on first use.
    await scope.ServiceProvider.GetRequiredService<ICharacterIdentityBuildRepository>().EnsureSchemaAsync();

    // B-137: the scene-LoRA catalog (non-identity LoRAs per model family). Ensured at startup so the table exists
    // from boot - a catalog read must never be the thing that creates its own store (the B-122 LoRA-policy defect
    // was exactly that: a public EnsureSchemaAsync nobody called, so the first read died on a missing row).
    await scope.ServiceProvider.GetRequiredService<ISceneLoraRepository>().EnsureSchemaAsync();

    var themeCatalogService = scope.ServiceProvider.GetRequiredService<IThemeCatalogService>();
    await themeCatalogService.SeedDefaultsAsync();

    var scenarioGuidanceSeedService = scope.ServiceProvider.GetRequiredService<ScenarioGuidanceTemplateSeedService>();
    await scenarioGuidanceSeedService.SeedDefaultsAsync();

    var finishingMoveMatrixSeedService = scope.ServiceProvider.GetRequiredService<FinishingMoveMatrixSeedService>();
    await finishingMoveMatrixSeedService.SeedDefaultsAsync();

    var rpPositionSeedService = scope.ServiceProvider.GetRequiredService<RPPositionSeedService>();
    await rpPositionSeedService.SeedDefaultsAsync();

    var steerPositionMatrixSeedService = scope.ServiceProvider.GetRequiredService<SteerPositionMatrixSeedService>();
    await steerPositionMatrixSeedService.SeedDefaultsAsync();

    var finishLocationSeedService = scope.ServiceProvider.GetRequiredService<RPFinishLocationSeedService>();
    await finishLocationSeedService.SeedDefaultsAsync();

    var finishFacialTypeSeedService = scope.ServiceProvider.GetRequiredService<RPFinishFacialTypeSeedService>();
    await finishFacialTypeSeedService.SeedDefaultsAsync();

    var finishReceptivitySeedService = scope.ServiceProvider.GetRequiredService<RPFinishReceptivityLevelSeedService>();
    await finishReceptivitySeedService.SeedDefaultsAsync();

    var finishHisControlSeedService = scope.ServiceProvider.GetRequiredService<RPFinishHisControlLevelSeedService>();
    await finishHisControlSeedService.SeedDefaultsAsync();

    var finishTransitionSeedService = scope.ServiceProvider.GetRequiredService<RPFinishTransitionActionSeedService>();
    await finishTransitionSeedService.SeedDefaultsAsync();


    var statKeywordCategoryService = scope.ServiceProvider.GetRequiredService<IStatKeywordCategoryService>();
    await statKeywordCategoryService.SeedDefaultsAsync();

    var climaxBeatRepository = scope.ServiceProvider.GetRequiredService<IClimaxBeatRepository>();
    await climaxBeatRepository.SeedDefaultsAsync();

    var themePreferenceService = scope.ServiceProvider.GetRequiredService<IThemePreferenceService>();
    await themePreferenceService.AutoLinkToCatalogAsync();

    // Seed a default ScenarioEngineSettings row if none exists (fail-fast LoadAsync requires a row).
    var engineSettingsRepository = scope.ServiceProvider.GetRequiredService<IScenarioEngineSettingsRepository>();
    try
    {
        await engineSettingsRepository.LoadAsync();
    }
    catch (InvalidOperationException)
    {
        await engineSettingsRepository.SaveAsync(new DreamGenClone.Domain.RolePlay.ScenarioEngineSettings());
    }

    var characterProfileService = scope.ServiceProvider.GetRequiredService<ICharacterProfileService>();
    await characterProfileService.EnsureDefaultsAsync();

    // B-170 T-S2-15: the Drama content seeder. Idempotent; seeds the six Drama Model Manager rows (copying the
    // RolePlayGeneration model) and every entry of the versioned content pack under content/drama/. It runs after the
    // existing seeders so the FunctionModelDefaults rows it copies from already exist.
    var dramaSeeder = scope.ServiceProvider.GetRequiredService<DramaContentSeeder>();
    var dramaContentDirectory = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "content", "drama"));
    var dramaSeedReport = await dramaSeeder.SeedAsync(dramaContentDirectory);
    app.Logger.LogInformation(
        "Drama Engine content seed: inserted={Inserted} upgraded={Upgraded} skippedOperatorEdited={Skipped} unchanged={Unchanged}.",
        dramaSeedReport.Inserted.Count,
        dramaSeedReport.Upgraded.Count,
        dramaSeedReport.SkippedOperatorEdited.Count,
        dramaSeedReport.Unchanged);
}

// Health checks are manual only: Model Manager → "Re-check All" or a row's "Test" button.
// Never run them on startup — a health check must never issue billable inference (see ProviderModelsProbe).

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.Use(async (context, next) =>
{
    using (LogContext.PushProperty("CorrelationId", context.TraceIdentifier))
    {
        await next();
    }
});


app.UseAntiforgery();

// Serve generated scene images from the git-ignored scene-image root (kept out of wwwroot).
var sceneImageRoot = app.Services.GetRequiredService<IOptions<PersistenceOptions>>().Value.SceneImageRoot;
var sceneImageFullPath = Path.GetFullPath(sceneImageRoot);
Directory.CreateDirectory(sceneImageFullPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(sceneImageFullPath),
    RequestPath = "/scene-images"
});

// Serve composed scene videos from the git-ignored video root (kept out of wwwroot). StaticFiles answers HTTP Range
// requests natively, which is what makes the Queue tab's <video> element seekable.
var sceneVideoRoot = app.Services.GetRequiredService<IOptions<PersistenceOptions>>().Value.SceneVideoRoot;
var sceneVideoFullPath = Path.GetFullPath(sceneVideoRoot);
Directory.CreateDirectory(sceneVideoFullPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(sceneVideoFullPath),
    RequestPath = "/scene-videos"
});

app.MapStaticAssets();
app.MapGet("/administration/backups/{backupId}/download", async (string backupId, AdministrationFacade facade, CancellationToken cancellationToken) =>
{
    var download = await facade.GetBackupDownloadAsync(backupId, cancellationToken);
    if (download is null)
    {
        return Results.NotFound();
    }

    return Results.File(download.Value.FilePath, "application/octet-stream", download.Value.Backup.FileName);
});
app.MapGet("/asset-studio/{assetId}/download", async (string assetId, ISceneAssetService assetService, CancellationToken cancellationToken) =>
{
    var (asset, stream) = await assetService.OpenForDownloadAsync(assetId, cancellationToken);
    var name = string.IsNullOrWhiteSpace(asset.Name) ? asset.Id : asset.Name;
    var extension = Path.GetExtension(asset.FileRelativePath ?? string.Empty);
    if (string.IsNullOrWhiteSpace(extension)) extension = ".png";
    return Results.Stream(stream, asset.MediaType, $"{name}{extension}");
});
app.MapGet("/asset-studio/images/{imageId}/download", async (string imageId, ISceneAssetService assetService, CancellationToken cancellationToken) =>
{
    var (asset, image, stream) = await assetService.OpenImageForDownloadAsync(imageId, cancellationToken);
    var extension = Path.GetExtension(image.FileRelativePath ?? string.Empty);
    if (string.IsNullOrWhiteSpace(extension)) extension = ".png";
    return Results.Stream(stream, image.MediaType, $"{asset.Name}-{image.Id[..8]}{extension}");
});
// A rendered image's bytes as a download. Its own route rather than one shared with the asset store, because the two
// images are different rows in different stores: an id is only meaningful inside the store that issued it.
app.MapGet("/roleplay/scene-images/{imageId}/download", async (
    string imageId,
    ISceneImageRepository images,
    ISceneImageStorageService sceneImageStorage,
    CancellationToken cancellationToken) =>
{
    var image = await images.GetImageAsync(imageId, cancellationToken)
        ?? throw new InvalidOperationException($"Scene image '{imageId}' was not found, so it cannot be downloaded.");
    if (string.IsNullOrWhiteSpace(image.FileRelativePath))
    {
        throw new InvalidOperationException(
            $"Scene image '{imageId}' has no stored bytes ({image.Status}), so there is nothing to download.");
    }

    var stream = await sceneImageStorage.OpenReadAsync(image.FileRelativePath, cancellationToken);
    var extension = Path.GetExtension(image.FileRelativePath);
    if (string.IsNullOrWhiteSpace(extension)) extension = ".png";
    var name = string.IsNullOrWhiteSpace(image.DisplayName) ? image.Id[..8] : image.DisplayName;
    return Results.Stream(stream, "application/octet-stream", $"{name}{extension}");
});
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// B-177 (S1): makes the entry-point type visible to the SessionHarness project's WebApplicationFactory<Program>.
public partial class Program { }
