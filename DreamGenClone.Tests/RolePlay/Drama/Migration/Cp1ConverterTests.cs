using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.Persistence;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay.Drama.Migration;

public sealed class Cp1ConverterTests
{
    [Fact]
    public async Task ToneProfileConverter_ProducesValidRungs_WithProvenance_AndIsDeterministic()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            var first = await RunAsync(db, ToneProfileConverter.ConvertAsync);

            await AssertConverterIsDeterministicAndValid(db, ToneProfileConverter.ConvertAsync, "IntensityRung");
            Assert.Equal(5, first.Count);
            Assert.Contains(first, e => e.EntryId == "rung.1");
            Assert.Contains(first, e => e.EntryId == "rung.5");

            var rung1 = first.Single(e => e.EntryId == "rung.1");
            Assert.Contains("ToneProfiles#tone-emotional", rung1.SourceJson);
            Assert.Contains("PhaseRuleOfThumb#", rung1.SourceJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task StyleProfileConverter_ProducesValidStyles_WithProvenance_AndIsDeterministic()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            var first = await RunAsync(db, StyleProfileConverter.ConvertAsync);

            await AssertConverterIsDeterministicAndValid(db, StyleProfileConverter.ConvertAsync, "WritingStyle");
            Assert.Equal(2, first.Count);
            Assert.Contains(first, e => e.EntryId == "style.sultry");
            Assert.Contains(first, e => e.EntryId == "style.atmospheric");

            Assert.Contains("StyleProfiles#style-sultry", first.Single(e => e.EntryId == "style.sultry").SourceJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task RoleConverter_ProducesValidRoles_WithProvenance_AndIsDeterministic()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            var first = await RunAsync(db, RoleConverter.ConvertAsync);

            await AssertConverterIsDeterministicAndValid(db, RoleConverter.ConvertAsync, "RoleDefinition");
            Assert.Equal(4, first.Count);
            Assert.Contains(first, e => e.EntryId == "role.wife");
            Assert.Contains(first, e => e.EntryId == "role.husband");
            Assert.Contains(first, e => e.EntryId == "role.other-man");
            Assert.Contains(first, e => e.EntryId == "role.background");

            Assert.Contains("RoleDefinitions#role-wife", first.Single(e => e.EntryId == "role.wife").SourceJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task BoundaryConverter_ProducesNoSameSexAndDealBreakers_WithProvenance_AndIsDeterministic()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            var first = await RunAsync(db, BoundaryConverter.ConvertAsync);

            await AssertConverterIsDeterministicAndValid(db, BoundaryConverter.ConvertAsync, "BoundaryRule");
            Assert.Contains(first, e => e.EntryId == "boundary.no-same-sex");
            Assert.Contains(first, e => e.EntryId == "boundary.deal-breaker.violence");

            Assert.Contains("SystemPrimerSlot.cs#no-same-sex", first.Single(e => e.EntryId == "boundary.no-same-sex").SourceJson);
            var dealBreaker = first.Single(e => e.EntryId == "boundary.deal-breaker.violence");
            Assert.Contains("ThemePreferences#pref-violence", dealBreaker.SourceJson);
            Assert.Contains("ThemeCatalog#violence", dealBreaker.SourceJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task EventTypeConverter_ProducesValidFactTypes_WithProvenance_AndIsDeterministic()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            var first = await RunAsync(db, EventTypeConverter.ConvertAsync);

            await AssertConverterIsDeterministicAndValid(db, EventTypeConverter.ConvertAsync, "FactType");
            var entry = Assert.Single(first);
            Assert.Equal("near-discovery", entry.EntryId);
            Assert.Contains("RPThemeSemanticEventMappings#evtmap-1", entry.SourceJson);
            Assert.Contains("RPThemeSemanticStatMappings#statmap-1", entry.SourceJson);
            Assert.Contains("RPThemeSemanticStatMappings#statmap-2", entry.SourceJson);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    /// <summary>
    /// The provenance-dedupe rule: a legacy event mapping is keyed by THEME, so one event can carry several rows that
    /// are identical apart from Id/ThemeId. Two such rows must yield ONE <c>## Source</c> line that names both row ids,
    /// not two duplicate-looking lines (the shape a previous hand-edit trimmed out of the generated pack), and the
    /// payload must not change.
    /// </summary>
    [Fact]
    public async Task EventTypeConverter_MergesColumnIdenticalThemeRows_IntoOneSourceLine()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            await using (var connection = db.OpenConnection())
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO RPThemeSemanticEventMappings (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, Description, SortOrder)
                    VALUES ('evtmap-1-b', 'theme-b', 'near-discovery', 'increase', 1, 0, 1, 'reason', '', 'A near miss with discovery.', 0);
                    """;
                await command.ExecuteNonQueryAsync();
            }

            var entry = Assert.Single(await RunAsync(db, EventTypeConverter.ConvertAsync));
            var sources = ContentPackFormat.ParseSourceList(entry.Source);

            var mappingLine = Assert.Single(sources, item => item.Ref.StartsWith("RPThemeSemanticEventMappings#", StringComparison.Ordinal));
            Assert.Equal("RPThemeSemanticEventMappings#evtmap-1,evtmap-1-b", mappingLine.Ref);
            Assert.Equal("near-discovery", mappingLine.Detail);

            // One line in the file, and both stat lines are untouched: three source lines total.
            Assert.Single(entry.Source.Split('\n'), line => line.Contains("RPThemeSemanticEventMappings", StringComparison.Ordinal));
            Assert.Equal(3, sources.Count);

            // No payload field changes: the merged row carries nothing the first row did not already supply.
            var payload = Payload(entry);
            Assert.Equal(new[] { "add(agent(a).disposition.conscience, -2)", "add(agent(a).affect.tension, 1)" }, payload.Effects);
            Assert.Equal(entry.Description, payload.ExtractionHint);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    /// <summary>
    /// The other half of the rule: a row that differs in any content column is not a duplicate, so it keeps its own
    /// line. The merge may never hide a difference it does not understand.
    /// </summary>
    [Fact]
    public async Task EventTypeConverter_KeepsRowsThatDiffer_OnTheirOwnSourceLines()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            await using (var connection = db.OpenConnection())
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO RPThemeSemanticEventMappings (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, Description, SortOrder)
                    VALUES ('evtmap-1-reason', 'theme-b', 'near-discovery', 'increase', 1, 0, 1, 'different-reason', '', 'A near miss with discovery.', 0);
                    """;
                await command.ExecuteNonQueryAsync();
            }

            var entry = Assert.Single(await RunAsync(db, EventTypeConverter.ConvertAsync));
            var mappingLines = ContentPackFormat.ParseSourceList(entry.Source)
                .Where(item => item.Ref.StartsWith("RPThemeSemanticEventMappings#", StringComparison.Ordinal))
                .ToArray();

            Assert.Equal(2, mappingLines.Length);
            Assert.Contains(mappingLines, item => item.Ref == "RPThemeSemanticEventMappings#evtmap-1");
            Assert.Contains(mappingLines, item => item.Ref == "RPThemeSemanticEventMappings#evtmap-1-reason");
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    /// <summary>
    /// The live <c>forbidden-touch</c> payload recorded libido +1, +2 and +3 plus conscience -3: the converter emitted one
    /// effect per DISTINCT legacy stat row instead of one per dimension. <c>RPThemeSemanticStatMappings</c> is per THEME,
    /// so several themes tune the same mapping to different deltas, and the old exact-string dedup kept every distinct
    /// delta as its own additive effect. This seeds that shape (three theme rows for Desire at +1, two at +2, one at +3)
    /// and asserts a single effect per dimension with the modal delta.
    /// </summary>
    [Fact]
    public async Task EventTypeConverter_MergesPerThemeStatVariants_IntoOneEffectPerDimension()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            await SeedStatVariantsAsync(db);

            var entries = await RunAsync(db, EventTypeConverter.ConvertAsync);

            var touch = Payload(entries.Single(e => e.EntryId == "forbidden-touch"));
            Assert.Equal(
                new[]
                {
                    "add(agent(a).sex.libido, 1)",
                    "add(agent(a).disposition.conscience, -3)",
                    "add(agent(a).disposition.impulseControl, -1)",
                },
                touch.Effects);
            Assert.Single(touch.Effects, effect => effect.StartsWith("add(agent(a).sex.libido", StringComparison.Ordinal));

            // A tie between two equally common magnitudes resolves to the smaller one, so a split legacy mapping cannot
            // hand one classification the larger move.
            var cum = Payload(entries.Single(e => e.EntryId == "cum-on-face"));
            Assert.Equal(new[] { "add(agent(a).sex.libido, 3)", "add(agent(a).disposition.selfRegard, -2)" }, cum.Effects);

            // The curated CP-1 L description replaces the legacy placeholder and becomes the extraction hint.
            Assert.Contains("straightening a husband's collar", touch.ExtractionHint, StringComparison.Ordinal);
            Assert.Contains("straightening a husband's collar", entries.Single(e => e.EntryId == "forbidden-touch").Description, StringComparison.Ordinal);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task EventTypeConverter_RejectsOneDimensionMappedInBothDirections()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            await using (var connection = db.OpenConnection())
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO RPThemeSemanticStatMappings (Id, ThemeId, EventId, TargetStat, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, SortOrder)
                    VALUES
                        ('statmap-conflict-1', 'theme-a', 'boundary-asserted', 'SelfRespect', 'increase', 3, 0, 1, 'reason', '', 0),
                        ('statmap-conflict-2', 'theme-b', 'boundary-asserted', 'SelfRespect', 'decrease', 2, 0, 1, 'reason', '', 0);
                    """;
                await command.ExecuteNonQueryAsync();
            }

            var error = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => RunAsync(db, EventTypeConverter.ConvertAsync));
            Assert.Equal("DRAMA-SEED-001", error.Code);
            Assert.Contains("both directions", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): every active fact type must carry an explicit <c>observability</c>.
    /// A legacy event the table does not classify fails the conversion by name instead of defaulting to Observable, which
    /// would let an unclassified mood reject a step.
    /// </summary>
    [Fact]
    public async Task EventTypeConverter_UnclassifiedEventId_FailsConversionByNamedError()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            await using (var connection = db.OpenConnection())
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO RPThemeSemanticEventMappings (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, Description, SortOrder)
                    VALUES ('evtmap-unclassified', 'theme-a', 'inherited-mood', 'increase', 1, 0, 1, 'reason', '', 'A mood nobody classified.', 0);
                    """;
                await command.ExecuteNonQueryAsync();
            }

            var error = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => RunAsync(db, EventTypeConverter.ConvertAsync));

            Assert.Equal("DRAMA-SEED-001", error.Code);
            Assert.Contains("inherited-mood", error.Message, StringComparison.Ordinal);
            Assert.Contains("observability", error.Message, StringComparison.Ordinal);
            Assert.Contains("Interpretive", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    /// <summary>
    /// The knowledge converter's type list is compile-time, so its failure path is reached directly: an id it has no
    /// classification for fails by name rather than being classified by the enum's zero value.
    /// </summary>
    [Fact]
    public void KnowledgeFactTypeConverter_UnclassifiedType_FailsByNamedError()
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => KnowledgeFactTypeConverter.RequireObservability("inherited-feeling"));

        Assert.Equal("DRAMA-SEED-001", error.Code);
        Assert.Contains("inherited-feeling", error.Message, StringComparison.Ordinal);
        Assert.Contains("observability", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Every knowledge type the converter emits carries a classification, and the split is the design's: an event the
    /// prose can show is Observable; a reading of a scene (a suspicion, hidden knowledge, a pretence, a listener's belief
    /// about an alibi) is Interpretive.
    /// </summary>
    [Fact]
    public async Task KnowledgeFactTypeConverter_ClassifiesEveryTypeItEmits()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await db.SeedAsync();
            var entries = await RunAsync(db, KnowledgeFactTypeConverter.ConvertAsync);

            Assert.Equal(24, entries.Count);
            Assert.All(entries, entry => Assert.NotNull(Payload(entry).Observability));

            var interpretive = entries
                .Where(entry => Payload(entry).Observability == FactObservability.Interpretive)
                .Select(entry => entry.EntryId)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(
                new[] { "alibi-believed", "alibi-doubted", "feigns-innocence", "hides-knows", "suspected" },
                interpretive);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static async Task SeedStatVariantsAsync(MigrationTestDb db)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO RPThemeSemanticEventMappings (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, Description, SortOrder)
            VALUES ('evtmap-ft', 'theme-a', 'forbidden-touch', 'increase', 1, 0, 1, 'reason', '', 'Physical contact charged with forbidden attraction.', 0);

            INSERT INTO RPThemeSemanticStatMappings (Id, ThemeId, EventId, TargetStat, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, SortOrder)
            VALUES
                ('statmap-ft-1', 'theme-a', 'forbidden-touch', 'Desire', 'increase', 1, 0, 1, 'reason', '', 0),
                ('statmap-ft-2', 'theme-b', 'forbidden-touch', 'Desire', 'increase', 2, 0, 1, 'reason', '', 0),
                ('statmap-ft-3', 'theme-a', 'forbidden-touch', 'Desire', 'increase', 3, 0, 1, 'reason', '', 0),
                ('statmap-ft-4', 'theme-a', 'forbidden-touch', 'Loyalty', 'decrease', 3, 0, 1, 'reason', '', 0),
                ('statmap-ft-5', 'theme-b', 'forbidden-touch', 'Restraint', 'decrease', 1, 0, 1, 'reason', '', 0),
                ('statmap-ft-6', 'theme-a', 'forbidden-touch', 'Desire', 'increase', 1, 0, 1, 'reason', '', 0),
                ('statmap-ft-7', 'theme-b', 'forbidden-touch', 'Desire', 'increase', 1, 0, 1, 'reason', '', 0),
                ('statmap-ft-8', 'theme-a', 'forbidden-touch', 'Desire', 'increase', 2, 0, 1, 'reason', '', 0),
                ('statmap-ft-9', 'theme-b', 'forbidden-touch', 'Restraint', 'decrease', 1, 0, 1, 'reason', '', 0),
                ('statmap-cf-1', 'theme-a', 'cum-on-face', 'Desire', 'increase', 3, 0, 1, 'reason', '', 0),
                ('statmap-cf-2', 'theme-a', 'cum-on-face', 'SelfRespect', 'decrease', 2, 0, 1, 'reason', '', 0),
                ('statmap-cf-3', 'theme-b', 'cum-on-face', 'SelfRespect', 'decrease', 8, 0, 1, 'reason', '', 0),
                ('statmap-cf-4', 'theme-a', 'cum-on-face', 'SelfRespect', 'decrease', 2, 0, 1, 'reason', '', 0),
                ('statmap-cf-5', 'theme-b', 'cum-on-face', 'SelfRespect', 'decrease', 8, 0, 1, 'reason', '', 0);
            """;
        await command.ExecuteNonQueryAsync();
    }

    private static FactType Payload(ContentPackEntry entry)
        => Assert.IsType<FactType>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));

    private delegate Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct);

    private static async Task AssertConverterIsDeterministicAndValid(MigrationTestDb db, ConvertAsync convert, string kind)
    {
        var first = await RunAsync(db, convert);
        var second = await RunAsync(db, convert);

        Assert.Equal(first.Count, second.Count);
        for (var i = 0; i < first.Count; i++)
        {
            Assert.Equal(ContentPackFormat.WriteEntry(first[i]), ContentPackFormat.WriteEntry(second[i]));
            Assert.Equal(kind, first[i].Kind);
            Assert.Equal("Global", first[i].Scope);
            Assert.False(string.IsNullOrWhiteSpace(first[i].SourceJson));
            PayloadSchemaValidator.Validate(first[i].Kind, first[i].EntryId, first[i].PayloadJson);
        }
    }

    private static async Task<IReadOnlyList<ContentPackEntry>> RunAsync(MigrationTestDb db, ConvertAsync convert)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        return await convert(connection, CancellationToken.None);
    }
}

/// <summary>Temp SQLite database with the legacy tables the CP-1 converters read, plus a few seeded rows.</summary>
internal sealed class MigrationTestDb : IAsyncDisposable
{
    public string DbPath { get; }
    public string ConnectionString => $"Data Source={DbPath};Pooling=False";

    private MigrationTestDb(string dbPath)
    {
        DbPath = dbPath;
    }

    public static async Task<MigrationTestDb> CreateAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"drama-migration-{Guid.NewGuid():N}.db");
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var persistence = new SqlitePersistence(
            options,
            Options.Create(new LmStudioOptions()),
            Options.Create(new StoryAnalysisOptions()),
            Options.Create(new ScenarioAdaptationOptions()),
            NullLogger<SqlitePersistence>.Instance);
        await persistence.InitializeAsync();

        return new MigrationTestDb(dbPath);
    }

    /// <summary>
    /// Seeds the finish sub-system's legacy rows (FINISH-SYSTEM-DESIGN S1): the 16 locations, 6 facial types, 8
    /// receptivity levels, 3 control levels, 7 transition actions and 25 positions. They live in the RPThemeService's
    /// supplemental schema and its own seed services rather than in SqlitePersistence, so a fixture that only initialises
    /// persistence has none of the six tables — and <c>FinishVocabularyConverter</c> refuses to convert a database whose
    /// finish vocabulary is missing rather than shipping an incomplete pack. This seeds them exactly the way the app does,
    /// which is what makes the whole-pack conversion test cover the finish vocabulary too.
    /// </summary>
    public async Task SeedFinishVocabularyAsync()
    {
        var options = Options.Create(new PersistenceOptions { ConnectionString = ConnectionString });
        var themeService = new RPThemeService(options, NullLogger<RPThemeService>.Instance);

        await new RPFinishLocationSeedService(themeService, NullLogger<RPFinishLocationSeedService>.Instance)
            .SeedDefaultsAsync();
        await new RPFinishFacialTypeSeedService(themeService, NullLogger<RPFinishFacialTypeSeedService>.Instance)
            .SeedDefaultsAsync();
        await new RPFinishReceptivityLevelSeedService(themeService, NullLogger<RPFinishReceptivityLevelSeedService>.Instance)
            .SeedDefaultsAsync();
        await new RPFinishHisControlLevelSeedService(themeService, NullLogger<RPFinishHisControlLevelSeedService>.Instance)
            .SeedDefaultsAsync();
        await new RPFinishTransitionActionSeedService(themeService, NullLogger<RPFinishTransitionActionSeedService>.Instance)
            .SeedDefaultsAsync();
        await new RPPositionSeedService(themeService, NullLogger<RPPositionSeedService>.Instance)
            .SeedDefaultsAsync();
    }

    public SqliteConnection OpenConnection() => new(ConnectionString);

    public async Task SeedAsync()
    {
        await using var connection = OpenConnection();
        await connection.OpenAsync();

        await ExecuteAsync(connection, """
            INSERT INTO ToneProfiles (Id, Name, Description, Intensity, BuildUpPhaseOffset, CommittedPhaseOffset, ApproachingPhaseOffset, ClimaxPhaseOffset, ResetPhaseOffset, ProseStyleDirective, VoiceDirective, ToneDirective, FocusDirective, HeatLevelDirective, CreatedUtc, UpdatedUtc)
            VALUES
            ('tone-emotional', 'Emotional', 'Emotion-forward intimacy.', 'Emotional', 1, 2, 3, 4, 0, 'Intimate, tender prose.', 'Favor emotional depth.', 'Intimate and warm.', 'The deepening bond.', 'Emotional intimacy only.', '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('tone-suggestive', 'Suggestive', 'Flirty and suggestive.', 'SuggestivePg12', 0, 0, 1, 2, -1, 'Playful, charged prose.', 'Express desire through suggestion.', 'Flirtatious and suggestive.', 'The thrill of the unspoken.', 'Suggestive only.', '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('tone-sensual', 'Sensual', 'Sensory, mature tone.', 'SensualMature', 0, 0, 1, 2, -1, 'Sensory-driven prose.', 'Build anticipation through physical detail.', 'Warm and intimate.', 'The progression of physical intimacy.', 'Sensual intimacy.', '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('tone-erotic', 'Erotic', 'Direct and explicit.', 'Explicit', 0, 0, 1, 2, -1, 'Direct, visceral prose.', 'Stay grounded in physical reality.', 'Raw and intimate.', 'Physical pleasure.', 'Explicit intimacy.', '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('tone-hardcore', 'Hardcore', 'Maximum-intensity explicit.', 'Hardcore', 0, 0, 1, 2, -1, 'Unflinching, explicit prose.', 'Prioritize physical description.', 'Raw, intense, explicit.', 'Maximum physical detail.', 'Hardcore.', '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
            """);

        await ExecuteAsync(connection, """
            INSERT INTO StyleProfiles (Id, Name, Description, Example, RuleOfThumb, ThemeAffinities, EscalatingThemeIds, StatBias, ImmersionDirective, ActionDirective, WordTargetMin, WordTargetMax, NarrativeWordTargetMin, NarrativeWordTargetMax, CreatedUtc, UpdatedUtc)
            VALUES
            ('style-sultry', 'Sultry', 'Evocative and moody, slow-burn tension.', 'The room felt warmer.', 'Favor atmosphere, tension, and sensory detail over speed.', '{}', '[]', '{}', 'Stay inside this character''s perceptions. Show, don''t tell.', 'Respond to the scene naturally.', 200, 400, 300, 500, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('style-atmospheric', 'Atmospheric', 'Moody, atmospheric scene-setting.', 'The air was still.', 'Favor atmosphere and setting.', '{}', '[]', '{}', 'Ground the scene in the setting.', 'Let the setting breathe.', 200, 400, 300, 500, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
            """);

        await ExecuteAsync(connection, """
            INSERT INTO RoleDefinitions (Id, Name, Description, UseForAdaptiveProfiles, CreatedUtc, UpdatedUtc)
            VALUES
            ('role-wife', 'Wife', 'Primary female lead role.', 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('role-husband', 'Husband', 'Primary husband role.', 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('role-otherman', 'OtherMan', 'Third-party male role.', 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('role-background', 'Background Characters', 'Background or extra role.', 0, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
            """);

        await ExecuteAsync(connection, """
            INSERT INTO ThemeCatalog (Id, Label, Description, Keywords, Weight, Category, StatAffinities, ScenarioFitRules, IsEnabled, IsBuiltIn, CreatedUtc, UpdatedUtc)
            VALUES ('violence', 'Violence', 'Graphic violence.', '["violence","gore"]', 1, 'dealbreaker', '{}', '', 1, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
            """);

        await ExecuteAsync(connection, """
            INSERT INTO ThemePreferences (Id, ProfileId, Name, Description, Tier, CatalogId, CreatedUtc, UpdatedUtc)
            VALUES ('pref-violence', 'profile-1', 'Violence', 'Graphic violence is a hard deal-breaker.', 'HardDealBreaker', 'violence', '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
            """);

        await ExecuteAsync(connection, """
            INSERT INTO CharacterProfiles (Id, Name, Description, TargetGender, TargetRole, CharacterStatsJson, EncounterStatsJson, AdditionalNotes, FullOverride, IsSeeded, CreatedUtc, UpdatedUtc)
            VALUES
            ('seed-w-loyal', 'Loyal Good Wife', '', 'Female', 'Wife', '{"Desire":40,"Restraint":85,"Dominance":30,"Loyalty":90,"SelfRespect":45}', '{"DiscoveryCaution":80,"Exhibitionism":5,"EmotionalEngagement":75,"PostEncounterGuilt":95,"BoundaryFirmness":85,"SeductionReceptivity":10}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-prude', 'Prude Wife', '', 'Female', 'Wife', '{"Desire":15,"Restraint":95,"Dominance":45,"Loyalty":85,"SelfRespect":60}', '{"DiscoveryCaution":90,"Exhibitionism":0,"EmotionalEngagement":60,"PostEncounterGuilt":100,"BoundaryFirmness":95,"SeductionReceptivity":5}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-shy', 'Shy / Reserved Wife', '', 'Female', 'Wife', '{"Desire":30,"Restraint":80,"Dominance":25,"Loyalty":80,"SelfRespect":50}', '{"DiscoveryCaution":85,"Exhibitionism":5,"EmotionalEngagement":65,"PostEncounterGuilt":85,"BoundaryFirmness":90,"SeductionReceptivity":15}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-curious', 'Curious / Exploring Wife', '', 'Female', 'Wife', '{"Desire":55,"Restraint":45,"Dominance":40,"Loyalty":55,"SelfRespect":50}', '{"DiscoveryCaution":60,"Exhibitionism":35,"EmotionalEngagement":50,"PostEncounterGuilt":60,"BoundaryFirmness":55,"SeductionReceptivity":50}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-drifting', 'Drifting Wife', '', 'Female', 'Wife', '{"Desire":45,"Restraint":50,"Dominance":30,"Loyalty":60,"SelfRespect":45}', '{"DiscoveryCaution":70,"Exhibitionism":20,"EmotionalEngagement":55,"PostEncounterGuilt":55,"BoundaryFirmness":50,"SeductionReceptivity":35}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-empowered', 'Empowered / Confident Wife', '', 'Female', 'Wife', '{"Desire":70,"Restraint":55,"Dominance":65,"Loyalty":60,"SelfRespect":75}', '{"DiscoveryCaution":45,"Exhibitionism":60,"EmotionalEngagement":50,"PostEncounterGuilt":40,"BoundaryFirmness":65,"SeductionReceptivity":70}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-manipulative', 'Manipulative / Calculated Wife', '', 'Female', 'Wife', '{"Desire":55,"Restraint":60,"Dominance":70,"Loyalty":40,"SelfRespect":60}', '{"DiscoveryCaution":55,"Exhibitionism":30,"EmotionalEngagement":25,"PostEncounterGuilt":30,"BoundaryFirmness":60,"SeductionReceptivity":55}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-trophy', 'Trophy Wife / Status-Conscious Wife', '', 'Female', 'Wife', '{"Desire":50,"Restraint":60,"Dominance":45,"Loyalty":45,"SelfRespect":50}', '{"DiscoveryCaution":65,"Exhibitionism":40,"EmotionalEngagement":35,"PostEncounterGuilt":45,"BoundaryFirmness":55,"SeductionReceptivity":45}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-nympho', 'Nymphomaniac Wife', '', 'Female', 'Wife', '{"Desire":90,"Restraint":20,"Dominance":55,"Loyalty":50,"SelfRespect":55}', '{"DiscoveryCaution":40,"Exhibitionism":70,"EmotionalEngagement":40,"PostEncounterGuilt":25,"BoundaryFirmness":35,"SeductionReceptivity":85}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-hotwife', 'Slut Wife / Hotwife', '', 'Female', 'Wife', '{"Desire":75,"Restraint":35,"Dominance":50,"Loyalty":55,"SelfRespect":65}', '{"DiscoveryCaution":30,"Exhibitionism":65,"EmotionalEngagement":45,"PostEncounterGuilt":30,"BoundaryFirmness":40,"SeductionReceptivity":75}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-w-guilty', 'Religious / Guilt-Ridden Wife', '', 'Female', 'Wife', '{"Desire":35,"Restraint":85,"Dominance":30,"Loyalty":85,"SelfRespect":55}', '{"DiscoveryCaution":85,"Exhibitionism":5,"EmotionalEngagement":60,"PostEncounterGuilt":95,"BoundaryFirmness":90,"SeductionReceptivity":15}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-caring', 'Caring / Supportive Husband', '', 'Male', 'Husband', '{"Desire":50,"Restraint":60,"Dominance":25,"Loyalty":90,"SelfRespect":45}', '{"Awareness":60,"Acceptance":55,"Voyeurism":10,"Participation":15,"Encouragement":25,"RiskTolerance":35,"Attentiveness":85,"IntimacyAvailability":75}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-controlling', 'Controlling Husband', '', 'Male', 'Husband', '{"Desire":45,"Restraint":50,"Dominance":90,"Loyalty":50,"SelfRespect":70}', '{"Awareness":60,"Acceptance":25,"Voyeurism":20,"Participation":15,"Encouragement":10,"RiskTolerance":30,"Attentiveness":20,"IntimacyAvailability":25}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-young', 'Young / Inexperienced Husband', '', 'Male', 'Husband', '{"Desire":60,"Restraint":45,"Dominance":40,"Loyalty":55,"SelfRespect":35}', '{"Awareness":35,"Acceptance":30,"Voyeurism":10,"Participation":10,"Encouragement":15,"RiskTolerance":40,"Attentiveness":35,"IntimacyAvailability":45}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-resentful', 'Resentful / Bitter Husband', '', 'Male', 'Husband', '{"Desire":35,"Restraint":65,"Dominance":85,"Loyalty":20,"SelfRespect":80}', '{"Awareness":60,"Acceptance":10,"Voyeurism":5,"Participation":5,"Encouragement":5,"RiskTolerance":25,"Attentiveness":10,"IntimacyAvailability":10}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-workaholic', 'Workaholic Husband', '', 'Male', 'Husband', '{"Desire":40,"Restraint":60,"Dominance":30,"Loyalty":40,"SelfRespect":55}', '{"Awareness":30,"Acceptance":40,"Voyeurism":15,"Participation":10,"Encouragement":10,"RiskTolerance":35,"Attentiveness":20,"IntimacyAvailability":15}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-oblivious', 'Oblivious / Inattentive Husband', '', 'Male', 'Husband', '{"Desire":35,"Restraint":65,"Dominance":20,"Loyalty":25,"SelfRespect":55}', '{"Awareness":10,"Acceptance":15,"Voyeurism":5,"Participation":0,"Encouragement":5,"RiskTolerance":10,"Attentiveness":15,"IntimacyAvailability":20}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-fantasy', 'Fantasy-Driven / Hotwife Husband', '', 'Male', 'Husband', '{"Desire":80,"Restraint":35,"Dominance":40,"Loyalty":65,"SelfRespect":55}', '{"Awareness":65,"Acceptance":95,"Voyeurism":90,"Participation":70,"Encouragement":80,"RiskTolerance":65,"Attentiveness":60,"IntimacyAvailability":50}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-h-suspicious', 'Suspicious Husband', '', 'Male', 'Husband', '{"Desire":30,"Restraint":55,"Dominance":80,"Loyalty":40,"SelfRespect":55}', '{"Awareness":45,"Acceptance":20,"Voyeurism":25,"Participation":0,"Encouragement":5,"RiskTolerance":20,"Attentiveness":25,"IntimacyAvailability":30}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-charmer', 'The Charmer', '', 'Male', 'OtherMan', '{"Desire":60,"Restraint":50,"Dominance":55,"Loyalty":40,"SelfRespect":60}', '{"HusbandAwareness":40,"MarriageContextUse":70,"DiscoveryRisk":55,"PersistencePastLimits":50}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-bull', 'The Bull', '', 'Male', 'OtherMan', '{"Desire":80,"Restraint":25,"Dominance":90,"Loyalty":35,"SelfRespect":70}', '{"HusbandAwareness":25,"MarriageContextUse":45,"DiscoveryRisk":70,"PersistencePastLimits":65}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-cocky', 'The Confident Cocky Guy', '', 'Male', 'OtherMan', '{"Desire":70,"Restraint":35,"Dominance":85,"Loyalty":40,"SelfRespect":80}', '{"HusbandAwareness":30,"MarriageContextUse":40,"DiscoveryRisk":65,"PersistencePastLimits":60}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-rival', 'The Rival', '', 'Male', 'OtherMan', '{"Desire":65,"Restraint":40,"Dominance":75,"Loyalty":30,"SelfRespect":60}', '{"HusbandAwareness":35,"MarriageContextUse":80,"DiscoveryRisk":60,"PersistencePastLimits":70}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-niceguy', 'The Nice Guy', '', 'Male', 'OtherMan', '{"Desire":45,"Restraint":70,"Dominance":30,"Loyalty":70,"SelfRespect":45}', '{"HusbandAwareness":50,"MarriageContextUse":20,"DiscoveryRisk":30,"PersistencePastLimits":40}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-needy', 'The Vulnerable / Needy Guy', '', 'Male', 'OtherMan', '{"Desire":40,"Restraint":55,"Dominance":25,"Loyalty":60,"SelfRespect":30}', '{"HusbandAwareness":55,"MarriageContextUse":30,"DiscoveryRisk":25,"PersistencePastLimits":55}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-experienced', 'The Experienced Older Man', '', 'Male', 'OtherMan', '{"Desire":55,"Restraint":65,"Dominance":60,"Loyalty":55,"SelfRespect":75}', '{"HusbandAwareness":60,"MarriageContextUse":50,"DiscoveryRisk":45,"PersistencePastLimits":50}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-youngegger', 'The Young Eager Guy', '', 'Male', 'OtherMan', '{"Desire":75,"Restraint":30,"Dominance":45,"Loyalty":50,"SelfRespect":40}', '{"HusbandAwareness":35,"MarriageContextUse":25,"DiscoveryRisk":60,"PersistencePastLimits":60}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('seed-o-nerd', 'The Nerd', '', 'Male', 'OtherMan', '{"Desire":35,"Restraint":70,"Dominance":20,"Loyalty":65,"SelfRespect":35}', '{"HusbandAwareness":55,"MarriageContextUse":15,"DiscoveryRisk":20,"PersistencePastLimits":45}', '', 0, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
            """);

        await ExecuteAsync(connection, """
            INSERT INTO RPThemes (Id, NarrativeGateProfileId, Label, Description, Category, Weight, IsEnabled, CreatedUtc, UpdatedUtc)
            VALUES
            ('theme-a', NULL, 'Theme A', '', 'general', 1, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z'),
            ('theme-b', NULL, 'Theme B', '', 'general', 1, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
            """);

        await ExecuteAsync(connection, """
            INSERT INTO RPThemeSemanticEventMappings (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, Description, SortOrder)
            VALUES ('evtmap-1', 'theme-a', 'near-discovery', 'increase', 1, 0, 1, 'reason', '', 'A near miss with discovery.', 0);
            """);

        await ExecuteAsync(connection, """
            INSERT INTO RPThemeSemanticStatMappings (Id, ThemeId, EventId, TargetStat, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, SortOrder)
            VALUES
            ('statmap-1', 'theme-a', 'near-discovery', 'Loyalty', 'decrease', 2, 0, 1, 'reason', '', 0),
            ('statmap-2', 'theme-b', 'near-discovery', 'Tension', 'increase', 1, 0, 1, 'reason', '', 0);
            """);

        // The CharacterDefinition converter reads the scenario row's own Characters[] to carry each cast member's
        // authored description, physical attributes, and base stats; the ScenarioSetup converter reads the same row's
        // character roles and its single authored opening. This is the same row shape the dev DB stores.
        await ExecuteAsync(connection, """
            INSERT INTO Scenarios (Id, Name, PayloadJson, UpdatedUtc)
            VALUES (
                'a3f6e87d-a6b0-4161-9888-efec7db35039',
                'The Party',
                '{"Id":"a3f6e87d-a6b0-4161-9888-efec7db35039","Name":"The Party","OpeningGuidanceText":"Introduce the characters and the situation; state the marriage as it currently is.","Characters":[{"Id":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","Name":"Becky","Role":"Wife","TemplateId":"de351eb3-69d3-421a-a762-79ae8ee183ed","Description":"The wife.","PhysicalAttributes":{},"BaseStats":{"Desire":40,"Restraint":85,"Dominance":45,"Loyalty":95,"SelfRespect":80}},{"Id":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","Name":"Dean","Role":"OtherMan","TemplateId":"a4894571-2513-4063-9e16-ef8c4f8134ed","Description":"The other man.","PhysicalAttributes":{},"BaseStats":{"Desire":70,"Restraint":85,"Dominance":90,"Loyalty":15,"SelfRespect":90}},{"Id":"e5043e83-e414-4ced-9f79-239623df0ab3","Name":"Ken","Role":"Husband","TemplateId":"51923303-fe6a-4e65-a657-bfa1b5995f71","Description":"The husband.","PhysicalAttributes":{},"BaseStats":{"Desire":80,"Restraint":35,"Dominance":55,"Loyalty":65,"SelfRespect":50}}],"Locations":[{"Id":"92ae907b-2411-436f-ae99-7637dfefe4ec","Name":"The Den — Other Man''s Overnight Room","Description":"A ground-floor den off the back hall, made up as the other man''s overnight room."},{"Id":"f3d6db69-2ee8-4cf3-938d-f0684e146029","Name":"Bunkie''s — Tiny Cabins on the Property","Description":"Three small sleeping cabins in a row along the tree line behind the house."}],"Openings":[{"Id":"991d04ca-94f1-4c96-8c70-d82f8da04e80","Title":"Arrival","Text":"The husband and wife have just arrived at the party house. They are in the upstairs guest room putting their things away. It is still early; the party has not started yet.","LocationId":null}]}',
                '2026-11-03T00:00:00Z');
            """);

        // ConvertRunner converts EVERY registered scenario, so the fixture must carry the Campground Intimacy row
        // too: its three scenario characters, the nine authored locations, the one opening, and the plot/setting
        // the ScenarioSetup conversion derives the premise from. Without it the run correctly fails fast with
        // DRAMA-CFG-002 (see CharacterDefinitionConverterTests.MissingScenarioRow_...).
        await SeedCampgroundScenarioAsync(connection);

        // The whole-pack run also converts the nine deduplicated theme families, which read their legacy rows and
        // five phase-guidance rows. Each converter test seeds only the tables it needs; the whole-pack fixture needs
        // every required source row, or the conversion fails by name (ThemeStorylet: source theme ... was not found).
        await SeedThemeConversionSourcesAsync(connection);
    }

    /// <summary>
    /// Seeds one <c>RPThemeSemanticStatMappings</c> row for every semantic event the agenda beats enact. The
    /// <c>AgendaStoryletConverter</c> derives each beat's CEL from those rows, so the whole-pack conversion fixture must
    /// carry them exactly as the dev database does; the per-converter tests that assert a single FactType keep using
    /// <see cref="SeedAsync"/> alone.
    /// </summary>
    public async Task SeedAgendaSemanticMappingsAsync()
    {
        await using var connection = OpenConnection();
        await connection.OpenAsync();

        var rows = new (string EventId, string TargetStat, string Direction)[]
        {
            ("otherman-charmer", "Loyalty", "decrease"),
            ("loyalty-reaffirmed", "Loyalty", "increase"),
            ("tension-spike", "Tension", "increase"),
            ("focus-shift", "Desire", "increase"),
            ("sexual-release", "Desire", "decrease"),
            ("desire-spoken", "Desire", "increase"),
            ("lying-to-husband", "Loyalty", "decrease"),
            ("wife-desire-others", "Desire", "increase"),
            ("shared-pleasure", "Desire", "increase"),
            ("guilt-suppressed", "Loyalty", "decrease"),
            ("husband-attentive", "Loyalty", "increase"),
            ("secret-voyeur-watch", "Desire", "increase"),
            ("boundary-asserted", "SelfRespect", "increase"),
            ("otherman-confidante", "Loyalty", "decrease"),
            ("seduction-push", "Desire", "increase"),
            ("emotional-surrender", "Desire", "increase"),
        };

        var index = 0;
        foreach (var (eventId, targetStat, direction) in rows)
        {
            index++;
            await ExecuteAsync(connection, $"""
                INSERT INTO RPThemeSemanticStatMappings (Id, ThemeId, EventId, TargetStat, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, SortOrder)
                VALUES ('agenda-statmap-{index}', 'theme-a', '{eventId}', '{targetStat}', '{direction}', 1, 0, 1, 'reason', '', 0);
                """);
        }

        // near-discovery already carries its two rows in SeedAsync (Loyalty decrease, Tension increase).
    }

    /// <summary>
    /// Seeds the legacy theme rows the CP-4 theme conversion reads: each registered family's source theme (enabled)
    /// and its five phase-guidance rows. The text is authored to survive <see cref="ThemeConceptText"/>'s filter (no
    /// phase/turn/stage vocabulary), so every stage yields at least one contract clause.
    /// </summary>
    private static async Task SeedThemeConversionSourcesAsync(SqliteConnection connection)
    {
        var phases = new (string Phase, string Guidance)[]
        {
            ("BuildUp", "She notices him watching and lets the moment stretch a little longer."),
            ("Committed", "His hand rests at her back, easy and deliberate, and neither of them moves away."),
            ("Approaching", "The room narrows to the two of them and the heat between them."),
            ("Climax", "She lets the silence do the work and does not look away."),
            ("Reset", "The ordinary room comes back into focus and she smooths her dress."),
        };

        foreach (var spec in ThemeConversionCatalog.All)
        {
            await using (var theme = connection.CreateCommand())
            {
                theme.CommandText = """
                    INSERT INTO RPThemes (Id, NarrativeGateProfileId, Label, Description, Category, Weight, IsEnabled, CreatedUtc, UpdatedUtc)
                    VALUES ($id, NULL, $label, $description, 'general', 1, 1, '2026-11-03T00:00:00Z', '2026-11-03T00:00:00Z');
                    """;
                theme.Parameters.AddWithValue("$id", spec.SourceThemeId);
                theme.Parameters.AddWithValue("$label", spec.Label);
                theme.Parameters.AddWithValue("$description", spec.Description);
                await theme.ExecuteNonQueryAsync();
            }

            foreach (var (phase, guidance) in phases)
            {
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    INSERT INTO RPThemePhaseGuidance (Id, ThemeId, Phase, GuidanceText, DirectiveText)
                    VALUES ($id, $themeId, $phase, $guidance, $guidance);
                    """;
                command.Parameters.AddWithValue("$id", spec.SourceThemeId + ":" + phase);
                command.Parameters.AddWithValue("$themeId", spec.SourceThemeId);
                command.Parameters.AddWithValue("$phase", phase);
                command.Parameters.AddWithValue("$guidance", guidance);
                await command.ExecuteNonQueryAsync();
            }
        }
    }

    /// <summary>
    /// Seeds the Campground Intimacy scenario row (the shape the dev DB stores) for the whole-pack conversion test.
    /// The two park neighbours are generated background cast, so the row authors only the three principal characters.
    /// </summary>
    private static async Task SeedCampgroundScenarioAsync(SqliteConnection connection)
    {
        const string scenarioId = "135a9237-bcc1-45ee-afa1-ff2f14c49e50";
        const string beckyId = "f58f959a-8050-4388-a219-99d2df3446a1";
        const string kenId = "55ed2a0a-e77e-4d5c-aed1-e5aea5d75345";
        const string deanId = "faee1ec0-1cf3-459e-97d2-ad59717c41ba";

        var payloadJson = JsonSerializer.Serialize(new
        {
            Id = scenarioId,
            Name = "Campground Intimacy",
            Description = "The husband and wife are spending time at their trailer trying to make the most of it.",
            OpeningGuidanceText =
                "Introduce the characters and the scenario, grounded in the character profiles and descriptions. "
                + "State the marriage as it currently is: a settled, long-established couple whose sex life is rare.",
            Plot = new
            {
                Title = "Campground Intimacy",
                Description =
                    "Residents of a semi-permanent trailer park community, familiar from shared weekends, holidays, "
                    + "and routine shared activities. How far will people go to create lasting memories before time runs out?",
                Goals = new[] { "Exploring new sexual experiences" },
                Conflicts = new[]
                {
                    "Balancing the duality of mundane married relationship while having new secret and exhilarating experiences",
                    "Being loyal and unsatisfied or unfaithful and fully satisfied like never before",
                },
            },
            Setting = new
            {
                WorldDescription =
                    "A quiet, semi-permanent trailer park community in the peak of mid-summer, with long, slow days "
                    + "and the kind of solitude that makes time feel elastic before other residents arrive.",
                TimeFrame =
                    "Mid-summer, sweltering heat. The couple is staying for an extended vacation of at least two weeks.",
                WorldRules = new[]
                {
                    "Actions must remain plausible for current distance, line-of-sight, and ambient noise.",
                    "Near-miss moments increase tension and force composure recovery; they do not automatically trigger discovery.",
                },
            },
            Characters = new object[]
            {
                    // E1 (2026-12-01): Sam is a proper Party character, so the converter's Party specs include him.
                    new
                    {
                        Id = "28d673b0-88ce-4932-a99e-65c5b4957412",
                        Name = "Sam",
                        Role = "OtherMan",
                        TemplateId = "4684be8f-73d4-4599-bd9b-3369eddba7d3",
                        Description = "Sam's authored description.",
                    },
                new
                {
                    Id = beckyId,
                    Name = "Becky",
                    Role = "Wife",
                    Description =
                        "She is a good person who is loving and compassionate, almost to a fault. Her sex life with Ken "
                        + "is only a few times a year, and she has never truly been satisfied by him.",
                    TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed",
                    PhysicalAttributes = new { Age = "50", EyeColour = "Blue" },
                    BaseStats = new { Desire = 40, Restraint = 85, Dominance = 45, Loyalty = 95, SelfRespect = 80 },
                },
                new
                {
                    Id = kenId,
                    Name = "Ken",
                    Role = "Husband",
                    Description =
                        "A nice guy who is quiet and reserved. He has become complacent and comfortable with his life, "
                        + "and he and Becky have sex only a few times a year.",
                    TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71",
                    PhysicalAttributes = new { Age = "51", EyeColour = "Blue" },
                    BaseStats = new { Desire = 80, Restraint = 35, Dominance = 55, Loyalty = 65, SelfRespect = 50 },
                },
                new
                {
                    Id = deanId,
                    Name = "Dean",
                    Role = "OtherMan",
                    Description =
                        "He is confident and flirtatious, enjoying the thrill of the chase. He tests boundaries with "
                        + "humour and subtle touches, and backs off and changes tactics when he meets resistance.",
                    TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed",
                    PhysicalAttributes = new { Age = "45", EyeColour = "Green" },
                    BaseStats = new { Desire = 70, Restraint = 85, Dominance = 90, Loyalty = 15, SelfRespect = 90 },
                },
            },
            Locations = new object[]
            {
                new
                {
                    Id = "474f618a-b2b5-4d03-9adc-086fb87b9221",
                    Name = "Hiking Trails — Secluded Rest Shelter",
                    Description = "A low wooden rest shelter in a clearing half a mile down a narrow spur trail.",
                },
                new
                {
                    Id = "c93ac681-3530-4216-a5de-f04546cb5a28",
                    Name = "Husband and Wife Trailer",
                    Description = "A single-wide trailer with thin walls and a rattling window unit, facing the other trailer.",
                },
                new
                {
                    Id = "5d7e2ecb-c6d3-4e07-84e7-ef9871973e53",
                    Name = "The Other Man's Trailer — Private Ground-Level Space",
                    Description = "A single-wide trailer directly opposite the husband and wife's, across open grass.",
                },
                new
                {
                    Id = "0009064f-4678-47e3-be9c-57354398685f",
                    Name = "Bathroom — Older Building",
                    Description = "An older single-storey bathhouse of painted concrete block at the trailhead.",
                },
                new
                {
                    Id = "47a84ff1-1dc9-460e-a536-114afb0eac74",
                    Name = "Communal Shower Building",
                    Description = "A long concrete-block shower block of pale grey-green with a propped-open door.",
                },
                new
                {
                    Id = "f62ef93dba6b7d550f80cb50af99691a",
                    Name = "The Beach",
                    Description = "A small crescent of pale sand at the edge of the campground, backed by the woods.",
                },
                new
                {
                    Id = "f2895a25a3d890d6cb03381a3908385b",
                    Name = "Maintenance Shed",
                    Description = "A weathered gray gabled shed screened by trees between the two trailers.",
                },
                new
                {
                    Id = "d17ebfb57bffa2233b91b0403331a367",
                    Name = "Communal Fire Pit",
                    Description = "A stone fire ring ringed by log benches in a side clearing west of the showers.",
                },
                new
                {
                    Id = "839dfcb797c0f798776df658dd77f088",
                    Name = "Activity Area",
                    Description = "The open mown lawn just west of the shower, with a volleyball net and horseshoe pits.",
                },
            },
            Openings = new[]
            {
                new
                {
                    Id = "b2c8d1e5-9a3f-4e7c-b1d4-8f6a2c0e9d3b",
                    Title = (string?)null,
                    Text =
                        "Mid-summer heat blankets the campground in a heavy, drowsy stillness. Ken and Becky have "
                        + "already been here for several days, with at least another week stretching ahead.",
                    LocationId = (string?)null,
                },
            },
        });

        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO Scenarios (Id, Name, PayloadJson, UpdatedUtc) VALUES ($id, $name, $payload, $now);";
        command.Parameters.AddWithValue("$id", scenarioId);
        command.Parameters.AddWithValue("$name", "Campground Intimacy");
        command.Parameters.AddWithValue("$payload", payloadJson);
        command.Parameters.AddWithValue("$now", "2026-11-03T00:00:00Z");
        await command.ExecuteNonQueryAsync();
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    public ValueTask DisposeAsync()
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            try
            {
                if (File.Exists(DbPath + suffix))
                {
                    File.Delete(DbPath + suffix);
                }
            }
            catch
            {
            }
        }

        return ValueTask.CompletedTask;
    }
}
