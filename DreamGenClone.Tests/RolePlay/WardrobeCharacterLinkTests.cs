using DreamGenClone.Application.RolePlay;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-196 S1: the wardrobe item's garment hints and RP prose, the per-character wardrobe links, and the stat-driven
/// lean rules — the schema, the validation refusals and the pure evaluator.
/// </summary>
public sealed class WardrobeCharacterLinkTests
{
    private const string Sha256 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    // ── WardrobeGarmentHintCatalog ───────────────────────────────────────────────────────

    [Fact]
    public void GarmentHintCatalog_MaskRoundTripsThroughList()
    {
        var mask = WardrobeGarmentHint.Sleepwear | WardrobeGarmentHint.Modest;
        var list = WardrobeGarmentHintCatalog.ToList(mask);

        Assert.Equal(2, list.Count);
        Assert.Contains(WardrobeGarmentHint.Sleepwear, list);
        Assert.Contains(WardrobeGarmentHint.Modest, list);
        Assert.Equal(mask, WardrobeGarmentHintCatalog.ToMask(list));
    }

    [Fact]
    public void GarmentHintCatalog_EmptyMaskYieldsEmptyList()
    {
        Assert.Empty(WardrobeGarmentHintCatalog.ToList(null));
        Assert.Empty(WardrobeGarmentHintCatalog.ToList(WardrobeGarmentHint.None));
        Assert.Equal(WardrobeGarmentHint.None, WardrobeGarmentHintCatalog.ToMask([]));
    }

    [Fact]
    public void GarmentHintCatalog_RefusesUnknownBits()
    {
        var unknown = (WardrobeGarmentHint)4096;

        var exception = Assert.Throws<InvalidOperationException>(
            () => WardrobeGarmentHintCatalog.Validate(WardrobeGarmentHint.Modest | unknown));
        Assert.Contains("unknown flag", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GarmentHintCatalog_RefusesNoneInToMask()
    {
        Assert.Throws<InvalidOperationException>(
            () => WardrobeGarmentHintCatalog.ToMask([WardrobeGarmentHint.None]));
    }

    [Fact]
    public void GarmentHintCatalog_CoversAllThreeAxes()
    {
        var labels = WardrobeGarmentHintCatalog.All.Select(entry => entry.Label).ToList();
        Assert.Equal(11, labels.Count);
        Assert.Contains("Modest", labels);
        Assert.Contains("Revealing", labels);
        Assert.Contains("Exhibition-friendly", labels);
    }

    // ── Wardrobe authoring (prose + hints on the item) ──────────────────────────────────

    [Fact]
    public async Task WardrobeAuthoring_RoundTripsProseAndHints()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var asset = await fixture.CreateWardrobeItemAsync("sundress-1");

        var saved = await fixture.Assets.SetWardrobeAuthoringAsync(
            asset.Id,
            "A light cotton sundress that clings when damp.",
            WardrobeGarmentHint.Everyday | WardrobeGarmentHint.Revealing);

        Assert.Equal("A light cotton sundress that clings when damp.", saved.NarrativeDescription);
        Assert.Equal(WardrobeGarmentHint.Everyday | WardrobeGarmentHint.Revealing, saved.WardrobeHints);

        var reloaded = await fixture.Assets.GetAsync(asset.Id);
        Assert.Equal(saved.NarrativeDescription, reloaded!.NarrativeDescription);
        Assert.Equal(saved.WardrobeHints, reloaded.WardrobeHints);
    }

    [Fact]
    public async Task WardrobeAuthoring_RefusesUnknownHintBits()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var asset = await fixture.CreateWardrobeItemAsync("sundress-1");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Assets.SetWardrobeAuthoringAsync(
                asset.Id, "prose", (WardrobeGarmentHint)4096));
        Assert.Contains("unknown flag", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WardrobeAuthoring_WritesOnlyWardrobeItems()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var location = await fixture.CreateAssetAsync("place-1", SceneAssetType.Location);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Assets.SetWardrobeAuthoringAsync(
                location.Id, "not a garment", WardrobeGarmentHint.Everyday));
    }

    // ── Character → wardrobe links ───────────────────────────────────────────────────────

    [Fact]
    public async Task WardrobeLink_AddListReorderRemove()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1");
        var shirt = await fixture.CreateWardrobeItemAsync("shirt-1");
        await fixture.CreateCharacterTemplateAsync("template-1");

        var first = await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });
        var second = await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = shirt.Id
        });

        var links = await fixture.Links.ListForCharacterAsync("template-1");
        Assert.Equal(2, links.Count);
        Assert.Equal(dress.Id, links[0].WardrobeAssetId);
        Assert.Equal(shirt.Id, links[1].WardrobeAssetId);

        await fixture.Links.ReorderAsync("template-1", [second.Id, first.Id]);
        links = await fixture.Links.ListForCharacterAsync("template-1");
        Assert.Equal(shirt.Id, links[0].WardrobeAssetId);
        Assert.Equal(dress.Id, links[1].WardrobeAssetId);

        await fixture.Links.SetContextNoteAsync(first.Id, "her usual around the trailer");
        links = await fixture.Links.ListForCharacterAsync("template-1");
        Assert.Equal("her usual around the trailer", links.Single(link => link.Id == first.Id).ContextNote);

        await fixture.Links.RemoveAsync(second.Id);
        links = await fixture.Links.ListForCharacterAsync("template-1");
        Assert.Single(links);
        Assert.Equal(dress.Id, links[0].WardrobeAssetId);
    }

    [Fact]
    public async Task WardrobeLink_RefusesDuplicatePair()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1");
        await fixture.CreateCharacterTemplateAsync("template-1");
        await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Links.AddAsync(new CharacterWardrobeLink
            {
                CharacterTemplateId = "template-1",
                WardrobeAssetId = dress.Id
            }));
        Assert.Contains("already linked", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WardrobeLink_RefusesMissingTemplateAndNonWardrobeAsset()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1");
        var location = await fixture.CreateAssetAsync("place-1", SceneAssetType.Location);
        await fixture.CreateCharacterTemplateAsync("template-1");

        var missingTemplate = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Links.AddAsync(new CharacterWardrobeLink
            {
                CharacterTemplateId = "no-such-template",
                WardrobeAssetId = dress.Id
            }));
        Assert.Contains("does not exist", missingTemplate.Message, StringComparison.OrdinalIgnoreCase);

        var notWardrobe = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Links.AddAsync(new CharacterWardrobeLink
            {
                CharacterTemplateId = "template-1",
                WardrobeAssetId = location.Id
            }));
        Assert.Contains("not a wardrobe item", notWardrobe.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WardrobeLink_ReorderRefusesForeignSequence()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1");
        await fixture.CreateCharacterTemplateAsync("template-1");
        var link = await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Links.ReorderAsync("template-1", ["not-a-link-id"]));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Links.ReorderAsync("template-1", []));
        Assert.Single(await fixture.Links.ListForCharacterAsync("template-1"));
    }

    [Fact]
    public async Task WardrobeItemDeletion_IsBlockedWhileLinked()
    {
        using var fixture = await WardrobeFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1");
        await fixture.CreateCharacterTemplateAsync("template-1");
        await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Assets.DeleteAsync(dress.Id));
        Assert.Contains("wardrobe links", exception.Message, StringComparison.OrdinalIgnoreCase);

        // Unlinking makes the item deletable again.
        var links = await fixture.Links.ListForCharacterAsync("template-1");
        await fixture.Links.RemoveAsync(links[0].Id);
        await fixture.Assets.DeleteAsync(dress.Id);
    }

    // ── Stat-driven lean rules ───────────────────────────────────────────────────────────

    [Fact]
    public async Task LeanRules_SeedOnceAndNeverOverwriteOperatorEdits()
    {
        using var fixture = await WardrobeFixture.CreateAsync();

        var seeded = await fixture.LeanRules.EnsureSeededAsync();
        Assert.Equal(4, seeded.Count);
        Assert.All(seeded, rule => Assert.Equal("Wife", rule.TargetRole));

        // A second run must not duplicate or overwrite: the operator's edit survives.
        var first = seeded[0];
        first.Threshold = 10;
        await fixture.LeanRules.UpdateAsync(first);

        var again = await fixture.LeanRules.EnsureSeededAsync();
        Assert.Equal(4, again.Count);
        Assert.Equal(10, again.Single(rule => rule.Id == first.Id).Threshold);
    }

    [Fact]
    public async Task LeanRules_ValidationRefusals()
    {
        using var fixture = await WardrobeFixture.CreateAsync();

        var unknownStat = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.LeanRules.AddAsync(new WardrobeLeanRule
            {
                TargetRole = "Wife", StatName = "NotAStat",
                Comparison = WardrobeLeanComparison.AtOrBelow, Threshold = 25,
                PreferHints = WardrobeGarmentHint.Modest
            }));
        Assert.Contains("not a canonical adaptive stat", unknownStat.Message, StringComparison.OrdinalIgnoreCase);

        var outOfRange = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.LeanRules.AddAsync(new WardrobeLeanRule
            {
                TargetRole = "Wife", StatName = "Desire",
                Comparison = WardrobeLeanComparison.AtOrBelow, Threshold = 101,
                PreferHints = WardrobeGarmentHint.Modest
            }));
        Assert.Contains("0–100", outOfRange.Message, StringComparison.OrdinalIgnoreCase);

        var noHints = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.LeanRules.AddAsync(new WardrobeLeanRule
            {
                TargetRole = "Wife", StatName = "Desire",
                Comparison = WardrobeLeanComparison.AtOrBelow, Threshold = 25,
                PreferHints = WardrobeGarmentHint.None
            }));
        Assert.Contains("at least one garment hint", noHints.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LeanEvaluator_MatchesBandsAndUnionsRules()
    {
        var rules = WardrobeLeanRuleRepository.StartingRules();
        var state = new WardrobeLeanCharacterState(
            "Wife",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Desire"] = 20,
                ["Restraint"] = 50,
                ["Dominance"] = 50,
                ["Loyalty"] = 50,
                ["SelfRespect"] = 20
            },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        var lean = WardrobeLeanRuleEvaluator.Evaluate(rules, state);
        Assert.Equal(WardrobeGarmentHint.Modest, lean);
    }

    [Fact]
    public void LeanEvaluator_HighDesireAndExhibitionismUnionRevealingAndExhibitionFriendly()
    {
        var rules = WardrobeLeanRuleRepository.StartingRules();
        var state = new WardrobeLeanCharacterState(
            "Wife",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Desire"] = 60,
                ["Restraint"] = 50,
                ["Dominance"] = 50,
                ["Loyalty"] = 50,
                ["SelfRespect"] = 50
            },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Exhibitionism"] = 60 });

        var lean = WardrobeLeanRuleEvaluator.Evaluate(rules, state);
        Assert.Equal(WardrobeGarmentHint.Revealing | WardrobeGarmentHint.ExhibitionFriendly, lean);
    }

    [Fact]
    public void LeanEvaluator_NeutralStateYieldsNoLean()
    {
        var rules = WardrobeLeanRuleRepository.StartingRules();
        var state = new WardrobeLeanCharacterState(
            "Wife",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Desire"] = 40,
                ["Restraint"] = 50,
                ["Dominance"] = 50,
                ["Loyalty"] = 50,
                ["SelfRespect"] = 40
            },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Exhibitionism"] = 40 });

        Assert.Equal(WardrobeGarmentHint.None, WardrobeLeanRuleEvaluator.Evaluate(rules, state));
    }

    [Fact]
    public void LeanEvaluator_RoleScopedAndAny()
    {
        var rules = new List<WardrobeLeanRule>
        {
            new()
            {
                TargetRole = "Wife", StatName = "Desire",
                Comparison = WardrobeLeanComparison.AtOrAbove, Threshold = 50,
                PreferHints = WardrobeGarmentHint.Revealing
            },
            new()
            {
                TargetRole = "Any", StatName = "Desire",
                Comparison = WardrobeLeanComparison.AtOrBelow, Threshold = 25,
                PreferHints = WardrobeGarmentHint.Modest
            }
        };

        // A wife at high desire matches only the wife rule; a husband at the same value matches neither.
        var wife = new WardrobeLeanCharacterState(
            "Wife",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Desire"] = 60 },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(WardrobeGarmentHint.Revealing, WardrobeLeanRuleEvaluator.Evaluate(rules, wife));

        var husband = new WardrobeLeanCharacterState(
            "Husband",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Desire"] = 60 },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(WardrobeGarmentHint.None, WardrobeLeanRuleEvaluator.Evaluate(rules, husband));

        // Role spelling variants resolve to one key.
        var otherMan = new WardrobeLeanCharacterState(
            "The Other Man",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Desire"] = 20 },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(WardrobeGarmentHint.Modest, WardrobeLeanRuleEvaluator.Evaluate(rules, otherMan));
    }

    [Fact]
    public void LeanEvaluator_AbsentDimensionDoesNotMatchAndDoesNotFail()
    {
        var rules = WardrobeLeanRuleRepository.StartingRules();
        var husband = new WardrobeLeanCharacterState(
            "Husband",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Desire"] = 60 },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        // Every seeded rule is Wife-scoped, and a Husband carries no Exhibitionism: nothing matches, and nothing is
        // fabricated. The lean is off for this character, not guessed.
        Assert.Equal(WardrobeGarmentHint.None, WardrobeLeanRuleEvaluator.Evaluate(rules, husband));
    }

    // ── Fixture ──────────────────────────────────────────────────────────────────────────

    private sealed class WardrobeFixture : IDisposable
    {
        private readonly string _dbPath;

        public SceneAssetRepository Assets { get; }
        public CharacterWardrobeLinkRepository Links { get; }
        public WardrobeLeanRuleRepository LeanRules { get; }

        private WardrobeFixture(
            string dbPath,
            SceneAssetRepository assets,
            CharacterWardrobeLinkRepository links,
            WardrobeLeanRuleRepository leanRules)
        {
            _dbPath = dbPath;
            Assets = assets;
            Links = links;
            LeanRules = leanRules;
        }

        public static async Task<WardrobeFixture> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"wardrobe-links-{Guid.NewGuid():N}.db");
            var options = Options.Create(new PersistenceOptions
            {
                ConnectionString = $"Data Source={dbPath};Pooling=False"
            });
            var assets = new SceneAssetRepository(options);
            await assets.GetAsync("__schema_probe__");
            await CreateTemplatesTableAsync(dbPath);
            return new WardrobeFixture(
                dbPath,
                assets,
                new CharacterWardrobeLinkRepository(options),
                new WardrobeLeanRuleRepository(options));
        }

        public async Task<SceneAsset> CreateAssetAsync(string id, SceneAssetType type)
        {
            var asset = new SceneAsset
            {
                Id = id,
                Name = id,
                Kind = SceneAssetKind.Uploaded,
                Status = SceneAssetStatus.Complete,
                Type = type,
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

        public Task<SceneAsset> CreateWardrobeItemAsync(string id) =>
            CreateAssetAsync(id, SceneAssetType.Wardrobe);

        public async Task CreateCharacterTemplateAsync(string id)
        {
            await using var connection = new SqliteConnection($"Data Source={_dbPath};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS Templates (
                    Id TEXT PRIMARY KEY,
                    TemplateType TEXT NOT NULL,
                    Name TEXT NOT NULL,
                    PayloadJson TEXT NOT NULL,
                    ImagePath TEXT NULL,
                    UpdatedUtc TEXT NOT NULL
                );
                INSERT INTO Templates (Id, TemplateType, Name, PayloadJson, ImagePath, UpdatedUtc)
                VALUES ($id, 'Character', $name, '{}', NULL, $updatedUtc);
                """;
            command.Parameters.AddWithValue("$id", id);
            command.Parameters.AddWithValue("$name", id);
            command.Parameters.AddWithValue("$updatedUtc", DateTime.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync();
        }

        private static async Task CreateTemplatesTableAsync(string dbPath)
        {
            // The link repository validates the character template by direct query; the table exists in the app DB
            // (SqlitePersistence) and is created here for the fixture.
            await using var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS Templates (
                    Id TEXT PRIMARY KEY,
                    TemplateType TEXT NOT NULL,
                    Name TEXT NOT NULL,
                    PayloadJson TEXT NOT NULL,
                    ImagePath TEXT NULL,
                    UpdatedUtc TEXT NOT NULL
                );
                """;
            await command.ExecuteNonQueryAsync();
        }

        public void Dispose()
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                try { File.Delete(_dbPath + suffix); } catch { }
            }
        }
    }
}
