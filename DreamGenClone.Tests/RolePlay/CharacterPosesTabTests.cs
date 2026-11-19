using DreamGenClone.Application.Processing;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Infrastructure.Storage;
using DreamGenClone.Web.Application.BackgroundJobs;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;
using DreamGenClone.Web.Application.RolePlay.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The character Poses tab's own persistence (B-197): the per-character pose container is created once and always
/// the same one, and a Playground import makes COPIES — new rows and new files, carrying the source's prompt, name
/// and tags — that survive the source container's deletion, with a re-import adding only what is new.
/// </summary>
public sealed class CharacterPosesTabTests
{
    [Fact]
    public async Task EnsureContainer_CreatesOnce_AndReturnsTheSameContainer()
    {
        var (service, tagService, repo, _, dbPath, _) = Build();
        try
        {
            var first = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");
            var again = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");

            Assert.Equal(SceneAssetType.CharacterPoses, first.Type);
            Assert.Equal("character-1", first.CharacterProfileId);
            Assert.Contains("Becky", first.Name, StringComparison.Ordinal);
            Assert.Equal(first.Id, again.Id);
            Assert.Single(await repo.ListAsync(), asset => asset.Type == SceneAssetType.CharacterPoses);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task EnsureContainer_OnePerCharacter_TwoCharactersGetTwoContainers()
    {
        var (service, tagService, repo, _, dbPath, _) = Build();
        try
        {
            var becky = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");
            var dean = await service.EnsureCharacterPosesContainerAsync("character-2", "Dean");

            Assert.NotEqual(becky.Id, dean.Id);
            Assert.Equal(2, (await repo.ListAsync()).Count(asset => asset.Type == SceneAssetType.CharacterPoses));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Import_CopiesCompleteImages_WithTheirTags_AndIndependence()
    {
        var (service, tagService, repo, storage, dbPath, _) = Build();
        try
        {
            var playground = await service.CreateAssetAsync("Playground run", SceneAssetType.Playground);
            var poses = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");

            // Two COMPLETE source images (bytes on disk through the real storage), one NOT complete.
            var sourceA = await SeedCompleteImageAsync(service, tagService, playground.Id, "pose A", ["stance:kneeling", "character:becky"]);
            var sourceB = await SeedCompleteImageAsync(service, tagService, playground.Id, "pose B", ["stance:standing"]);
            await repo.UpsertImageAsync(new SceneAssetImage
            {
                Id = "src-pending",
                AssetId = playground.Id,
                Kind = SceneAssetKind.PromptGenerated,
                Status = SceneAssetStatus.Pending,
                Prompt = "still rendering"
            });

            var report = await service.ImportPlaygroundImagesAsync(playground.Id, poses.Id);

            Assert.Equal(2, report.Imported);
            Assert.Equal(0, report.AlreadyImported);
            Assert.Equal(1, report.NotComplete);

            var copies = (await repo.ListImagesAsync(poses.Id)).ToList();
            Assert.Equal(2, copies.Count);
            Assert.All(copies, copy =>
            {
                Assert.Equal(SceneAssetKind.Imported, copy.Kind);
                Assert.Equal(SceneAssetStatus.Complete, copy.Status);
                Assert.NotEqual(sourceA.Id, copy.Id);
                Assert.NotEqual(sourceB.Id, copy.Id);
            });

            // The tags travel with the copy, so what was searchable stays searchable in its new home.
            var copyOfA = copies.Single(copy => copy.ImportedFromImageId == sourceA.Id);
            Assert.Contains("stance:kneeling", ImageTagCatalog.Parse(copyOfA.TagsJson));
            Assert.Equal("pose A", copyOfA.DisplayName);

            // Independence: the SOURCE container is deleted — rows AND files — and the copies are untouched.
            await service.DeleteImageAsync(sourceA.Id);
            await service.DeleteImageAsync(sourceB.Id);
            await service.DeleteAssetAsync(playground.Id);

            var survivors = (await repo.ListImagesAsync(poses.Id)).ToList();
            Assert.Equal(2, survivors.Count);
            foreach (var copy in survivors)
            {
                await using var stream = await storage.OpenReadAsync(copy.FileRelativePath);
                Assert.True(stream.CanRead);
            }
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Import_IsIdempotent_ReimportAddsOnlyWhatIsNew()
    {
        var (service, tagService, repo, _, dbPath, _) = Build();
        try
        {
            var playground = await service.CreateAssetAsync("Playground run", SceneAssetType.Playground);
            var poses = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");
            var sourceA = await SeedCompleteImageAsync(service, tagService, playground.Id, "pose A", ["stance:kneeling"]);

            var first = await service.ImportPlaygroundImagesAsync(playground.Id, poses.Id);
            Assert.Equal(1, first.Imported);

            // A NEW image lands in the container afterwards; the re-import adds only that one.
            var sourceB = await SeedCompleteImageAsync(service, tagService, playground.Id, "pose B", ["stance:standing"]);
            var second = await service.ImportPlaygroundImagesAsync(playground.Id, poses.Id);

            Assert.Equal(1, second.Imported);
            Assert.Equal(1, second.AlreadyImported);
            Assert.Equal(2, (await repo.ListImagesAsync(poses.Id)).Count);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Import_FromANonPlaygroundContainer_IsRefused()
    {
        var (service, _, _, _, dbPath, _) = Build();
        try
        {
            var location = await service.CreateFromPromptAsync(
                "Forest", "a misty forest", SceneAssetType.Location, "model-42", "1024x1024");
            var poses = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.ImportPlaygroundImagesAsync(location.Id, poses.Id));

            Assert.Contains("not a Playground container", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Import_CarriesTheGenerationRecipe_SoLoadThisPromptRestoresIt()
    {
        var (service, tagService, repo, _, dbPath, _) = Build();
        try
        {
            var playground = await service.CreateAssetAsync("Playground run", SceneAssetType.Playground);
            var poses = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");
            var source = await SeedCompleteImageAsync(service, tagService, playground.Id, "pose A", ["stance:kneeling"]);

            // The completed render's own recipe — the shape the generation handler writes onto the row when the bytes
            // arrive, and the ONLY place ImageGenerationDraft reads a load from.
            var bindings = JsonSerializer.Serialize(
                new[]
                {
                    new ReferenceApplicationSelection
                    {
                        ElementKey = "Pose",
                        SemanticRole = "pose",
                        AssetType = SceneAssetType.CharacterPose,
                        Strategy = "ControlNet",
                        SceneAssetId = "pose-asset-1",
                        SceneAssetImageId = "pose-image-1",
                        PosePresetId = "preset-1"
                    }
                },
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var recipe = JsonSerializer.Serialize(
                new
                {
                    semanticDescription = "a pose render",
                    compiledPrompt = "compiled: a pose render",
                    userInput = "a pose render",
                    requestedModelId = "model-42",
                    imageSize = "1024x1024",
                    posePresetId = "preset-1",
                    poseSkeletonRelativePath = "poses/kneeling.json",
                    identityPackId = "pack-1",
                    identityFaceAssetId = "face-asset-1",
                    bodyReferencePackId = "pack-1",
                    bodyReferenceAssetId = "body-asset-1",
                    characterLoras = new[] { new { artifactId = "lora-1", strength = 0.8 } },
                    sceneLoras = new[] { new { fileName = "krea2_nsfw_v4.safetensors", strength = 1.0 } },
                    appliedPresets = Array.Empty<object>(),
                    referenceApplicationsJson = bindings
                },
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var recorded = await repo.GetImageAsync(source.Id);
            recorded!.AssociationMetadataJson = recipe;
            recorded.Seed = 42;
            recorded.ModelSnapshotJson = "{\"model\":\"model-42\"}";
            recorded.PromptCompilerId = "qwen-2512";
            await repo.UpsertImageAsync(recorded);

            var report = await service.ImportPlaygroundImagesAsync(playground.Id, poses.Id);
            Assert.Equal(1, report.Imported);

            var copy = (await repo.ListImagesAsync(poses.Id)).Single();
            Assert.Equal(recipe, copy.AssociationMetadataJson);
            Assert.Equal(42, copy.Seed);
            Assert.Equal("{\"model\":\"model-42\"}", copy.ModelSnapshotJson);
            Assert.Equal("qwen-2512", copy.PromptCompilerId);

            // The contract the card's "load this prompt" depends on: the COPY's draft restores the pose, the
            // identity, the LoRAs, the binding, the model and the seed — not just the words.
            var draft = ImageGenerationDraft.FromImage(copy);
            Assert.Equal("model-42", draft.ModelId);
            Assert.Equal("1024x1024", draft.ImageSize);
            Assert.Equal("a pose render", draft.UserInput);
            Assert.Equal("preset-1", draft.PosePresetId);
            Assert.Equal("poses/kneeling.json", draft.PoseSkeletonRelativePath);
            Assert.Equal("pack-1", draft.IdentityPackId);
            Assert.Equal("face-asset-1", draft.IdentityFaceAssetId);
            Assert.Equal("pack-1", draft.BodyReferencePackId);
            Assert.Equal("body-asset-1", draft.BodyReferenceAssetId);
            Assert.Equal(42, draft.Seed);
            var characterLora = Assert.Single(draft.CharacterLoras);
            Assert.Equal("lora-1", characterLora.ArtifactId);
            var sceneLora = Assert.Single(draft.SceneLoras);
            Assert.Equal("krea2_nsfw_v4.safetensors", sceneLora.FileName);
            var binding = Assert.Single(draft.Bindings);
            Assert.Equal("preset-1", binding.PosePresetId);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Import_HealsACopyImportedBeforeTheRecipeTravelled_WithoutDuplicatingIt()
    {
        var (service, tagService, repo, _, dbPath, _) = Build();
        try
        {
            var playground = await service.CreateAssetAsync("Playground run", SceneAssetType.Playground);
            var poses = await service.EnsureCharacterPosesContainerAsync("character-1", "Becky");
            var source = await SeedCompleteImageAsync(service, tagService, playground.Id, "pose A", ["stance:kneeling"]);

            var recipe = JsonSerializer.Serialize(
                new { requestedModelId = "model-42", imageSize = "1024x1024", posePresetId = "preset-1" },
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var recorded = await repo.GetImageAsync(source.Id);
            recorded!.AssociationMetadataJson = recipe;
            recorded.Seed = 7;
            await repo.UpsertImageAsync(recorded);

            // A copy in the OLD import's shape: linked to its source, complete, but carrying no recipe.
            var oldCopy = new SceneAssetImage
            {
                AssetId = poses.Id,
                Kind = SceneAssetKind.Imported,
                Status = SceneAssetStatus.Complete,
                Prompt = source.Prompt,
                ImportedFromImageId = source.Id
            };
            await repo.UpsertImageAsync(oldCopy);

            var report = await service.ImportPlaygroundImagesAsync(playground.Id, poses.Id);

            // No duplicate row — the copy is still the one copy — but its recipe is now what the source carries.
            Assert.Equal(0, report.Imported);
            Assert.Equal(1, report.AlreadyImported);
            var healed = Assert.Single(await repo.ListImagesAsync(poses.Id));
            Assert.Equal(oldCopy.Id, healed.Id);
            Assert.Equal(recipe, healed.AssociationMetadataJson);
            Assert.Equal(7, healed.Seed);
            Assert.Equal("preset-1", ImageGenerationDraft.FromImage(healed).PosePresetId);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    private static async Task<SceneAssetImage> SeedCompleteImageAsync(
        SceneAssetService service, ImageTagService tagService, string assetId, string displayName, IReadOnlyList<string> tags)
    {
        var image = await service.AddUploadedImageAsync(
            assetId, $"{displayName}.png", new MemoryStream(MakePngBytes()));
        await service.SetImageDisplayNameAsync(image.Id, displayName);
        await tagService.SetTagsAsync(ImageTagTarget.AssetLibrary, image.Id, tags);
        return await service.GetImageAsync(image.Id);
    }

    private static byte[] MakePngBytes()
    {
        var bytes = new byte[24];
        bytes[0] = 0x89; bytes[1] = 0x50; bytes[2] = 0x4E; bytes[3] = 0x47;
        bytes[4] = 0x0D; bytes[5] = 0x0A; bytes[6] = 0x1A; bytes[7] = 0x0A;
        bytes[12] = 0x49; bytes[13] = 0x48; bytes[14] = 0x44; bytes[15] = 0x52; // IHDR
        bytes[16] = 0; bytes[17] = 0; bytes[18] = 0; bytes[19] = 1;  // width 1
        bytes[20] = 0; bytes[21] = 0; bytes[22] = 0; bytes[23] = 1;  // height 1
        return bytes;
    }

    private static (SceneAssetService service, ImageTagService tagService, SceneAssetRepository repo, SceneAssetStorageService storage, string dbPath, string root)
        Build()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"character-poses-{Guid.NewGuid():N}.db");
        var root = Path.Combine(Path.GetTempPath(), $"character-poses-files-{Guid.NewGuid():N}");
        var persistenceOptions = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False", SceneImageRoot = root });
        var repo = new SceneAssetRepository(persistenceOptions);
        var storage = new SceneAssetStorageService(persistenceOptions, NullLogger<SceneAssetStorageService>.Instance);
        var service = new SceneAssetService(
            repo,
            storage,
            new UnusedJobQueue(),
            new UnusedBeatAnalyzerResolver(),
            TimeProvider.System,
            NullLogger<SceneAssetService>.Instance);
        var tagService = new ImageTagService(
            repo,
            new SceneImageRepository(persistenceOptions),
            TimeProvider.System,
            NullLogger<ImageTagService>.Instance);
        return (service, tagService, repo, storage, dbPath, root);
    }

    private sealed class UnusedJobQueue : IDurableBackgroundJobQueue
    {
        public Task<bool> TryEnqueueAsync(DurableBackgroundJob job, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<DurableBackgroundJob?> GetAsync(string jobId, CancellationToken cancellationToken = default) => Task.FromResult<DurableBackgroundJob?>(null);
        public Task<bool> TryActivateAsync(string jobId, DateTime activatedUtc, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> TryCancelAsync(string jobId, DateTime cancelledUtc, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task WaitForWorkAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class UnusedBeatAnalyzerResolver : ISceneBeatAnalyzerResolver
    {
        public Task<ResolvedSceneBeatAnalyzer> ResolveAsync(CancellationToken cancellationToken = default)
        {
            var model = new ResolvedModel(
                "https://example.test",
                "/chat",
                30,
                null,
                "model",
                0.2,
                0.8,
                1024,
                "provider",
                false);
            return Task.FromResult(new ResolvedSceneBeatAnalyzer(
                "function",
                "model",
                "provider",
                model,
                StructuredOutputMode.StrictJsonSchema,
                4096,
                1024,
                1,
                120,
                250,
                [5, 30],
                30,
                8));
        }
    }

    private static void Cleanup(string dbPath)
    {
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            var path = dbPath + suffix;
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
