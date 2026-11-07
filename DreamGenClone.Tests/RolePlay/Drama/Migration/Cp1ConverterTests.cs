using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.Persistence;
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

            AssertConverterIsDeterministicAndValid(db, ToneProfileConverter.ConvertAsync, "IntensityRung");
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

            AssertConverterIsDeterministicAndValid(db, StyleProfileConverter.ConvertAsync, "WritingStyle");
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

            AssertConverterIsDeterministicAndValid(db, RoleConverter.ConvertAsync, "RoleDefinition");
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

            AssertConverterIsDeterministicAndValid(db, BoundaryConverter.ConvertAsync, "BoundaryRule");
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

            AssertConverterIsDeterministicAndValid(db, EventTypeConverter.ConvertAsync, "FactType");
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
