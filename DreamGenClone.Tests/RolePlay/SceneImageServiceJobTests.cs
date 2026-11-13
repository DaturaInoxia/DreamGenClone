using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.ModelManager;
using DreamGenClone.Application.Processing;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Infrastructure.Persistence;
using DreamGenClone.Infrastructure.Storage;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.RolePlay.Editing;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using DreamGenClone.Web.Domain.Story;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

public sealed class SceneImageServiceJobTests
{
    private const string CurrentBeatsJson = "[{\"schemaVersion\":3,\"beatId\":\"beat-1\",\"order\":2,\"label\":\"Kitchen confession\",\"visualDescription\":\"She steps closer in the kitchen.\",\"interactionIds\":[\"i1\"],\"subjectCharacterNames\":[\"Wife\"],\"characters\":[{\"name\":\"Wife\",\"profileId\":null,\"involvement\":\"active\",\"physicalLocation\":\"Kitchen\",\"position\":\"beside the kitchen table\",\"actionOrObservation\":\"steps closer\",\"sightline\":\"toward the other person\",\"visibleCharacterNames\":[],\"clothing\":\"blue dress\"}],\"location\":\"Kitchen\",\"timeOfDay\":\"Evening\",\"lighting\":\"warm overhead light\",\"environment\":\"quiet kitchen\",\"mood\":\"intimate\",\"excerpt\":\"She steps closer in the kitchen.\"}]";
    private const string EditorModelId = "editor-1";

    [Fact]
    public void BuildFaceOnlyIdentityInstructionRequiresIdentityFeatureTransfer()
    {
        var instruction = SceneImageService.BuildFaceOnlyIdentityInstruction([(1, "Becky")]);

        Assert.Contains("Reference image 2 is the approved face identity reference for Becky", instruction, StringComparison.Ordinal);
        Assert.Contains("distinguishing facial geometry, eye color and shape, eyebrows, nose, lips, freckles", instruction, StringComparison.Ordinal);
        Assert.Contains("existing scene's visible neck and body skin tone as authoritative", instruction, StringComparison.Ordinal);
        Assert.Contains("Preserve everything outside those selected face regions exactly", instruction, StringComparison.Ordinal);
    }

    /// <summary>
    /// Pins the face-primary "Picture N" recipe, and the locator's SHAPE.
    ///
    /// <para>
    /// The locator is a field the vision compiler fills, and it came back as a clause ("on the image left") while
    /// this sentence was written as "the woman at center-left": the result was "the woman at on the image left", a
    /// target the editor could not bind to a face, so the reference portrait was composited into the frame instead
    /// of swapping the face — measured 2026-10-13 against the same reference image and model that produced a clean
    /// swap from a v1 analysis. The locator now rides in a parenthetical, so the sentence reads the same whether the
    /// compiler writes a bare place or a phrase and cannot be mangled by what it writes.
    /// </para>
    /// </summary>
    [Fact]
    public void BuildFaceOnlyIdentityInstructionUsesFacePrimaryPictureRecipe()
    {
        var instruction = SceneImageService.BuildEditorIdentityInstruction(
        [
            (1, "woman", "image left"),
            (2, "man", "image right")
        ]);

        Assert.Contains("Apply the face of the person shown in Picture 2 to the woman (position: image left).", instruction, StringComparison.Ordinal);
        Assert.Contains("Keep that person's facial identity consistent with Picture 2 for the entire image; do not change anyone else.", instruction, StringComparison.Ordinal);
        Assert.Contains("Apply the face of the person shown in Picture 3 to the man (position: image right).", instruction, StringComparison.Ordinal);
        Assert.Contains("Keep the pose, bodies, position, clothing, lighting, and everything else in the image exactly unchanged except the selected faces.", instruction, StringComparison.Ordinal);
    }

    /// <summary>
    /// The exact drift that produced the tiled face: a locator written as a direction clause. The sentence must
    /// still read as English, and must never contain the spliced form that broke it.
    /// </summary>
    [Theory]
    [InlineData("on the image left")]
    [InlineData("left side of the frame")]
    [InlineData("center-left")]
    public void BuildEditorIdentityInstruction_KeepsAnyLocatorShapeOutOfTheSentenceGrammar(string locator)
    {
        var instruction = SceneImageService.BuildEditorIdentityInstruction([(1, "woman", locator)]);

        Assert.Contains($"to the woman (position: {locator}).", instruction, StringComparison.Ordinal);
        Assert.DoesNotContain($"at {locator}", instruction, StringComparison.Ordinal);
        Assert.DoesNotContain(" at on ", instruction, StringComparison.Ordinal);
    }

    /// <summary>
    /// Pins the FULL face-only identity instruction for the two-character case, verbatim.
    /// </summary>
    /// <remarks>
    /// The UI's identity action persists this exact text as the edit prompt (the freeform instruction it
    /// passes to EnqueueIdentityAsync is discarded), and the offline proof runner
    /// (helpers/local-comfyui-host/run-local-aio-edit-proof.ps1, -IdentityBindingsPath) reproduces it so a
    /// proof render sends what the app sends. The runner's copy is hand-kept, so any edit here MUST be
    /// mirrored there in the same change - this test is what fails when they drift.
    /// </remarks>
    [Fact]
    public void BuildFaceOnlyIdentityInstructionIsPinnedForTwoCharacterIdentityPass()
    {
        var instruction = SceneImageService.BuildFaceOnlyIdentityInstruction([(1, "Becky"), (2, "Dean")]);

        Assert.Equal(
            """Identity correction only for the selected character faces: Becky, Dean. Image 1 is the existing scene and must remain the base image. Reference image 2 is the approved face identity reference for Becky and applies only to that character's face in image 1. Reference image 3 is the approved face identity reference for Dean and applies only to that character's face in image 1. The additional approved face images are identity references only, not replacement images or composition sources. Transfer the approved reference identity into the matching face region: preserve and reproduce the reference's distinguishing facial geometry, eye color and shape, eyebrows, nose, lips, freckles, complexion markers, and hairline-adjacent facial details, adapted to the existing face's scale, angle, expression, and lighting. Use the reference only to correct face-local identity details for those selected characters. Treat the existing scene's visible neck and body skin tone as authoritative: harmonize the corrected face skin tone, undertone, exposure, and shading with that body under the existing scene lighting, without importing a mismatched complexion from the reference. Preserve everything outside those selected face regions exactly: every person and unselected face, bodies, poses, hands, clothing, accessories, expression, action, scene geometry, framing, camera, crop, background, objects, lighting, color, and composition. Do not copy the reference image framing, background, body, pose, clothing, or lighting. Do not add, remove, move, restyle, or otherwise alter anything outside the selected character face regions.""",
            instruction);
    }

    /// <summary>
    /// Records the shared edit run the scene service queues (B-124 B124-012). The scene path must reach
    /// the ONE editing pipeline, so a call to any other member would be a real defect.
    /// </summary>
    private sealed class RecordingMediaEditCompilationService : IMediaEditCompilationService
    {
        public List<MediaEditRunRequest> Runs { get; } = [];

        public List<MediaEditOperationRunRequest> OperationRuns { get; } = [];

        public Task EnqueueRunAsync(MediaEditRunRequest request, CancellationToken cancellationToken = default)
        {
            Runs.Add(request);
            return Task.CompletedTask;
        }

        public Task EnqueueOperationRunAsync(
            MediaEditOperationRunRequest request, CancellationToken cancellationToken = default)
        {
            OperationRuns.Add(request);
            return Task.CompletedTask;
        }

        public Task<MediaEditSession> CreateSessionAsync(
            DreamGenClone.Web.Application.RolePlay.Models.CreateMediaEditSessionRequest request,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<MediaEditCompilationAttempt> EnqueueCompilationAsync(
            DreamGenClone.Web.Application.RolePlay.Models.EnqueueMediaEditCompilationRequest request,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task EnqueueDescriptionAsync(string editSessionId, bool force = false, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<MediaEditPromptRevision> AppendPromptRevisionAsync(
            DreamGenClone.Web.Application.RolePlay.Models.AppendMediaEditPromptRevisionRequest request,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<MediaEditSession?> GetSessionAsync(string editSessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<MediaEditCompilationAttempt?> GetLatestAttemptAsync(string editSessionId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<MediaEditPromptRevision>> ListRevisionsAsync(string attemptId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class CapturingBackgroundJobQueue : IBackgroundJobQueue, IDurableBackgroundJobQueue
    {
        public List<(string JobType, string PayloadJson, string? DedupeKey)> Enqueued { get; } = [];
        public List<DurableBackgroundJob> DurableJobs { get; } = [];

        public bool Enqueue(string jobType, string payloadJson, string? dedupeKey = null)
        {
            Enqueued.Add((jobType, payloadJson, dedupeKey));
            return true;
        }

        public ValueTask<BackgroundJobEnvelope> DequeueAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Not used in this test.");
        public void MarkProcessing(string jobId) { }
        public void MarkCompleted(string jobId) { }
        public void MarkFailed(string jobId, string errorMessage) { }

        public Task<bool> TryEnqueueAsync(DurableBackgroundJob job, CancellationToken cancellationToken = default)
        {
            DurableJobs.Add(job);
            Enqueued.Add((job.JobType, job.PayloadJson, job.DedupeKey));
            return Task.FromResult(true);
        }

        public Task<bool> TryActivateAsync(string jobId, DateTime activatedUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task<DurableBackgroundJob?> GetAsync(string jobId, CancellationToken cancellationToken = default)
            => Task.FromResult<DurableBackgroundJob?>(null);

        public Task<bool> TryCancelAsync(string jobId, DateTime cancelledUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public Task WaitForWorkAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class TestImageEditorModelResolver : IImageEditorModelResolver
    {
        public Task<ResolvedImageEditorModel> ResolveAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(CreateResolvedModel());

        public Task<ResolvedImageEditorModel> ResolveByIdAsync(string modelId, CancellationToken cancellationToken = default)
        {
            Assert.Equal(EditorModelId, modelId);
            return Task.FromResult(CreateResolvedModel());
        }

        public Task<IReadOnlyList<SceneImageModelChoice>> ListImageEditorModelsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SceneImageModelChoice>>([]);

        private static ResolvedImageEditorModel CreateResolvedModel() => new(
            "https://qwen.test", 60, null, "qwen-test", "Test Qwen", ImageContentPolicy.Unknown,
            "qwen.safetensors", "text-encoder.safetensors", "vae.safetensors", 40, 4,
            "euler", "simple", 1, 3.1, 1, ImageProtocol.ComfyUiServerless, EditorModelId);
    }

    private sealed class WarmImageEditorEndpointReadiness : IImageEditorEndpointReadiness
    {
        public Task<bool> IsWarmAsync(ResolvedImageEditorModel model, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }

    private sealed class StubSessionService : ISessionService
    {
        private readonly RolePlaySession? _session;
        public StubSessionService(RolePlaySession? session) => _session = session;

        public Task<RolePlaySession?> LoadRolePlaySessionAsync(string sessionId, CancellationToken cancellationToken = default)
            => Task.FromResult(_session);

        public Task SaveStorySessionAsync(StorySession session, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveRolePlaySessionAsync(RolePlaySession session, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<StorySession?> LoadStorySessionAsync(string sessionId, CancellationToken cancellationToken = default) => Task.FromResult<StorySession?>(null);
        public Task<IReadOnlyList<SessionListItem>> GetSessionsByTypeAsync(string sessionType, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SessionListItem>>([]);
        public Task<SessionExportEnvelope?> GetExportEnvelopeAsync(string sessionId, CancellationToken cancellationToken = default) => Task.FromResult<SessionExportEnvelope?>(null);
        public Task<bool> DeleteAsync(string sessionId, CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    /// <summary>
    /// Minimal <see cref="IModelResolutionService"/> used only by render-enqueue tests, which reach
    /// <c>ResolveRenderModelForDispatchAsync</c>. Returns a fixed SDXL-family resolved model.
    /// </summary>
    private sealed class TestModelResolutionService : IModelResolutionService
    {
        public Task<ResolvedModel> ResolveAsync(
            AppFunction function, string? sessionModelId = null, double? sessionTemperature = null,
            double? sessionTopP = null, int? sessionMaxTokens = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Text model resolution is not used in these render tests.");

        public Task<ResolvedModel> ResolveImagePromptModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Text model resolution is not used in these render tests.");

        public Task<ResolvedImageModel> ResolveImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
            => Task.FromResult(CreateModel(SceneImagePromptStyle.NaturalLanguage));

        public Task<ResolvedImageModel> ResolveImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
        {
            Assert.False(string.IsNullOrWhiteSpace(modelId));
            return Task.FromResult(CreateModel(SceneImagePromptStyle.NaturalLanguage));
        }

        public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelAsync(string? sessionOverrideId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Identity resolution is not used in these render tests.");

        public Task<ResolvedIdentityImageModel> ResolveIdentityImageModelByIdAsync(string modelId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Identity resolution is not used in these render tests.");

        public Task<ResolvedImageModel> ResolveImagePromptGenerationModelAsync(
            SceneImagePromptStyle promptStyle, string? preferredModelId, CancellationToken cancellationToken = default)
            => Task.FromResult(CreateModel(promptStyle));

        public Task<IReadOnlyList<SceneImageModelChoice>> ListSceneImageModelsAsync(bool identityCapableOnly, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SceneImageModelChoice>>([]);

        private static ResolvedImageModel CreateModel(SceneImagePromptStyle style)
        {
            var isPony = style == SceneImagePromptStyle.PonyV6Tags;
            return new ResolvedImageModel(
                "https://img.test",
                "/generate",
                60,
                null,
                isPony ? "ponyRealism_V23ULTRA.safetensors" : "bigLust_v16.safetensors",
                ImageContentPolicy.AdultAllowed,
                "Test Provider",
                false,
                isPony ? SceneImageModelFamily.Pony : SceneImageModelFamily.Sdxl,
                isPony ? SceneImagePromptDialect.PonyV6Tags : SceneImagePromptDialect.SdxlNaturalLanguage,
                ImageProtocol.ComfyUi,
                "http://comfy.test:8188");
        }
    }

    private static (SceneImageService service, CapturingBackgroundJobQueue queue, SceneImageRepository repo, SceneImageStorageService storage, string dbPath, string root)
        Build(RolePlaySession? session, string beatsJson = CurrentBeatsJson, RecordingMediaEditCompilationService? mediaEdits = null, ISceneImageProductionService? productionService = null, IReferenceStrategyResolver? referenceStrategies = null)
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"scene-image-svc-{Guid.NewGuid():N}.db");
        var root = Path.Combine(Path.GetTempPath(), $"scene-image-svc-files-{Guid.NewGuid():N}");
        var persistenceOptions = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False", SceneImageRoot = root });
        new SqlitePersistence(
            persistenceOptions,
            Options.Create(new LmStudioOptions()),
            Options.Create(new StoryAnalysisOptions()),
            Options.Create(new ScenarioAdaptationOptions()),
            NullLogger<SqlitePersistence>.Instance).InitializeAsync().GetAwaiter().GetResult();
        var repo = new SceneImageRepository(persistenceOptions);
        var editRepository = new SceneImageEditRepository(persistenceOptions);
        var productionGroupRepository = new SceneImageProductionGroupRepository(persistenceOptions);
        var momentEnrichmentRepository = new SceneMomentEnrichmentRepository(persistenceOptions);
        var storage = new SceneImageStorageService(
            persistenceOptions,
            NullLogger<SceneImageStorageService>.Instance);
        var queue = new CapturingBackgroundJobQueue();
        var stateRepository = new RolePlayStateRepository(Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath}" }));
        if (session is not null)
        {
            var turn = stateRepository.StartTurnAsync(session.Id, "Test", "Test", null, "i1").GetAwaiter().GetResult();
            stateRepository.CompleteTurnAsync(session.Id, turn.TurnId, ["i1"], succeeded: true).GetAwaiter().GetResult();
            repo.UpsertBeatAnalysisAsync(new SceneImageBeatAnalysisRecord
            {
                Id = "analysis-1",
                SessionId = session.Id,
                TurnId = turn.TurnId,
                AnchorInteractionId = "i1",
                Status = SceneImageBeatAnalysisStatus.Complete,
                BeatsJson = beatsJson
            }).GetAwaiter().GetResult();
        }
        var service = new SceneImageService(
            new StubSessionService(session),
            repo,
            editRepository,
            storage,
            queue,
            new SceneImageTurnResolver(stateRepository),
            productionGroupRepository,
            momentEnrichmentRepository,
            new CompiledMediaBriefRepository(persistenceOptions),
            productionService,
            new TestModelResolutionService(),
            NullLogger<SceneImageService>.Instance,
            imageEditorModelResolver: new TestImageEditorModelResolver(),
            imageEditorEndpointReadiness: new WarmImageEditorEndpointReadiness(),
            durableJobQueue: queue,
            mediaEdits: mediaEdits ?? new RecordingMediaEditCompilationService(),
            referenceStrategies: referenceStrategies);
        return (service, queue, repo, storage, dbPath, root);
    }

    // ---- B130-001: a native-reference render carries its identity faces ----------------------------------
    // Identity on the native route travels as REFERENCE IMAGES, and the render handler builds them from
    // SceneImageRecord.IdentityReferenceBindingsJson. That column used to be written only by the identity EDIT
    // paths, so a native-reference CREATE arrived with none: the render failed fast on an empty reference set, or
    // rendered the location and silently dropped every face. These tests pin the fix, and pin the fail-fast
    // paths, because "rendered without the face you asked for" is the one outcome the reference rules forbid.

    [Fact]
    public async Task EnqueueRenderAsync_NativeReference_WithoutProductionService_FailsFastNamingIt()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            // Identity IS requested here, which is the only reason the production service is needed at all: a
            // native render that asks for no identity never reaches this dependency.
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft",
                RenderMode = SceneImageRenderMode.NativeReference,
                ProductionGroupId = "group-1",
                IdentityPacks = [new IdentityPackSelection { PackId = "pack-1", CharacterLabel = "Becky" }]
            }));

            Assert.Contains("production service", error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_NativeReference_RequestingIdentityWithoutProductionGroup_FailsFastNamingIt()
    {
        var session = MakeSession();
        var production = new StubNativeIdentityProductionService();
        var (service, queue, repo, _, dbPath, root) = Build(session, productionService: production);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            // Identity packs with no production group: there is no visible cast to validate them against, so the
            // request cannot be honoured. Rendering faceless instead is the outcome the rules forbid.
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft",
                RenderMode = SceneImageRenderMode.NativeReference,
                IdentityPacks = [new IdentityPackSelection { PackId = "pack-1", CharacterLabel = "Becky" }]
            }));

            Assert.Contains("production group", error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_NativeReference_NoIdentityRequestedOrGroup_BindsNothingAndStillRenders()
    {
        var session = MakeSession();
        var production = new StubNativeIdentityProductionService();
        var (service, queue, repo, _, dbPath, root) = Build(session, productionService: production);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a location only",
                RenderMode = SceneImageRenderMode.NativeReference
            });

            // A native render that asks for no identity is legitimate: its references are the scene-asset bindings.
            // Requiring a production group here would have forbidden that, which is why this is pinned.
            Assert.Null(record.IdentityReferenceBindingsJson);
            Assert.Empty(production.RequestedGroupIds);
            Assert.Single(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_NativeReference_WritesOrderedIdentityFaceBindings()
    {
        var session = MakeSession();
        var production = StubNativeIdentityProductionService.WithBothCharacters();
        var (service, queue, repo, _, dbPath, root) = Build(session, productionService: production);
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "native-refs", "moment-native-refs");
            var brief = await CreateStillBriefAsync(dbPath, group);
            var prompt = CreateCanonicalPromptRecord(group, brief);
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "two people in the shed",
                ProductionGroupId = group.Id,
                CompiledMediaBriefId = brief.Id,
                Pov = group.Pov,
                RenderMode = SceneImageRenderMode.NativeReference,
                // Deliberately the REVERSE of the readiness order: the bindings must follow the request, because
                // slot order is request data (it sets placement) and not an implementation detail.
                IdentityPacks =
                [
                    new IdentityPackSelection { PackId = StubNativeIdentityProductionService.DeanPackId, CharacterLabel = "Dean" },
                    new IdentityPackSelection { PackId = StubNativeIdentityProductionService.BeckyPackId, CharacterLabel = "Becky" }
                ]
            });

            Assert.Single(production.RequestedGroupIds);
            Assert.Equal(group.Id, production.RequestedGroupIds[0]);
            Assert.NotNull(record.IdentityReferenceBindingsJson);

            using var document = JsonDocument.Parse(record.IdentityReferenceBindingsJson!);
            var bindings = document.RootElement.EnumerateArray().ToArray();
            Assert.Equal(2, bindings.Length);

            Assert.Equal(1, bindings[0].GetProperty("ordinal").GetInt32());
            Assert.Equal(StubNativeIdentityProductionService.DeanCharacterId, bindings[0].GetProperty("characterId").GetString());
            Assert.Equal(StubNativeIdentityProductionService.DeanFacePath, bindings[0].GetProperty("fileRelativePath").GetString());
            Assert.Equal(StubNativeIdentityProductionService.DeanFaceSha256, bindings[0].GetProperty("sha256").GetString());

            Assert.Equal(2, bindings[1].GetProperty("ordinal").GetInt32());
            Assert.Equal(StubNativeIdentityProductionService.BeckyCharacterId, bindings[1].GetProperty("characterId").GetString());
            Assert.Equal(StubNativeIdentityProductionService.BeckyFacePath, bindings[1].GetProperty("fileRelativePath").GetString());

            // IdentityPacksJson documents itself as IdentityControlled-only; the native route carries its faces in
            // the bindings instead, so populating both would be two sources of truth for one render.
            Assert.Null(record.IdentityPacksJson);
            Assert.Single(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_NativeReference_RequestedPackNotApproved_FailsFastAndNamesIt()
    {
        var session = MakeSession();
        var production = StubNativeIdentityProductionService.WithBothCharacters();
        var (service, queue, repo, _, dbPath, root) = Build(session, productionService: production);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "two people",
                RenderMode = SceneImageRenderMode.NativeReference,
                ProductionGroupId = "group-1",
                IdentityPacks = [new IdentityPackSelection { PackId = "pack-not-approved", CharacterLabel = "Ken" }]
            }));

            Assert.Contains("pack-not-approved", error.Message, StringComparison.Ordinal);
            Assert.Empty(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_NonNativeModes_LeaveIdentityBindingsNull()
    {
        var session = MakeSession();
        var production = StubNativeIdentityProductionService.WithBothCharacters();
        var (service, _, repo, _, dbPath, root) = Build(session, productionService: production);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft",
                RenderMode = SceneImageRenderMode.PromptOnly
            });

            // The native resolver must not run for the other modes: a prompt-only render has no face references,
            // and claiming it does would make the renderer look for images that were never chosen.
            Assert.Null(record.IdentityReferenceBindingsJson);
            Assert.Empty(production.RequestedGroupIds);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_NativeReference_NoPacksNamed_DoesNotInventTheVisibleCast()
    {
        var session = MakeSession();
        var production = StubNativeIdentityProductionService.WithBothCharacters();
        var (service, queue, repo, _, dbPath, root) = Build(session, productionService: production);
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "native-nopacks", "moment-native-nopacks");
            var brief = await CreateStillBriefAsync(dbPath, group);
            var prompt = CreateCanonicalPromptRecord(group, brief);
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "the shed",
                ProductionGroupId = group.Id,
                CompiledMediaBriefId = brief.Id,
                Pov = group.Pov,
                RenderMode = SceneImageRenderMode.NativeReference
            });

            // The cast HAS two approved packs and the resolver must still bind neither: identity was never
            // requested, and inventing faces would copy people into a render the operator asked to be a location.
            // RequestedGroupIds being empty proves the resolver never even asked.
            Assert.Null(record.IdentityReferenceBindingsJson);
            Assert.Empty(production.RequestedGroupIds);
            Assert.Single(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_NativeStrategyBinding_DerivesNativeModeFromTheBindings()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "the shed",
                // RenderMode is deliberately left at its PromptOnly default. The binding is the authoritative
                // statement of intent, and a stale label must not cost the operator every reference they bound:
                // taking the prompt-only branch is exactly how a reference set gets silently dropped.
                ReferenceApplications =
                [
                    new ReferenceApplicationSelection
                    {
                        ElementKey = "Location",
                        SemanticRole = "location continuity",
                        AssetType = SceneAssetType.Location,
                        Strategy = ReferenceStrategyResolver.IdentityNativeMultiReference,
                        // A native binding is validated to carry an exact approved asset, so the test must supply
                        // one: the derivation under test is about the MODE, not about skipping that validation.
                        SceneAssetId = "asset-location",
                        SceneAssetImageId = "image-location",
                        SceneAssetVersion = 1,
                        SceneAssetSha256 = "LOCATIONSHA"
                    }
                ]
            });

            Assert.Equal(SceneImageRenderMode.NativeReference, record.RenderMode);
            Assert.Single(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_TextOnlyBindings_DoNotDeriveNativeMode()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "the shed",
                ReferenceApplications =
                [
                    new ReferenceApplicationSelection
                    {
                        ElementKey = "Location",
                        SemanticRole = "location continuity",
                        AssetType = SceneAssetType.Location,
                        Strategy = "TextOnly"
                    }
                ]
            });

            // Text-only bindings describe no reference image, so nothing is derived: the render stays prompt-only
            // and the operator's text carries the location as before.
            Assert.Equal(SceneImageRenderMode.PromptOnly, record.RenderMode);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_IdentityControlledWithANativeBinding_KeepsItsMode()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "two people",
                RenderMode = SceneImageRenderMode.IdentityControlled,
                IdentityPackId = "pack-1",
                ReferenceApplications =
                [
                    new ReferenceApplicationSelection
                    {
                        ElementKey = "Location",
                        SemanticRole = "location continuity",
                        AssetType = SceneAssetType.Location,
                        Strategy = ReferenceStrategyResolver.IdentityNativeMultiReference,
                        SceneAssetId = "asset-location",
                        SceneAssetImageId = "image-location",
                        SceneAssetVersion = 1,
                        SceneAssetSha256 = "LOCATIONSHA"
                    }
                ]
            });

            // Pinned deliberately: identity-controlled rendering is NOT overwritten by a native scene binding.
            // How a model carries identity is the render handler's own per-model decision (and may itself be
            // native references), so overriding the mode here would remove that decision rather than correct a
            // stale label. Only a PromptOnly label is treated as stale.
            Assert.Equal(SceneImageRenderMode.IdentityControlled, record.RenderMode);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    private sealed class StubNativeIdentityProductionService : ISceneImageProductionService
    {
        public const string BeckyPackId = "pack-becky";
        public const string DeanPackId = "pack-dean";
        public const string BeckyCharacterId = "char-becky";
        public const string DeanCharacterId = "char-dean";
        public const string BeckyFacePath = "identity/becky/front.png";
        public const string DeanFacePath = "identity/dean/front.png";
        public const string BeckyFaceSha256 = "BECKYSHA";
        public const string DeanFaceSha256 = "DEANSHA";

        public List<string> RequestedGroupIds { get; } = [];

        public IReadOnlyList<SceneImageIdentityReadiness> Readiness { get; private set; } = [];

        public static StubNativeIdentityProductionService WithBothCharacters() => new()
        {
            Readiness =
            [
                new SceneImageIdentityReadiness(BeckyCharacterId, "Becky", BeckyPackId, 9, "face-becky", BeckyFacePath, BeckyFaceSha256, SceneImageReferenceFaceView.Front),
                new SceneImageIdentityReadiness(DeanCharacterId, "Dean", DeanPackId, 9, "face-dean", DeanFacePath, DeanFaceSha256, SceneImageReferenceFaceView.Front)
            ]
        };

        public Task<IReadOnlyList<SceneImageIdentityReadiness>> ResolveIdentityReadinessAsync(
            string productionGroupId,
            IReadOnlyList<SceneImageIdentityReferenceSelection>? selections = null,
            CancellationToken cancellationToken = default)
        {
            RequestedGroupIds.Add(productionGroupId);
            return Task.FromResult(Readiness);
        }

        // Unreachable from a render enqueue; a call would be a real defect, so it throws rather than returning.
        public Task<IReadOnlyList<SceneImageIdentityReadiness>> ResolveCharacterIdentitySelectionsAsync(
            IReadOnlyList<SceneImageIdentityReferenceSelection> selections,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<CompiledMediaBrief> GetOrCreateStillBriefAsync(string productionGroupId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageProductionGroup> GetOrCreateGroupAsync(CreateSceneImageProductionGroupRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageProductionGroup> SkipIdentityAsync(string groupId, string reason, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageProductionGroup> ClearIdentitySkipAsync(string groupId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageProductionGroup> SavePromptDraftAsync(string groupId, SceneImagePromptSource source, string? userIntent, ScenePromptOverrides? overrides = null, SceneImageExplicitness explicitness = SceneImageExplicitness.Explicit, CameraHolderPartsMode cameraHolderParts = CameraHolderPartsMode.None, string? cameraHolderPartsText = null, string? finalPrompt = null, SceneImagePromptStyle? finalPromptStyle = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageProductionGroup?> GetCurrentGroupAsync(string momentEnrichmentId, string pov, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageProductionGroup?> GetGroupAsync(string groupId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneImageRecord>> ListAttemptsAsync(string groupId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<ApprovedSceneFrameDecision>> ListApprovalDecisionsAsync(string groupId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task SetDispositionAsync(string imageId, string groupId, SceneImageAttemptDisposition expectedDisposition, SceneImageAttemptDisposition nextDisposition, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ApprovedSceneFrameDecision> ApproveAsync(string groupId, string imageId, string sha256, string decidedBy, string? note, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<ApprovedSceneFrameDecision> RevokeApprovalAsync(string groupId, string decidedBy, string? note, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageAttemptRetentionPolicy?> GetRetentionPolicyAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneImageAttemptRetentionPolicy> SaveRetentionPolicyAsync(SceneImageAttemptRetentionPolicy policy, long? expectedVersion, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task PurgeRejectedBytesAsync(string imageId, string requestedBy, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset> PromoteApprovedFrameAsync(string groupId, string name, SceneAssetType type, string? associationMetadataJson, string? characterProfileId, string requestedBy, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private static RolePlaySession MakeSession() => new()
    {
        Id = "s1",
        Interactions = { new RolePlayInteraction { Id = "i1", ActorName = "Wife", Content = "She stepped closer." } }
    };

    private static SceneImagePromptRecord CreatePromptRecord(string outputPrompt = "a draft") => new()
    {
        SessionId = "s1",
        InteractionId = "i1",
        BeatAnalysisId = "analysis-1",
        BeatSnapshotJson = "{\"beatId\":\"beat-1\"}",
        Pov = "Omniscient",
        OutputPrompt = outputPrompt,
        Status = SceneImagePromptStatus.Complete
    };

    private static ScenePromptRequest CreatePromptRequest() => new()
    {
        SessionId = "s1",
        InteractionId = "i1",
        Settings = new SceneImageStudioSettings { Style = "anime" },
        BeatAnalysisId = "analysis-1",
        BeatSnapshotJson = "{\"beatId\":\"beat-1\"}",
        Pov = "Omniscient"
    };

    [Fact]
    public async Task EnqueuePromptAsync_CreatesPendingRecordAndEnqueuesJob()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var request = CreatePromptRequest();
            request.Settings.ImageSize = "1024x1024";
            var record = await service.EnqueuePromptAsync(request);

            Assert.Equal(SceneImagePromptStatus.Pending, record.Status);
            Assert.Equal("s1", record.SessionId);
            Assert.Equal("i1", record.InteractionId);

            var persisted = await repo.GetPromptAsync(record.Id);
            Assert.NotNull(persisted);
            Assert.Equal(SceneImagePromptStatus.Pending, persisted!.Status);
            var persistedBeat = JsonSerializer.Deserialize<SceneImageBeat>(
                persisted.BeatSnapshotJson,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.NotNull(persistedBeat);
            Assert.Equal("beat-1", persistedBeat!.BeatId);
            Assert.Equal(2, persistedBeat.Order);
            Assert.Equal("Kitchen confession", persistedBeat.Label);
            Assert.Equal("She steps closer in the kitchen.", persistedBeat.Description);
            Assert.Equal("Kitchen", persistedBeat.Location);
            Assert.Equal("Evening", persistedBeat.TimeOfDay);
            Assert.Equal("Wife", Assert.Single(persistedBeat.Characters).Name);
            Assert.Equal("blue dress", Assert.Single(persistedBeat.Characters).Clothing);

            Assert.Single(queue.Enqueued);
            Assert.Equal(BackgroundJobTypes.SceneImagePromptGeneration, queue.Enqueued[0].JobType);
            Assert.Contains(record.Id, queue.Enqueued[0].DedupeKey, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueuePromptAsync_MissingSession_FailsFast()
    {
        var (service, _, _, _, dbPath, root) = Build(null);
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueuePromptAsync(new ScenePromptRequest
            {
                SessionId = "missing",
                InteractionId = "i1",
                Settings = new SceneImageStudioSettings()
            }));
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueuePromptAsync_LegacyBeatSchema_RequiresRegeneration()
    {
        var legacyBeats = "[{\"beatId\":\"beat-1\",\"characters\":[{\"name\":\"Wife\"}]}]";
        var (service, _, _, _, dbPath, root) = Build(MakeSession(), legacyBeats);
        try
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueuePromptAsync(CreatePromptRequest()));
            Assert.Contains("older schema", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueuePromptAsync_CharacterOutsideBeat_FailsExplicitly()
    {
        var (service, _, _, _, dbPath, root) = Build(MakeSession());
        try
        {
            var request = CreatePromptRequest();
            request.Pov = "Dean";
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueuePromptAsync(request));
            Assert.Contains("not associated", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueuePromptAsync_CanonicalGroupAndStillBrief_CreatesExclusiveCanonicalLineage()
    {
        var (service, queue, repo, _, dbPath, root) = Build(MakeSession());
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "canonical-prompt", "moment-canonical-prompt");
            var brief = await CreateStillBriefAsync(dbPath, group);

            var record = await service.EnqueuePromptAsync(new ScenePromptRequest
            {
                SessionId = group.SessionId,
                InteractionId = group.InteractionId,
                ProductionGroupId = group.Id,
                CompiledMediaBriefId = brief.Id,
                Pov = group.Pov,
                Settings = new SceneImageStudioSettings { Style = "cinematic" }
            });

            Assert.Equal(group.Id, record.ProductionGroupId);
            Assert.Equal(brief.Id, record.CompiledMediaBriefId);
            Assert.Equal(string.Empty, record.BeatAnalysisId);
            Assert.Equal(string.Empty, record.BeatSnapshotJson);
            Assert.Equal(SceneImagePromptStatus.Pending, record.Status);
            Assert.Single(queue.Enqueued);
            var persisted = await repo.GetPromptAsync(record.Id);
            Assert.Equal(brief.Id, persisted!.CompiledMediaBriefId);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueuePromptAsync_CanonicalBriefFromDifferentGroup_FailsBeforeWriteOrQueue()
    {
        var (service, queue, repo, _, dbPath, root) = Build(MakeSession());
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "canonical-mismatch", "moment-canonical-mismatch");
            var otherGroup = new SceneImageProductionGroup
            {
                Id = "other-group", SessionId = group.SessionId, InteractionId = group.InteractionId,
                CatalogueId = group.CatalogueId, BeatId = "other-beat", BeatProductionPlanId = group.BeatProductionPlanId,
                BeatProductionPlanVersion = group.BeatProductionPlanVersion, MomentSetId = group.MomentSetId,
                MomentSetVersion = group.MomentSetVersion, MomentId = group.MomentId,
                MomentEnrichmentId = group.MomentEnrichmentId, MomentEnrichmentRevision = group.MomentEnrichmentRevision,
                Pov = group.Pov, CreatedUtc = DateTime.UtcNow, UpdatedUtc = DateTime.UtcNow
            };
            var brief = await CreateStillBriefAsync(dbPath, otherGroup);

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueuePromptAsync(new ScenePromptRequest
            {
                SessionId = group.SessionId, InteractionId = group.InteractionId,
                ProductionGroupId = group.Id, CompiledMediaBriefId = brief.Id, Pov = group.Pov
            }));

            Assert.Contains("does not exactly match", error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(queue.Enqueued);
            Assert.Null(await repo.GetLatestCompletedProductionPromptAsync(
                group.SessionId, group.InteractionId, group.Id, brief.Id));
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_CreatesPendingRecordAndEnqueuesJob()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            // Seed a prompt record first (render references it).
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft"
            });

            Assert.Equal(SceneImageStatus.Pending, record.Status);
            Assert.Equal(prompt.Id, record.PromptRecordId);
            Assert.Equal("a draft", record.PromptSnapshot);

            Assert.Single(queue.Enqueued);
            Assert.Equal(BackgroundJobTypes.SceneImageRendering, queue.Enqueued[0].JobType);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_ProductionGroup_StampsCompositionLineageAndPreservesLegacyPath()
    {
        var (service, _, repo, _, dbPath, root) = Build(MakeSession());
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "production-1", "moment-1");
            var brief = await CreateStillBriefAsync(dbPath, group);
            var prompt = CreateCanonicalPromptRecord(group, brief);
            await repo.UpsertPromptAsync(prompt);

            var production = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, Prompt = "composition",
                ProductionGroupId = group.Id, CompiledMediaBriefId = brief.Id, Pov = group.Pov
            });
            var legacy = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, Prompt = "legacy"
            });

            Assert.Equal(group.Id, production.ProductionGroupId);
            Assert.Equal(brief.Id, production.CompiledMediaBriefId);
            Assert.Equal(SceneImageProductionStage.Composition, production.ProductionStage);
            Assert.Equal(SceneImageAttemptDisposition.Active, production.Disposition);
            Assert.Equal(group.BeatId, production.BeatId);
            Assert.Equal(group.CatalogueId, production.CatalogueId);
            Assert.Equal(group.BeatProductionPlanId, production.BeatProductionPlanId);
            Assert.Equal(group.BeatProductionPlanVersion, production.BeatProductionPlanVersion);
            Assert.Equal(group.MomentSetId, production.MomentSetId);
            Assert.Equal(group.MomentSetVersion, production.MomentSetVersion);
            Assert.Equal(group.MomentId, production.MomentId);
            Assert.Equal(group.MomentEnrichmentId, production.MomentEnrichmentId);
            Assert.Equal(group.MomentEnrichmentRevision, production.MomentEnrichmentRevision);
            Assert.Equal("[{\"referenceId\":\"identity-1\",\"role\":\"CharacterIdentity\",\"required\":true}]", production.TypedReferenceSnapshotJson);
            Assert.Null(legacy.ProductionGroupId);
            Assert.Null(legacy.ProductionStage);
            Assert.Null(legacy.Disposition);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_ProductionGroup_RejectsStaleEnrichment()
    {
        var (service, _, repo, _, dbPath, root) = Build(MakeSession());
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "stale", "moment-stale");
            var brief = await CreateStillBriefAsync(dbPath, group);
            var prompt = CreateCanonicalPromptRecord(group, brief);
            await repo.UpsertPromptAsync(prompt);
            _ = await CreateCompletedEnrichmentAsync(dbPath, "replacement", "moment-stale");
            var request = new SceneRenderRequest
            {
                SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, Prompt = "composition",
                ProductionGroupId = group.Id, CompiledMediaBriefId = brief.Id, Pov = group.Pov
            };

            var stale = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(request));
            Assert.Contains("current completed", stale.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_ProductionGroup_AllowsIdentityControlledComposition()
    {
        var (service, _, repo, _, dbPath, root) = Build(MakeSession());
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "identity", "moment-identity");
            var brief = await CreateStillBriefAsync(dbPath, group);
            var prompt = CreateCanonicalPromptRecord(group, brief);
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, Prompt = "composition",
                ProductionGroupId = group.Id, CompiledMediaBriefId = brief.Id, Pov = group.Pov,
                RenderMode = SceneImageRenderMode.IdentityControlled,
                IdentityPackId = "identity-pack",
                IdentityPacks = [new IdentityPackSelection { PackId = "identity-pack", CharacterLabel = "Wife — v1" }]
            });

            Assert.Equal(SceneImageRenderMode.IdentityControlled, record.RenderMode);
            Assert.Equal(group.Id, record.ProductionGroupId);
            Assert.Equal(SceneImageProductionStage.Composition, record.ProductionStage);
            Assert.Equal("identity-pack", record.IdentityPackId);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_ProductionRegeneration_AllowsSiblingAndRejectsCrossGroupParent()
    {
        var (service, _, repo, _, dbPath, root) = Build(MakeSession());
        try
        {
            var group = await CreateProductionGroupAsync(dbPath, "branch", "moment-branch");
            var brief = await CreateStillBriefAsync(dbPath, group);
            var prompt = CreateCanonicalPromptRecord(group, brief);
            await repo.UpsertPromptAsync(prompt);
            var parent = new SceneImageRecord
            {
                SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, PromptSnapshot = "parent",
                Status = SceneImageStatus.Complete, ProductionGroupId = group.Id,
                ProductionStage = SceneImageProductionStage.Composition, Disposition = SceneImageAttemptDisposition.Active
            };
            await repo.InsertImageAsync(parent);
            var request = new SceneRenderRequest
            {
                SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, Prompt = "sibling",
                ProductionGroupId = group.Id, CompiledMediaBriefId = brief.Id, Pov = group.Pov, RegenerateOfId = parent.Id
            };

            var sibling = await service.EnqueueRenderAsync(request);
            Assert.Equal(parent.Id, sibling.RegenerateOfId);
            Assert.Equal(group.Id, sibling.ProductionGroupId);

            parent.Id = Guid.NewGuid().ToString();
            parent.ProductionGroupId = "other-group";
            await repo.InsertImageAsync(parent);
            request.RegenerateOfId = parent.Id;
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(request));
            Assert.Contains("same production group", error.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_IdentityMode_MissingPackId_FailsFast()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft",
                RenderMode = SceneImageRenderMode.IdentityControlled
            }));
            Assert.Contains("identity pack", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_IdentityMode_PersistsRenderModeAndPackId()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft",
                RenderMode = SceneImageRenderMode.IdentityControlled,
                IdentityPackId = "pack-1"
            });

            Assert.Equal(SceneImageStatus.Pending, record.Status);
            Assert.Equal(SceneImageRenderMode.IdentityControlled, record.RenderMode);
            Assert.Equal("pack-1", record.IdentityPackId);
            Assert.Single(queue.Enqueued);
            Assert.Equal(BackgroundJobTypes.SceneImageRendering, queue.Enqueued[0].JobType);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_IdentityMode_MultiPack_PersistsFullSelectionAndFirstPackId()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "two people",
                RenderMode = SceneImageRenderMode.IdentityControlled,
                IdentityPackId = "pack-1",
                IdentityPacks =
                [
                    new IdentityPackSelection
                    {
                        PackId = "pack-1", CharacterLabel = "Dean — v1", Strength = 0.8,
                        Region = new SceneImageEditTargetRegion { X = 0, Y = 0, Width = 0.5, Height = 1 }
                    },
                    new IdentityPackSelection
                    {
                        PackId = "pack-2", CharacterLabel = "Becky — v1",
                        Region = new SceneImageEditTargetRegion { X = 0.5, Y = 0, Width = 0.5, Height = 1 }
                    }
                ]
            });

            Assert.Equal(SceneImageRenderMode.IdentityControlled, record.RenderMode);
            Assert.Equal("pack-1", record.IdentityPackId);
            Assert.NotNull(record.IdentityPacksJson);
            var persisted = JsonSerializer.Deserialize<List<IdentityPackSelection>>(
                record.IdentityPacksJson, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Assert.NotNull(persisted);
            Assert.Equal(2, persisted!.Count);
            Assert.Equal("pack-1", persisted[0].PackId);
            Assert.Equal(0.8, persisted[0].Strength);
            Assert.Equal("pack-2", persisted[1].PackId);
            Assert.Null(persisted[1].Strength);
            Assert.Single(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_IdentityMode_MultiPackWithoutRegions_FailsBeforeEnqueue()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "two people",
                RenderMode = SceneImageRenderMode.IdentityControlled,
                IdentityPacks =
                [
                    new IdentityPackSelection { PackId = "pack-1", CharacterLabel = "Dean" },
                    new IdentityPackSelection { PackId = "pack-2", CharacterLabel = "Becky" }
                ]
            }));

            Assert.Contains("region", error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_IdentityMode_OverlappingRegions_FailsBeforeEnqueue()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "two people",
                RenderMode = SceneImageRenderMode.IdentityControlled,
                IdentityPacks =
                [
                    new IdentityPackSelection
                    {
                        PackId = "pack-1", CharacterLabel = "Dean",
                        Region = new SceneImageEditTargetRegion { X = 0, Y = 0, Width = 0.6, Height = 1 }
                    },
                    new IdentityPackSelection
                    {
                        PackId = "pack-2", CharacterLabel = "Becky",
                        Region = new SceneImageEditTargetRegion { X = 0.5, Y = 0, Width = 0.5, Height = 1 }
                    }
                ]
            }));

            Assert.Contains("overlap", error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(queue.Enqueued);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueEditAsync_CreatesPendingEditRecordAndQueuesTheSharedEditRun()
    {
        var session = MakeSession();
        var mediaEdits = new RecordingMediaEditCompilationService();
        var (service, queue, repo, _, dbPath, root) = Build(session, mediaEdits: mediaEdits);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);
            var source = new SceneImageRecord
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                PromptSnapshot = "original prompt",
                Status = SceneImageStatus.Complete,
                FileRelativePath = "s1/source.png"
            };
            await repo.InsertImageAsync(source);
            var (editSession, attempt, revision) = await CreateReadyEditAsync(dbPath, source, "Change only the hand position.");

            var record = await service.EnqueueEditAsync(new SceneImageEditRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                SourceImageId = source.Id,
                EditSessionId = editSession.Id,
                CompilationAttemptId = attempt.Id,
                PromptRevisionId = revision.Id,
                SourceImageSha256 = editSession.SourceImageSha256,
                PromptSha256 = revision.PromptSha256,
                EditorModelId = EditorModelId
            });

            Assert.Equal(SceneImageStatus.Pending, record.Status);
            Assert.Equal(SceneImageOperation.Edit, record.Operation);
            Assert.Equal(source.Id, record.SourceImageId);
            Assert.Equal("Change only the hand position.", record.PromptSnapshot);
            Assert.Equal(editSession.Id, record.EditSessionId);
            Assert.Equal(attempt.Id, record.EditCompilationAttemptId);
            Assert.Equal(revision.Id, record.EditPromptRevisionId);
            Assert.Equal(attempt.RawIntent, record.EditIntentSnapshot);
            Assert.Contains(attempt.CompilerSchemaVersion, record.EditCompilerProvenanceJson, StringComparison.Ordinal);

            // The run goes through the ONE shared editing pipeline: a scene-specific edit job is never
            // produced, and the chosen editor model is carried on the run rather than resolved later.
            Assert.Empty(queue.Enqueued);
            var run = Assert.Single(mediaEdits.Runs);
            Assert.Equal(MediaEditSubjectKind.SceneImage, run.SubjectKind);
            Assert.Equal(record.Id, run.ImageId);
            Assert.Equal(EditorModelId, run.EditorModelId);
            Assert.Equal("s1", run.ScopeId);
            Assert.Equal(1, run.MaxAttempts);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    /// <summary>
    /// The edit form's bindings were intersected with the model selected WHEN THEY WERE BOUND, so a model chosen
    /// afterwards can leave a binding this run cannot carry. Measured 2026-10-13: a pass on an image rendered with a
    /// Location reference died inside the job with "Reference strategy 'NativeMultiReference' for 'Location' is
    /// unavailable: Model '…' does not declare support for 'NativeMultiReference' in Model Manager" — after the row
    /// existed, with nothing on the surface naming the binding to clear. It is refused HERE instead, naming the model
    /// and the element, and nothing is dropped to let the run proceed.
    /// </summary>
    [Fact]
    public async Task EnqueueEditAsync_WithAReferenceTheEditorModelCannotCarry_RefusesBeforeAnyRowOrJobExists()
    {
        var session = MakeSession();
        var mediaEdits = new RecordingMediaEditCompilationService();
        var strategies = new IdentityStrategyDecisionTests.MapReferenceStrategies
        {
            Statuses = { [ReferenceStrategyCatalogue.NativeMultiReference] = ReferenceStrategyResolutionStatus.Unqualified }
        };
        var (service, _, repo, _, dbPath, root) = Build(session, mediaEdits: mediaEdits, referenceStrategies: strategies);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);
            var source = new SceneImageRecord
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                PromptSnapshot = "original prompt",
                Status = SceneImageStatus.Complete,
                FileRelativePath = "s1/source.png"
            };
            await repo.InsertImageAsync(source);
            var (editSession, attempt, revision) = await CreateReadyEditAsync(dbPath, source, "Change only the hand position.");

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueEditAsync(new SceneImageEditRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                SourceImageId = source.Id,
                EditSessionId = editSession.Id,
                CompilationAttemptId = attempt.Id,
                PromptRevisionId = revision.Id,
                SourceImageSha256 = editSession.SourceImageSha256,
                PromptSha256 = revision.PromptSha256,
                EditorModelId = EditorModelId,
                ReferenceApplications =
                [
                    new ReferenceApplicationSelection
                    {
                        ElementKey = "Location",
                        SemanticRole = "location continuity",
                        AssetType = SceneAssetType.Location,
                        Strategy = ReferenceStrategyCatalogue.NativeMultiReference,
                        SceneAssetId = "asset-location",
                        SceneAssetImageId = "image-location",
                        SceneAssetVersion = 1,
                        SceneAssetSha256 = "LOCATIONSHA"
                    }
                ]
            }));

            Assert.Contains("'Location'", error.Message, StringComparison.Ordinal);
            Assert.Contains("qwen-test", error.Message, StringComparison.Ordinal);
            // Nothing was queued, and the refusal happened before the row: the interaction still holds only its source.
            Assert.Empty(mediaEdits.Runs);
            Assert.Single(await repo.ListImagesByInteractionAsync("s1", "i1"));
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueEditAsync_ProductionAttempt_RetainsLineageWithoutEnteringFinishWorkflowAndRejectsPurgedSource()    {
        var (service, _, repo, _, dbPath, root) = Build(MakeSession());
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);
            var source = new SceneImageRecord
            {
                SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, PromptSnapshot = "source",
                Status = SceneImageStatus.Complete, FileRelativePath = "s1/source.png",
                ProductionGroupId = "group-1", ProductionStage = SceneImageProductionStage.Composition,
                Disposition = SceneImageAttemptDisposition.Shortlisted, CatalogueId = "catalogue-1", BeatId = "beat-1",
                BeatProductionPlanId = "plan-1", BeatProductionPlanVersion = 3,
                MomentSetId = "set-1", MomentSetVersion = 4, MomentId = "moment-1",
                MomentEnrichmentId = "enrichment-1", MomentEnrichmentRevision = 2,
                TypedReferenceSnapshotJson = "[{\"role\":\"CharacterIdentity\"}]"
            };
            await repo.InsertImageAsync(source);
            var (editSession, attempt, revision) = await CreateReadyEditAsync(dbPath, source, "finish only");
            var request = new SceneImageEditRequest
            {
                SessionId = "s1", InteractionId = "i1", SourceImageId = source.Id, EditSessionId = editSession.Id,
                CompilationAttemptId = attempt.Id, PromptRevisionId = revision.Id,
                SourceImageSha256 = editSession.SourceImageSha256, PromptSha256 = revision.PromptSha256,
                EditorModelId = EditorModelId
            };

            var edit = await service.EnqueueEditAsync(request);
            Assert.Equal(source.Id, edit.SourceImageId);
            Assert.Null(edit.ProductionStage);
            Assert.Null(edit.Disposition);
            Assert.Equal(source.ProductionGroupId, edit.ProductionGroupId);
            Assert.Equal(source.CatalogueId, edit.CatalogueId);
            Assert.Equal(source.BeatProductionPlanVersion, edit.BeatProductionPlanVersion);
            Assert.Equal(source.MomentEnrichmentId, edit.MomentEnrichmentId);
            Assert.Equal(source.MomentEnrichmentRevision, edit.MomentEnrichmentRevision);
            Assert.Equal(source.TypedReferenceSnapshotJson, edit.TypedReferenceSnapshotJson);

            source.Id = Guid.NewGuid().ToString();
            source.BytesPurgedUtc = DateTime.UtcNow;
            await repo.InsertImageAsync(source);
            request.SourceImageId = source.Id;
            var purged = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueEditAsync(request));
            Assert.Contains("purged", purged.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueEditAsync_IncompleteSource_FailsFast()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);
            var source = new SceneImageRecord
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                PromptSnapshot = "original prompt",
                Status = SceneImageStatus.Pending
            };
            await repo.InsertImageAsync(source);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueEditAsync(new SceneImageEditRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                SourceImageId = source.Id,
                EditSessionId = "edit-session",
                CompilationAttemptId = "attempt",
                PromptRevisionId = "revision",
                SourceImageSha256 = new string('A', 64),
                PromptSha256 = new string('B', 64),
                EditorModelId = EditorModelId
            }));

            Assert.Contains("completed", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueEditAsync_WrongPromptChecksum_CreatesNoEditOrJob()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);
            var source = new SceneImageRecord
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                PromptSnapshot = "original prompt",
                Status = SceneImageStatus.Complete,
                FileRelativePath = "s1/source.png"
            };
            await repo.InsertImageAsync(source);
            var (editSession, attempt, revision) = await CreateReadyEditAsync(dbPath, source, "Change only the lighting.");

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueEditAsync(new SceneImageEditRequest
            {
                SessionId = source.SessionId,
                InteractionId = source.InteractionId,
                SourceImageId = source.Id,
                EditSessionId = editSession.Id,
                CompilationAttemptId = attempt.Id,
                PromptRevisionId = revision.Id,
                SourceImageSha256 = editSession.SourceImageSha256,
                PromptSha256 = new string('F', 64),
                EditorModelId = EditorModelId
            }));

            Assert.Contains("checksum", exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(queue.Enqueued);
            Assert.Single(await repo.ListImagesByInteractionAsync(source.SessionId, source.InteractionId));
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueEditAsync_MissingCompiledRevision_FailsFast()
    {
        var (service, _, _, _, dbPath, root) = Build(MakeSession());
        try
        {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueEditAsync(new SceneImageEditRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                SourceImageId = "source"
            }));

            Assert.Contains("compiled edit", exception.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    private static async Task<(SceneImageEditSession Session, SceneImageEditCompilationAttempt Attempt, SceneImageEditPromptRevision Revision)> CreateReadyEditAsync(
        string dbPath,
        SceneImageRecord source,
        string prompt)
    {
        var repository = new SceneImageEditRepository(Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" }));
        var session = new SceneImageEditSession
        {
            SourceImageId = source.Id,
            SourceImageSha256 = new string('A', 64),
            SessionId = source.SessionId,
            InteractionId = source.InteractionId,
            Status = SceneImageEditSessionStatus.Active
        };
        await repository.CreateSessionAsync(session);
        var attempt = new SceneImageEditCompilationAttempt
        {
            EditSessionId = session.Id,
            RawIntent = "change only the hand position",
            SourceImageSha256 = session.SourceImageSha256,
            Status = SceneImageEditCompilationAttemptStatus.Pending,
            ResolvedModelSnapshotJson = "{\"modelIdentifier\":\"qwen-vl\"}",
            CompilerSchemaVersion = "scene-image-edit-compiler-v1",
            SystemPromptVersion = QwenSceneImageEditPromptCompiler.SystemPromptVersion
        };
        await repository.CreateAttemptAsync(attempt);
        attempt.Status = SceneImageEditCompilationAttemptStatus.Compiling;
        await repository.UpdateAttemptAsync(attempt);
        attempt.Status = SceneImageEditCompilationAttemptStatus.Ready;
        await repository.UpdateAttemptAsync(attempt);
        var revision = new SceneImageEditPromptRevision
        {
            CompilationAttemptId = attempt.Id,
            Prompt = prompt,
            RevisionKind = SceneImageEditPromptRevisionKind.CompilerOutput,
            PromptSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(prompt)))
        };
        await repository.CreateRevisionAsync(revision);
        return (session, attempt, revision);
    }

    private static async Task<SceneImageProductionGroup> CreateProductionGroupAsync(
        string dbPath,
        string suffix,
        string momentId)
    {
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var enrichment = await CreateCompletedEnrichmentAsync(dbPath, suffix, momentId);
        var group = new SceneImageProductionGroup
        {
            Id = $"group-{suffix}", SessionId = "s1", InteractionId = "i1",
            CatalogueId = enrichment.CatalogueId, BeatId = enrichment.BeatId,
            BeatProductionPlanId = enrichment.BeatProductionPlanId,
            BeatProductionPlanVersion = enrichment.BeatProductionPlanVersion,
            MomentSetId = enrichment.MomentSetId, MomentSetVersion = enrichment.MomentSetVersion,
            MomentId = enrichment.MomentId, MomentEnrichmentId = enrichment.Id,
            MomentEnrichmentRevision = enrichment.Revision, Pov = "Director",
            Status = SceneImageProductionGroupStatus.Draft, IdentityPolicy = SceneImageIdentityPolicy.Required,
            CreatedUtc = DateTime.UtcNow, UpdatedUtc = DateTime.UtcNow
        };
        await new SceneImageProductionGroupRepository(options).CreateAsync(group);
        return group;
    }

    private static SceneImagePromptRecord CreateCanonicalPromptRecord(
        SceneImageProductionGroup group,
        CompiledMediaBrief brief) => new()
    {
        SessionId = group.SessionId,
        InteractionId = group.InteractionId,
        BeatAnalysisId = string.Empty,
        BeatSnapshotJson = string.Empty,
        ProductionGroupId = group.Id,
        CompiledMediaBriefId = brief.Id,
        Pov = group.Pov,
        OutputPrompt = "canonical draft",
        Status = SceneImagePromptStatus.Complete
    };

    private static async Task<CompiledMediaBrief> CreateStillBriefAsync(
        string dbPath,
        SceneImageProductionGroup group)
    {
        var now = DateTime.UtcNow;
        var brief = new CompiledMediaBrief(
            $"brief-{Guid.NewGuid():N}", MediaProductionKind.StillImage,
            "still-profile", "1", "canonical", "deterministic", "1", "canonical-request-v1",
            new CompiledMediaLineage(
                group.CatalogueId, group.BeatId, group.BeatProductionPlanId, group.BeatProductionPlanVersion,
                group.MomentSetId, group.MomentSetVersion, group.MomentId,
                group.MomentEnrichmentId, group.MomentEnrichmentRevision),
            [group.BeatProductionPlanId, group.MomentSetId, group.MomentId, group.MomentEnrichmentId],
            "{\"typedReferences\":[{\"referenceId\":\"identity-1\",\"role\":\"CharacterIdentity\",\"required\":true}]}",
            "{}", "{\"entries\":[]}", MediaCompilerStatus.Complete, null, null, now, now);
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        await new CompiledMediaBriefRepository(options).CreateAsync(brief);
        return brief;
    }

    private static async Task<SceneMomentEnrichment> CreateCompletedEnrichmentAsync(
        string dbPath,
        string suffix,
        string momentId)
    {
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var repository = new SceneMomentEnrichmentRepository(options);
        var now = DateTime.UtcNow;
        var enrichment = new SceneMomentEnrichment
        {
            Id = $"enrichment-{suffix}", CatalogueId = "catalogue-1", BeatId = "beat-1",
            BeatProductionPlanId = "plan-1", BeatProductionPlanVersion = 3,
            MomentSetId = $"set-{momentId}", MomentSetVersion = 4, MomentId = momentId,
            SchemaVersion = 1, PromptContractVersion = "moment-enrichment-v1",
            MomentSnapshotJson = "{}", TurnEvidenceSnapshotJson = "{}", ExecutionSettingsJson = "{}",
            CreatedUtc = now, UpdatedUtc = now
        };
        var attempt = new SceneBeatAnalysisAttempt
        {
            Id = $"attempt-{suffix}", OwnerRecordId = enrichment.Id, AttemptNumber = 1, JobId = $"job-{suffix}",
            SystemPrompt = "system", UserPrompt = "user", ValidationDetailsJson = "{}", InputCharacters = 1,
            CreatedUtc = now, UpdatedUtc = now
        };
        enrichment.CurrentAttemptId = attempt.Id;
        await repository.CreateRevisionAsync(enrichment, attempt);
        Assert.True(await repository.TryStartAttemptAsync(enrichment.Id, attempt.Id, "model", "provider", DateTime.UtcNow));
        Assert.True(await repository.TryCompleteAttemptAsync(enrichment.Id, attempt, new SceneMomentEnrichmentData("{}", "[]", "{}"), DateTime.UtcNow));
        return (await repository.GetAsync(enrichment.Id))!;
    }

    [Fact]
    public async Task EnqueueRenderAsync_SnapshotsSettingsAndStyle()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var record = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft",
                SettingsJson = "{\"Style\":\"cartoon\",\"ImageSize\":\"768x768\"}"
            });

            Assert.Equal("cartoon", record.Style);
            Assert.Equal("768x768", record.ImageSize);
            Assert.Contains("cartoon", record.SettingsJson, StringComparison.Ordinal);
            Assert.Contains("768x768", record.SettingsJson, StringComparison.Ordinal);

            var persisted = await repo.GetImageAsync(record.Id);
            Assert.NotNull(persisted);
            Assert.Equal("cartoon", persisted!.Style);
            Assert.Contains("cartoon", persisted.SettingsJson, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_EmptyPrompt_FailsFast()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord("draft");
            await repo.UpsertPromptAsync(prompt);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "   "
            }));
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task DeleteImageAsync_RemovesRowAndFile()
    {
        var session = MakeSession();
        var (service, _, repo, storage, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord("draft");
            await repo.UpsertPromptAsync(prompt);

            var image = new SceneImageRecord { SessionId = "s1", InteractionId = "i1", PromptRecordId = prompt.Id, PromptSnapshot = "draft" };
            await repo.InsertImageAsync(image);

            // Save a real file under the session dir.
            await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
            image.FileRelativePath = await storage.SaveAsync("s1", $"{image.Id}.png", stream);
            image.Status = SceneImageStatus.Complete;
            await repo.InsertImageAsync(image);
            Assert.True(File.Exists(Path.Combine(root, image.FileRelativePath)));

            await service.DeleteImageAsync("s1", image.Id);

            Assert.Null(await repo.GetImageAsync(image.Id));
            Assert.False(File.Exists(Path.Combine(root, image.FileRelativePath)));
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueuePromptAsync_RefineInstruction_PersistedOnRecord()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var request = CreatePromptRequest();
            request.RefineInstruction = "  more atmospheric  ";
            var record = await service.EnqueuePromptAsync(request);

            var persisted = await repo.GetPromptAsync(record.Id);
            Assert.NotNull(persisted);
            Assert.Equal("more atmospheric", persisted!.RefineInstruction);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueuePromptAsync_BlankRefineInstruction_StaysNull()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var request = CreatePromptRequest();
            request.RefineInstruction = "   ";
            var record = await service.EnqueuePromptAsync(request);

            var persisted = await repo.GetPromptAsync(record.Id);
            Assert.NotNull(persisted);
            Assert.Null(persisted!.RefineInstruction);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task EnqueueRenderAsync_RegenerateSetsRegenerateOfId()
    {
        var session = MakeSession();
        var (service, queue, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord();
            await repo.UpsertPromptAsync(prompt);

            var parent = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft"
            });

            var regenerated = await service.EnqueueRenderAsync(new SceneRenderRequest
            {
                SessionId = "s1",
                InteractionId = "i1",
                PromptRecordId = prompt.Id,
                Prompt = "a draft - v2",
                RegenerateOfId = parent.Id
            });

            Assert.NotEqual(parent.Id, regenerated.Id);
            Assert.Equal(parent.Id, regenerated.RegenerateOfId);
            Assert.Equal(2, queue.Enqueued.Count);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    [Fact]
    public async Task UpdatePromptOutputAsync_PersistsEditedText()
    {
        var session = MakeSession();
        var (service, _, repo, _, dbPath, root) = Build(session);
        try
        {
            var prompt = CreatePromptRecord("original");
            await repo.UpsertPromptAsync(prompt);

            await service.UpdatePromptOutputAsync("s1", prompt.Id, "edited version");

            var persisted = await repo.GetPromptAsync(prompt.Id);
            Assert.NotNull(persisted);
            Assert.Equal("edited version", persisted!.OutputPrompt);
        }
        finally
        {
            Cleanup(dbPath, root);
        }
    }

    private static void Cleanup(string dbPath, string root)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try { if (File.Exists(dbPath + suffix)) File.Delete(dbPath + suffix); } catch { /* best effort */ }
        }
        try { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); } catch { /* best effort */ }
    }
}
