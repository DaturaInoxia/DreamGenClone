using System.Text.Json.Nodes;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.ImageStep;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-196 P3: the production pipeline's wardrobe binding — the readiness resolver (the ONE owner→links→approved-image
/// resolution), the wardrobe slot pre-fill, and the beat assembler's WardrobeContinuity reference bound from the
/// catalogue profile.
/// </summary>
public sealed class WardrobeProductionBindingTests
{
    private const string Sha256 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    // ── Readiness resolver ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task ReadinessResolver_ListsBindableItemsInLinkOrder()
    {
        using var fixture = await BindingFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1");
        var shirt = await fixture.CreateWardrobeItemAsync("shirt-1");
        await fixture.CreateTemplateRowAsync("template-1");
        await fixture.CreateImageAsync(dress.Id, "dress-front", approved: true);
        await fixture.CreateImageAsync(shirt.Id, "shirt-front", approved: true);
        await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });
        await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = shirt.Id
        });

        var resolver = fixture.CreateResolver();
        var items = await resolver.ResolveForOwnerAsync("template-1");

        Assert.Equal(2, items.Count);
        Assert.Equal(dress.Id, items[0].Asset.Id);
        Assert.True(items[0].IsBindable);
        Assert.Equal("dress-front", items[0].ApprovedImages[0].DisplayName);
        Assert.Equal(shirt.Id, items[1].Asset.Id);
    }

    [Fact]
    public async Task ReadinessResolver_UnapprovedImagesAreNotBindable()
    {
        using var fixture = await BindingFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1");
        await fixture.CreateTemplateRowAsync("template-1");
        await fixture.CreateImageAsync(dress.Id, "dress-draft", approved: false);
        await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });

        var resolver = fixture.CreateResolver();
        var items = await resolver.ResolveForOwnerAsync("template-1");

        Assert.Single(items);
        Assert.False(items[0].IsBindable);
        Assert.Empty(items[0].ApprovedImages);
    }

    [Fact]
    public async Task ReadinessResolver_BrokenLinkFailsByName()
    {
        using var fixture = await BindingFixture.CreateAsync();
        await fixture.CreateTemplateRowAsync("template-1");
        // A link row pointing at a missing asset cannot be created through AddAsync (it validates the asset); it
        // arises from a hand-edited DB or an out-of-band delete. The resolver must catch it by name, never skip it.
        await fixture.Links.ListForCharacterAsync("template-1");
        await fixture.InsertRawLinkAsync("template-1", "missing-asset");

        var resolver = fixture.CreateResolver();
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => resolver.ResolveForOwnerAsync("template-1"));
        Assert.Contains("does not exist", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadinessResolver_UnresolvableOwnerIsADocumentedAbsence()
    {
        using var fixture = await BindingFixture.CreateAsync();
        var resolver = fixture.CreateResolver();

        // The owner resolver refuses an id in no namespace: TryResolve reports the absence instead of throwing,
        // while Resolve (the strict path the Studio pre-fill uses) fails by name.
        Assert.Null(await resolver.TryResolveForOwnerAsync("nobody-1"));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => resolver.ResolveForOwnerAsync("nobody-1"));
    }

    // ── Wardrobe slot pre-fill ───────────────────────────────────────────────────────────

    [Fact]
    public void WardrobeSlotPrefill_BindsTheFirstApprovedImage()
    {
        var blueprint = ImageStepBlueprintFactory.ForEditElements(
            [new ImageStepActor("p0", "Becky")]);
        var asset = new SceneAsset { Id = "dress-1", Name = "Blue Sundress", Type = SceneAssetType.Wardrobe };
        var image = new SceneAssetImage
        {
            Id = "img-1",
            AssetId = "dress-1",
            Status = SceneAssetStatus.Complete,
            ProductionApprovalStatus = SceneAssetProductionApprovalStatus.Approved,
            ProductionVersion = 3,
            Sha256 = Sha256,
            DisplayName = "front"
        };
        var item = new CharacterWardrobeReadinessItem(
            new CharacterWardrobeLink { CharacterTemplateId = "template-1", WardrobeAssetId = "dress-1" },
            asset,
            [image]);

        var binding = WardrobeSlotPrefill.For(blueprint, new ImageStepActor("p0", "Becky"), item);

        Assert.Equal("Wardrobe", binding.ElementKey);
        Assert.Equal(ImageStepSlotKind.Wardrobe.ToString(), binding.Kind);
        Assert.Equal("p0", binding.ActorKey);
        Assert.Equal("wardrobe continuity", binding.SemanticRole);
        Assert.Equal(ImageStepReferenceSourceKind.ApprovedSceneAsset.ToString(), binding.Source);
        Assert.Equal("dress-1", binding.SceneAssetId);
        Assert.Equal("img-1", binding.SceneAssetImageId);
        Assert.Equal(3, binding.SceneAssetVersion);
        Assert.Equal(Sha256, binding.SceneAssetSha256);
        Assert.Equal("front", binding.ReferenceLabel);
    }

    [Fact]
    public void WardrobeSlotPrefill_RefusesABlueprintWithoutTheSlot()
    {
        var blueprint = ImageStepBlueprintFactory.ForCharacterPoseLibrary(new ImageStepActor("p0", "Becky"));
        var item = new CharacterWardrobeReadinessItem(
            new CharacterWardrobeLink { CharacterTemplateId = "template-1", WardrobeAssetId = "dress-1" },
            new SceneAsset { Id = "dress-1", Name = "Blue Sundress", Type = SceneAssetType.Wardrobe },
            [new SceneAssetImage { Id = "img-1", AssetId = "dress-1", Status = SceneAssetStatus.Complete }]);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            WardrobeSlotPrefill.For(blueprint, new ImageStepActor("p0", "Becky"), item));
        Assert.Contains("no Wardrobe slot", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ── Beat assembler binding ───────────────────────────────────────────────────────────

    [Fact]
    public void Assembler_BindsWardrobeReferenceFromTheCatalogueProfile()
    {
        var snapshot = SourceSnapshot(wardrobeAssetId: "dress-1");
        var assembled = SceneBeatProductionAssembler.Assemble(
            snapshot, Structure(), Spoken(), Continuity());

        var wardrobe = assembled["typedReferences"]!.AsArray()
            .OfType<JsonObject>()
            .Single(reference => string.Equals(reference["referenceKey"]!.GetValue<string>(), "wardrobe-p0", StringComparison.Ordinal));
        Assert.Equal("dress-1", wardrobe["assetId"]!.GetValue<string>());
    }

    [Fact]
    public void Assembler_LeavesWardrobeReferenceUnboundWithoutALinkedItem()
    {
        var snapshot = SourceSnapshot(wardrobeAssetId: null);
        var assembled = SceneBeatProductionAssembler.Assemble(
            snapshot, Structure(), Spoken(), Continuity());

        var wardrobe = assembled["typedReferences"]!.AsArray()
            .OfType<JsonObject>()
            .Single(reference => string.Equals(reference["referenceKey"]!.GetValue<string>(), "wardrobe-p0", StringComparison.Ordinal));
        Assert.True(wardrobe["assetId"] is null || wardrobe["assetId"]!.GetValue<string>() is null);
    }

    [Fact]
    public void Assembler_PrefersThePerBeatWornWardrobe_OverTheTurnLevelBinding()
    {
        var snapshot = SourceSnapshot(
            wardrobeAssetId: "dress-1",
            wornWardrobe: new Dictionary<string, string?>(StringComparer.Ordinal) { ["p0"] = "swimsuit-1" });
        var assembled = SceneBeatProductionAssembler.Assemble(
            snapshot, Structure(), Spoken(), Continuity());

        var wardrobe = assembled["typedReferences"]!.AsArray()
            .OfType<JsonObject>()
            .Single(reference => string.Equals(reference["referenceKey"]!.GetValue<string>(), "wardrobe-p0", StringComparison.Ordinal));
        Assert.Equal("swimsuit-1", wardrobe["assetId"]!.GetValue<string>());
    }

    [Fact]
    public void Assembler_TreatsAnExplicitNullPerBeatEntryAsNothingBindable()
    {
        var snapshot = SourceSnapshot(
            wardrobeAssetId: "dress-1",
            wornWardrobe: new Dictionary<string, string?>(StringComparer.Ordinal) { ["p0"] = null });
        var assembled = SceneBeatProductionAssembler.Assemble(
            snapshot, Structure(), Spoken(), Continuity());

        var wardrobe = assembled["typedReferences"]!.AsArray()
            .OfType<JsonObject>()
            .Single(reference => string.Equals(reference["referenceKey"]!.GetValue<string>(), "wardrobe-p0", StringComparison.Ordinal));
        Assert.True(wardrobe["assetId"] is null || wardrobe["assetId"]!.GetValue<string>() is null);
    }

    // ── Fixture ──────────────────────────────────────────────────────────────────────────

    private static SceneBeatProductionSourceSnapshot SourceSnapshot(
        string? wardrobeAssetId,
        IReadOnlyDictionary<string, string?>? wornWardrobe = null) => new(
        1,
        "catalogue-1",
        1,
        new SceneBeatProductionBeatSnapshot(
            "b1", 1, "Beat", "Synopsis", "the shed",
            [new SceneBeatProductionParticipantSnapshot("Becky", "active", "p0")],
            ["n0"]),
        new SceneBeatProductionTurnSnapshot("session-1", "turn-1", 1, "Message", DateTime.UtcNow, DateTime.UtcNow, "sha"),
        [],
        [
            new SceneBeatCatalogueProfileSnapshot(
                "p0", "character-1", "Becky", "Wife", "Female", "description", "appearance", "clothing",
                false, "sha", wardrobeAssetId)
        ],
        wornWardrobe);

    private static JsonObject Structure() => new()
    {
        ["events"] = new JsonArray(),
        ["timeline"] = new JsonObject { ["beatWindow"] = new JsonObject { ["start"] = 0, ["end"] = 1 } },
        ["actionArc"] = new JsonArray()
    };

    private static JsonObject Spoken() => new()
    {
        ["narration"] = new JsonArray(),
        ["dialogue"] = new JsonArray()
    };

    private static JsonObject Continuity() => new()
    {
        ["startContinuity"] = new JsonObject(),
        ["endContinuity"] = new JsonObject()
    };

    private sealed class BindingFixture : IDisposable
    {
        private readonly string _dbPath;
        private readonly IOptions<PersistenceOptions> _options;

        public SceneAssetRepository Assets { get; }
        public CharacterWardrobeLinkRepository Links { get; }

        private BindingFixture(
            string dbPath,
            IOptions<PersistenceOptions> options,
            SceneAssetRepository assets,
            CharacterWardrobeLinkRepository links)
        {
            _dbPath = dbPath;
            _options = options;
            Assets = assets;
            Links = links;
        }

        public static async Task<BindingFixture> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"wardrobe-binding-{Guid.NewGuid():N}.db");
            var options = Options.Create(new PersistenceOptions
            {
                ConnectionString = $"Data Source={dbPath};Pooling=False"
            });
            var assets = new SceneAssetRepository(options);
            await assets.GetAsync("__schema_probe__");
            // The link repository validates the character template by direct query; the table exists in the app DB
            // (SqlitePersistence) and is created here for the fixture.
            await using var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False");
            await connection.OpenAsync();
            await using var templates = connection.CreateCommand();
            templates.CommandText = """
                CREATE TABLE IF NOT EXISTS Templates (
                    Id TEXT PRIMARY KEY,
                    TemplateType TEXT NOT NULL,
                    Name TEXT NOT NULL,
                    PayloadJson TEXT NOT NULL,
                    ImagePath TEXT NULL,
                    UpdatedUtc TEXT NOT NULL
                );
                """;
            await templates.ExecuteNonQueryAsync();
            return new BindingFixture(dbPath, options, assets, new CharacterWardrobeLinkRepository(options));
        }

        public CharacterWardrobeReadinessResolver CreateResolver() => new(
            new StubOwnerResolver(),
            Links,
            Assets);

        public async Task CreateTemplateRowAsync(string id)
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO Templates (Id, TemplateType, Name, PayloadJson, ImagePath, UpdatedUtc)
                VALUES ($id, 'Character', $name, '{}', NULL, $updatedUtc);
                """;
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", id);
            command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync();
        }

        public async Task InsertRawLinkAsync(string characterTemplateId, string wardrobeAssetId)
        {
            // FKs OFF deliberately: this simulates a corrupted DB (a backup restore or a manual edit) where a link
            // points at an asset that no longer exists — the state the resolver must catch by name.
            await using var connection = new SqliteConnection($"Data Source={_dbPath};Pooling=False");
            await connection.OpenAsync();
            await using var off = connection.CreateCommand();
            off.CommandText = "PRAGMA foreign_keys = OFF;";
            await off.ExecuteNonQueryAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO CharacterWardrobeLinks (Id, CharacterTemplateId, SceneAssetId, Ordinal, ContextNote, CreatedUtc)
                VALUES ($id, $owner, $asset, 0, NULL, $createdUtc);
                """;
            command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("N"));
            command.Parameters.AddWithValue("$owner", characterTemplateId);
            command.Parameters.AddWithValue("$asset", wardrobeAssetId);
            command.Parameters.AddWithValue("$createdUtc", DateTime.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync();
        }

        public async Task<SceneAsset> CreateWardrobeItemAsync(string id)
        {
            var asset = new SceneAsset
            {
                Id = id,
                Name = id,
                Kind = SceneAssetKind.Uploaded,
                Status = SceneAssetStatus.Complete,
                Type = SceneAssetType.Wardrobe,
                FileRelativePath = $"assets/{id}.png",
                MediaType = "image/png",
                Width = 1024,
                Height = 1024,
                ByteLength = 100,
                Sha256 = Sha256,
                CompletedUtc = DateTime.UtcNow,
                UpdatedUtc = DateTime.UtcNow
            };
            await Assets.UpsertAsync(asset);
            return (await Assets.GetAsync(id))!;
        }

        public Task<SceneAssetImage> CreateImageAsync(string assetId, string displayName, bool approved) =>
            approved
                ? Assets.ApproveImageForProductionAsync(
                    CreateImageRow(assetId, displayName).Id,
                    "{\"source\":\"test\"}",
                    SceneAssetConsentState.NotApplicable,
                    SceneAssetLicenseState.NotApplicable,
                    "NA",
                    SceneAssetApprovedUseScope.CharacterWardrobe | SceneAssetApprovedUseScope.ProductionSource,
                    "wardrobe-item-reference",
                    "{}")
                : Task.FromResult(CreateImageRow(assetId, displayName));

        private SceneAssetImage CreateImageRow(string assetId, string displayName)
        {
            var image = new SceneAssetImage
            {
                Id = Guid.NewGuid().ToString("N"),
                AssetId = assetId,
                Kind = SceneAssetKind.Uploaded,
                Status = SceneAssetStatus.Complete,
                FileRelativePath = $"assets/{assetId}/{displayName}.png",
                MediaType = "image/png",
                Width = 1024,
                Height = 1024,
                ByteLength = 100,
                Sha256 = Sha256,
                DisplayName = displayName,
                CompletedUtc = DateTime.UtcNow,
                UpdatedUtc = DateTime.UtcNow
            };
            Assets.UpsertImageAsync(image).GetAwaiter().GetResult();
            return image;
        }

        public void Dispose()
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                try { File.Delete(_dbPath + suffix); } catch { }
            }
        }
    }

    /// <summary>
    /// The owner resolution is B-127's tested path; this stub stands in for it so the resolver's OWN logic — links in
    /// order, approved-image state, broken-link failures, the documented absence — is what the test exercises.
    /// </summary>
    private sealed class StubOwnerResolver : ICharacterIdentityOwnerResolver
    {
        public Task<CharacterIdentityOwner> ResolveAsync(string ownerId, CancellationToken cancellationToken = default)
        {
            if (string.Equals(ownerId, "template-1", StringComparison.Ordinal))
            {
                return Task.FromResult(new CharacterIdentityOwner(
                    CharacterIdentityOwnerKind.CharacterTemplate, ownerId, "Becky", ownerId, "Becky"));
            }

            throw new InvalidOperationException(
                $"'{ownerId}' is none of a character template, a scenario character or a character asset, so its "
                + "identity cannot be resolved.");
        }

        public Task<CharacterIdentityOwnerKind?> IdentifyAsync(string ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(
                string.Equals(ownerId, "template-1", StringComparison.Ordinal)
                    ? CharacterIdentityOwnerKind.CharacterTemplate
                    : (CharacterIdentityOwnerKind?)null);

        public Task<IReadOnlyList<CharacterIdentityOwner>> ListInstancesAsync(
            string characterTemplateId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CharacterIdentityOwner>>([]);

        public Task<IReadOnlyList<CharacterIdentityCandidate>> ListUnlinkedAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CharacterIdentityCandidate>>([]);

        public Task LinkInstanceToTemplateAsync(
            string instanceId, string characterTemplateId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
