using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.StoryAnalysis.Models;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Prompts;
using DreamGenClone.Web.Application.RolePlay.Prompts.Slots;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-196 R2+R3: the RP prompt's KNOWN-wardrobe element — the per-character text the wardrobe resolver composes from
/// the character's links (prose, hints, context note) plus the stat-driven lean line, and the slot's rendering and
/// trim rules for it.
/// </summary>
public sealed class WardrobePromptTextTests
{
    private const string Sha256 = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    // â”€â”€ Resolver â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task Resolver_NoLinksAnywhere_YieldsNull()
    {
        using var fixture = await PromptFixture.CreateAsync();
        var resolver = fixture.CreateResolver();

        var texts = await resolver.ResolveAsync(fixture.Characters, fixture.Session);

        Assert.Null(texts);
    }

    [Fact]
    public async Task Resolver_UnresolvableOwner_IsSkippedNotFailed()
    {
        using var fixture = await PromptFixture.CreateAsync();
        // A character id in no namespace: the documented "no identity, no wardrobe" absence.
        fixture.Characters = [new ScenarioCharacter("nobody-1", "Ghost", "Wife")];
        var resolver = fixture.CreateResolver();

        var texts = await resolver.ResolveAsync(fixture.Characters, fixture.Session);

        Assert.Null(texts);
    }

    [Fact]
    public async Task Resolver_BrokenLink_FailsByName()
    {
        using var fixture = await PromptFixture.CreateAsync();
        await fixture.CreateTemplateRowAsync("template-1");
        await fixture.Links.ListForCharacterAsync("template-1");
        await fixture.InsertRawLinkAsync("template-1", "missing-asset");
        fixture.MapCharacter("scenario-1", "template-1");
        fixture.Characters = [new ScenarioCharacter("scenario-1", "Becky", "Wife")];
        var resolver = fixture.CreateResolver();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => resolver.ResolveAsync(fixture.Characters, fixture.Session));
        Assert.Contains("could not be resolved", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("missing-asset", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Resolver_ComposesProseHintsAndContextNote()
    {
        using var fixture = await PromptFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1", "Blue Sundress");
        await fixture.SetAuthoringAsync(
            dress.Id,
            "A light cotton sundress that clings when damp.",
            WardrobeGarmentHint.Everyday | WardrobeGarmentHint.Revealing);
        await fixture.CreateTemplateRowAsync("template-1");
        var link = await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });
        await fixture.Links.SetContextNoteAsync(link.Id, "her usual on hot days");
        fixture.MapCharacter("scenario-1", "template-1");
        fixture.Characters = [new ScenarioCharacter("scenario-1", "Becky", "Wife")];
        var resolver = fixture.CreateResolver();

        var texts = await resolver.ResolveAsync(fixture.Characters, fixture.Session);

        Assert.NotNull(texts);
        var block = texts!["scenario-1"];
        Assert.Contains("Known wardrobe (prefer these when the scene calls for clothing", block, StringComparison.Ordinal);
        Assert.Contains("- Blue Sundress — everyday, revealing. A light cotton sundress that clings when damp.", block, StringComparison.Ordinal);
        Assert.Contains("(her usual on hot days)", block, StringComparison.Ordinal);
        // No runtime snapshot: no lean line, and nothing is fabricated.
        Assert.DoesNotContain("Right now (", block, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Resolver_LeanLineQuotesRealValuesAndNamesPreferredGarments()
    {
        using var fixture = await PromptFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1", "Blue Sundress");
        await fixture.SetAuthoringAsync(dress.Id, "A light cotton sundress.", WardrobeGarmentHint.Revealing);
        var shirt = await fixture.CreateWardrobeItemAsync("shirt-1", "Night Shirt");
        await fixture.SetAuthoringAsync(shirt.Id, "An oversized shirt she sleeps in.", WardrobeGarmentHint.Sleepwear | WardrobeGarmentHint.Modest);
        await fixture.CreateTemplateRowAsync("template-1");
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
        fixture.MapCharacter("scenario-1", "template-1");
        fixture.Characters = [new ScenarioCharacter("scenario-1", "Becky", "Wife")];
        fixture.Session.AdaptiveState.CharacterSnapshots.Add(new CharacterStatProfileV2
        {
            CharacterId = "scenario-1",
            CharacterRole = "Wife",
            Desire = 78,
            Restraint = 50,
            Dominance = 50,
            Loyalty = 50,
            SelfRespect = 50,
            RuntimeEncounterStats = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Exhibitionism"] = 82 }
        });
        var resolver = fixture.CreateResolver();

        var texts = await resolver.ResolveAsync(fixture.Characters, fixture.Session);

        Assert.NotNull(texts);
        var block = texts!["scenario-1"];
        Assert.Contains("Right now (Desire 78, Exhibitionism 82) Becky leans towards revealing or exhibition-friendly garments", block, StringComparison.Ordinal);
        // The lean NAMES the preferred garment and weighs it against the out-of-lean one; both stay listed.
        Assert.Contains("the Blue Sundress rather than the Night Shirt", block, StringComparison.Ordinal);
        Assert.Contains("- Night Shirt — sleepwear, modest. An oversized shirt she sleeps in.", block, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Resolver_NeutralState_YieldsNoLeanLine()
    {
        using var fixture = await PromptFixture.CreateAsync();
        var dress = await fixture.CreateWardrobeItemAsync("dress-1", "Blue Sundress");
        await fixture.SetAuthoringAsync(dress.Id, "A light cotton sundress.", WardrobeGarmentHint.Revealing);
        await fixture.CreateTemplateRowAsync("template-1");
        await fixture.Links.AddAsync(new CharacterWardrobeLink
        {
            CharacterTemplateId = "template-1",
            WardrobeAssetId = dress.Id
        });
        fixture.MapCharacter("scenario-1", "template-1");
        fixture.Characters = [new ScenarioCharacter("scenario-1", "Becky", "Wife")];
        fixture.Session.AdaptiveState.CharacterSnapshots.Add(new CharacterStatProfileV2
        {
            CharacterId = "scenario-1",
            CharacterRole = "Wife",
            Desire = 40,
            Restraint = 50,
            Dominance = 50,
            Loyalty = 50,
            SelfRespect = 40,
            RuntimeEncounterStats = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Exhibitionism"] = 40 }
        });
        var resolver = fixture.CreateResolver();

        var texts = await resolver.ResolveAsync(fixture.Characters, fixture.Session);

        Assert.NotNull(texts);
        Assert.DoesNotContain("Right now (", texts!["scenario-1"], StringComparison.Ordinal);
    }

    // â”€â”€ Slot rendering + trim â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void Slot_RendersWardrobeAfterAppearanceForPresentCharacters()
    {
        var slot = new CharacterDataSlot(NullLogger<CharacterDataSlot>.Instance);
        var context = PromptFixture.BuildContext(
            variant: PromptVariant.Character,
            actorKind: ActorProfileKind.NpcPresent,
            actorName: "Becky",
            presentIds: ["scenario-1", "scenario-2"],
            wardrobeByCharacter: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                // Becky is the NPC ACTOR: her block renders in the POV self section. Dean is a present partner: his
                // renders in the scene list. Both follow their appearance text.
                ["scenario-1"] = "  Known wardrobe (prefer these when the scene calls for clothing):\n    - Blue Sundress — revealing.",
                ["scenario-2"] = "  Known wardrobe (prefer these when the scene calls for clothing):\n    - Work Jacket — workwear."
            });

        var text = slot.WriteAsync(context, CancellationToken.None).Result;

        // Becky's block follows her appearance in the POV section.
        var povIndex = text.IndexOf("POV Character: Becky", StringComparison.Ordinal);
        var beckyAppearance = text.IndexOf("Becky appearance", povIndex, StringComparison.Ordinal);
        var beckyWardrobe = text.IndexOf("Known wardrobe", beckyAppearance, StringComparison.Ordinal);
        // Dean's block follows his appearance in the scene list.
        var deanIndex = text.IndexOf("Dean [Role: Husband]:", StringComparison.Ordinal);
        var deanAppearance = text.IndexOf("Dean appearance", deanIndex, StringComparison.Ordinal);
        var deanWardrobe = text.IndexOf("Known wardrobe", deanAppearance, StringComparison.Ordinal);
        Assert.True(povIndex >= 0);
        Assert.True(beckyWardrobe > beckyAppearance);
        Assert.True(deanIndex > beckyWardrobe);
        Assert.True(deanWardrobe > deanAppearance);
    }

    [Fact]
    public void Slot_ComparisonOnlyCharactersCarryNoWardrobe()
    {
        var slot = new CharacterDataSlot(NullLogger<CharacterDataSlot>.Instance);
        var context = PromptFixture.BuildContext(
            variant: PromptVariant.Character,
            actorKind: ActorProfileKind.NpcPresent,
            actorName: "Becky",
            presentIds: ["scenario-1"],
            wardrobeByCharacter: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["scenario-1"] = "  Known wardrobe (prefer these when the scene calls for clothing):\n    - Blue Sundress — revealing.",
                ["scenario-2"] = "  Known wardrobe (prefer these when the scene calls for clothing):\n    - Work Jacket — workwear."
            });

        var text = slot.WriteAsync(context, CancellationToken.None).Result;

        // Dean is comparison-only: his wardrobe block must not render even though he has one.
        Assert.Contains("Dean [Role: Husband] (comparison reference only)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Work Jacket", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Slot_TrimDropsTheWardrobeBlockWhole()
    {
        var slot = new CharacterDataSlot(NullLogger<CharacterDataSlot>.Instance);
        var block = "  Known wardrobe (prefer these when the scene calls for clothing):\n"
            + "    - Blue Sundress — revealing. A light cotton sundress that clings when damp.\n"
            + "  Right now (Desire 78) Becky leans towards revealing garments — the Blue Sundress.";
        var text = "POV Character: Becky\n  Becky prose\n  Becky appearance\n"
            + block + "\nCharacters in this scene:\n  Dean [Role: Husband]:\n    Dean prose";

        var trimmed = slot.Trim(text, text.Length - 40);

        // The block is gone whole — no orphan garment line, no lean line naming a garment that is not listed.
        Assert.DoesNotContain("Known wardrobe", trimmed, StringComparison.Ordinal);
        Assert.DoesNotContain("Blue Sundress", trimmed, StringComparison.Ordinal);
        Assert.DoesNotContain("Right now (", trimmed, StringComparison.Ordinal);
        Assert.Contains("Becky prose", trimmed, StringComparison.Ordinal);
        Assert.Contains("Dean prose", trimmed, StringComparison.Ordinal);
    }

    [Fact]
    public void Slot_TrimKeepsEverythingWhenWithinBudget()
    {
        var slot = new CharacterDataSlot(NullLogger<CharacterDataSlot>.Instance);
        var block = "  Known wardrobe (prefer these when the scene calls for clothing):\n"
            + "    - Blue Sundress — revealing. A light cotton sundress.\n"
            + "  Right now (Desire 78) Becky leans towards revealing garments — the Blue Sundress.";
        var text = "POV Character: Becky\n" + block;

        Assert.Equal(text, slot.Trim(text, text.Length));
    }

    // â”€â”€ Evaluator detailed match â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public void LeanEvaluator_DetailedMatchCarriesRealValuesDeduplicated()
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
                TargetRole = "Wife", StatName = "Desire",
                Comparison = WardrobeLeanComparison.AtOrBelow, Threshold = 25,
                PreferHints = WardrobeGarmentHint.Modest
            }
        };
        var state = new WardrobeLeanCharacterState(
            "Wife",
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Desire"] = 60 },
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));

        var match = WardrobeLeanRuleEvaluator.EvaluateDetailed(rules, state);

        Assert.Equal(WardrobeGarmentHint.Revealing, match.PreferredHints);
        var stat = Assert.Single(match.MatchedStats);
        Assert.Equal("Desire", stat.StatName);
        Assert.Equal(60, stat.Value);
    }

    // â”€â”€ Fixture â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    private sealed class PromptFixture : IDisposable
    {
        private readonly string _dbPath;
        private readonly IOptions<PersistenceOptions> _options;

        public SceneAssetRepository Assets { get; }
        public CharacterWardrobeLinkRepository Links { get; }
        public List<ScenarioCharacter> Characters { get; set; } = [];
        public RolePlaySession Session { get; } = new();

        /// <summary>Scenario character id â†’ character template id, the mapping the stub owner resolver serves.</summary>
        private readonly Dictionary<string, string> _characterTemplates = new(StringComparer.OrdinalIgnoreCase);

        private PromptFixture(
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

        public static async Task<PromptFixture> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"wardrobe-prompt-{Guid.NewGuid():N}.db");
            var options = Options.Create(new PersistenceOptions
            {
                ConnectionString = $"Data Source={dbPath};Pooling=False"
            });
            var assets = new SceneAssetRepository(options);
            await assets.GetAsync("__schema_probe__");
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
            return new PromptFixture(dbPath, options, assets, new CharacterWardrobeLinkRepository(options));
        }

        public void MapCharacter(string scenarioCharacterId, string templateId) =>
            _characterTemplates[scenarioCharacterId] = templateId;

        public CharacterWardrobeTextResolver CreateResolver() => new(
            new CharacterWardrobeReadinessResolver(new StubOwnerResolver(_characterTemplates), Links, Assets),
            new WardrobeLeanRuleService(new WardrobeLeanRuleRepository(_options)),
            NullLogger<CharacterWardrobeTextResolver>.Instance);

        public async Task<SceneAsset> CreateWardrobeItemAsync(string id, string name)
        {
            var asset = new SceneAsset
            {
                Id = id,
                Name = name,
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

        public Task SetAuthoringAsync(string assetId, string prose, WardrobeGarmentHint hints) =>
            Assets.SetWardrobeAuthoringAsync(assetId, prose, hints);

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

        public void Dispose()
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                try { File.Delete(_dbPath + suffix); } catch { }
            }
        }

        /// <summary>
        /// A minimal <see cref="PromptBuildContext"/> for the slot tests: two scenario characters (Becky the NPC
        /// actor, Dean the other), the actor's own detail, and the wardrobe text per character id.
        /// </summary>
        public static PromptBuildContext BuildContext(
            PromptVariant variant,
            ActorProfileKind actorKind,
            string actorName,
            IReadOnlyList<string> presentIds,
            IReadOnlyDictionary<string, string> wardrobeByCharacter)
        {
            var characters = new List<ScenarioCharacter>
            {
                new("scenario-1", "Becky", "Wife"),
                new("scenario-2", "Dean", "Husband")
            };
            var details = new Dictionary<string, ResolvedCharacterDetail>(StringComparer.OrdinalIgnoreCase)
            {
                ["scenario-1"] = new()
                {
                    Description = "Becky prose",
                    AppearanceText = "Becky appearance",
                    WardrobeText = wardrobeByCharacter.TryGetValue("scenario-1", out var becky) ? becky : null,
                    Gender = "Female"
                },
                ["scenario-2"] = new()
                {
                    Description = "Dean prose",
                    AppearanceText = "Dean appearance",
                    WardrobeText = wardrobeByCharacter.TryGetValue("scenario-2", out var dean) ? dean : null,
                    Gender = "Male"
                }
            };
            var session = new RolePlaySession
            {
                Id = "session-1",
                ScenarioId = "scenario-def-1",
                PersonaName = "You",
                MaxPromptChars = 35000,
                AdaptiveState = new AdaptiveScenarioState
                {
                    CurrentPhase = NarrativePhase.BuildUp,
                    ObservedTurnCount = 1
                }
            };

            return new PromptBuildContext
            {
                Session = session,
                ActorProfile = new ActorProfile
                {
                    Kind = actorKind,
                    ActorName = actorName,
                    ActorRole = actorName,
                    PerspectiveMode = CharacterPerspectiveMode.ThirdPersonExternalOnly,
                    PresentCharacterIds = presentIds,
                    AllCharacterIds = characters.Select(character => character.Id).ToList()
                },
                Variant = variant,
                Phase = "BuildUp",
                TurnIndex = 1,
                PositionInTurn = 1,
                TurnActorCount = 1,
                PromptText = "Continue naturally.",
                MaxPromptChars = 35000,
                WorldState = null,
                Scenario = new ResolvedScenarioData
                {
                    ScenarioId = "scenario-def-1",
                    Name = "Test",
                    Description = string.Empty,
                    PlotDescription = string.Empty,
                    WorldDescription = string.Empty,
                    TimeFrame = null,
                    Goals = [],
                    Conflicts = [],
                    WorldRules = [],
                    EnvironmentalDetails = [],
                    NarrativeGuidelines = [],
                    Characters = characters,
                    Locations = [],
                    DefaultSteeringProfileId = null,
                    DefaultIntensityProfileId = null,
                    DefaultStartingLocationName = null,
                    OpeningGuidanceText = null
                },
                Theme = new ResolvedThemeData(),
                Intensity = new ResolvedIntensityData
                {
                    ProseStyleDirective = "Test prose.",
                    VoiceDirective = "Test voice.",
                    ToneDirective = "Test tone.",
                    FocusDirective = "Test focus.",
                    HeatLevelDirective = "Test heat."
                },
                WritingStyle = new ResolvedWritingStyleData
                {
                    Example = "Test example",
                    PhaseRuleOfThumb = "Phase RoT",
                    StyleHint = "Test hint",
                    ImmersionDirective = "Stay in character.",
                    ActionDirective = "Respond naturally.",
                    WordTargetMin = 200,
                    WordTargetMax = 400,
                    NarrativeWordTargetMin = 300,
                    NarrativeWordTargetMax = 500
                },
                NarrativeTone = new ResolvedNarrativeToneData(),
                EncounterSummaries = [],
                RecentInteractions = [],
                PinnedInteractions = [],
                StagedInteractions = [],
                CharacterDetails = details
            };
        }
    }

    /// <summary>
    /// The owner resolution is B-127's tested path; this stub maps scenario character ids to the template ids the
    /// fixture registered, so the resolver's OWN composition is what the test exercises.
    /// </summary>
    private sealed class StubOwnerResolver(IReadOnlyDictionary<string, string> characterTemplates)
        : ICharacterIdentityOwnerResolver
    {
        public Task<CharacterIdentityOwner> ResolveAsync(string ownerId, CancellationToken cancellationToken = default)
        {
            if (characterTemplates.TryGetValue(ownerId, out var templateId))
            {
                return Task.FromResult(new CharacterIdentityOwner(
                    CharacterIdentityOwnerKind.ScenarioCharacter, templateId, templateId, ownerId, "Becky"));
            }

            throw new InvalidOperationException(
                $"'{ownerId}' is none of a character template, a scenario character or a character asset, so its "
                + "identity cannot be resolved.");
        }

        public Task<CharacterIdentityOwnerKind?> IdentifyAsync(string ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(
                characterTemplates.ContainsKey(ownerId)
                    ? CharacterIdentityOwnerKind.ScenarioCharacter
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

