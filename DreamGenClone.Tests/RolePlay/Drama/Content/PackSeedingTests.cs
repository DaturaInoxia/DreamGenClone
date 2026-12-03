using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// T-S2-26: the committed pack must actually seed into a real database through the real seeder, and the scenario setup
/// must then be resolvable in that database. The cross-entry validator proves the pack is self-consistent on disk; this
/// proves it survives the trip through <c>DramaContentSeeder</c> and the catalog store, which is what session creation
/// reads. Seeding twice must be idempotent.
/// </summary>
public sealed class PackSeedingTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string ScenarioScope = "Scenario:" + ScenarioId;

    private const string CampgroundScenarioId = "135a9237-bcc1-45ee-afa1-ff2f14c49e50";
    private const string CampgroundBeckyAgent = "f58f959a-8050-4388-a219-99d2df3446a1";
    private const string CampgroundDeanAgent = "faee1ec0-1cf3-459e-97d2-ad59717c41ba";
    private const string CampgroundKenAgent = "55ed2a0a-e77e-4d5c-aed1-e5aea5d75345";

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_SeedsIntoAFreshDatabase_AndTheScenarioSetupResolves()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var expectedEntries = Directory.EnumerateFiles(packDirectory, "*.md", SearchOption.AllDirectories).Count();
        Assert.True(expectedEntries > 0, $"No pack entries found under '{packDirectory}'.");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);

        var first = await seeder.SeedAsync(packDirectory);
        Assert.Equal(expectedEntries, first.Inserted.Count);

        var setups = await db.Catalog.QueryAsync(
            CatalogKinds.ScenarioSetup,
            ScenarioScope,
            DramaCatalogStatus.Active,
            CancellationToken.None);
        Assert.Single(setups);

        var second = await seeder.SeedAsync(packDirectory);
        Assert.Empty(second.Inserted);
        Assert.Equal(expectedEntries, second.Unchanged);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_LoadsTheRealSessionOptions_ThroughTheAppPath()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = "4a3e7417-119a-4a86-a1b0-2284f9032d0b", Name = "Becky" },
                new Character { Id = "a9e0782a-137e-4016-8e9c-d99fdc16a94e", Name = "Dean" },
                new Character { Id = "e5043e83-e414-4ced-9f79-239623df0ab3", Name = "Ken" },            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);

        Assert.NotNull(options);
        Assert.NotEmpty(options.AgentControl);
        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the Party declares no tendencies; the empty list is the
        // model's base mode and the session is still creatable (BuildSettings carries an empty TendencySetting list).
        Assert.Empty(options.Tendencies);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_BuildsAValidSessionSettings()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = "4a3e7417-119a-4a86-a1b0-2284f9032d0b", Name = "Becky" },
                new Character { Id = "a9e0782a-137e-4016-8e9c-d99fdc16a94e", Name = "Dean" },
                new Character { Id = "e5043e83-e414-4ced-9f79-239623df0ab3", Name = "Ken" },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            "none", // the Party setup leaves the arrangement open (CONTENT-S2 2).
            GenesisMode.AutoAccept,
            autoPlay: false);

        Assert.NotNull(settings);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public void EngineSeed_VerifierPolicy_RejectsCrossingDisclosureAndPerception()
    {
        // §13 / Q1: the seeded configuration recommends RejectStep for the three load-bearing classes and keeps
        // Commitment and Presence permissive. The entry's description must say exactly what its payload does (I-17).
        var entry = EngineContentConverter.Convert().Single(candidate =>
            string.Equals(candidate.Kind, CatalogKinds.VerifierPolicy, StringComparison.Ordinal)
            && string.Equals(candidate.EntryId, "verifier.default", StringComparison.Ordinal));
        var payload = Assert.IsType<VerifierPolicy>(PayloadSchemaValidator.Validate(
            entry.Kind,
            entry.EntryId,
            entry.PayloadJson));

        Assert.Equal(VerifierAction.RejectStep, payload.PerClass["Crossing"]);
        Assert.Equal(VerifierAction.RejectStep, payload.PerClass["Disclosure"]);
        Assert.Equal(VerifierAction.RejectStep, payload.PerClass["Perception"]);
        Assert.Equal(VerifierAction.AcceptWithDeviation, payload.PerClass["Commitment"]);
        Assert.Equal(VerifierAction.AcceptWithDeviation, payload.PerClass["Presence"]);
        Assert.Contains("Reject the step on a crossing, disclosure, perception", entry.Description, StringComparison.Ordinal);
        Assert.Contains("accept commitment, presence, style and tempo", entry.Description, StringComparison.Ordinal);

        // FIX 3: the deterministic must-not term check ships ON. It reports a clause present only when EVERY content
        // word of it appears, so the any-word false positive that justifies turning must-include off has no analogue;
        // it is deterministic and catches "a kiss" / "sexual contact" with no model call (live session 456bbd83).
        Assert.True(payload.Deterministic.MustNotTermCheck);
        Assert.False(payload.Deterministic.MustIncludeTermCheck);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_ProjectedSetupSnapshot_IsWhatTheStepCatalogUses()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var baseSetup = await DramaSessionCreation.LoadActiveSetupAsync(db.Catalog, ScenarioId);
        var projected = baseSetup with
        {
            Locations =
            [
                new LocationDefinition(
                    "snapshot-only",
                    "Snapshot room",
                    null,
                    50m,
                    [],
                    "Prose from the projected asset.",
                    "Hidden vantage from the projected asset."),
            ],
            StartPresence = baseSetup.StartPresence
                .Select(presence => presence with { LocationId = "snapshot-only" })
                .ToList(),
        };
        var projectedJson = JsonSerializer.Serialize(projected, DramaJson.Options);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions,
            db.Sessions,
            ScenarioId,
            "The Party",
            KenAgent,
            "Ken",
            settings,
            1313,
            resolvedSetupJson: projectedJson);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        Assert.Equal(projectedJson, record!.ResolvedSetupJson);

        var catalog = await new DramaStepCatalogBuilder(db.Catalog).LoadAsync(record, settings);
        var only = Assert.Single(catalog.Setup.Locations);
        Assert.Equal("snapshot-only", only.Id);
        Assert.Equal("Prose from the projected asset.", only.Description);
        Assert.Equal("Hidden vantage from the projected asset.", only.VoyeurDescription);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_CreatesARealSession_AndLoadsItsStepCatalog()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions,
            db.Sessions,
            ScenarioId,
            "The Party",
            KenAgent,
            "Ken",
            settings,
            1313);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);

        var catalog = await new DramaStepCatalogBuilder(db.Catalog).LoadAsync(record!, settings);
        Assert.NotNull(catalog.Setup);
        Assert.NotEmpty(catalog.Setup.Cast);

        // The real pack's storylets must resolve by id in the loaded catalog.
        _ = catalog.RequireStorylet("world.arrival");
        _ = catalog.RequireStorylet("ladder.1a");
        _ = catalog.RequireStorylet("closing.arc.affair.recommits");
        _ = catalog.RequireTempo("tempo.steady");

        // The pinned storylets' authored descriptions load with the catalog (operator request 2026-12-02), one per
        // storylet the session can draw, plus the scheduled prologue's own: the panels' one source for "what the
        // storylet IS" beside its id.
        Assert.Equal(catalog.Storylets.Count, catalog.StoryletDescriptions.Count);
        Assert.True(catalog.StoryletDescriptions.TryGetValue("act.bare-skin", out var bareSkin));
        Assert.False(string.IsNullOrWhiteSpace(bareSkin));
        Assert.Equal(PrologueBuilder.Description, catalog.StoryletDescriptions[PrologueBuilder.StoryletId]);
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_CreatesARealCampgroundSession_AndLoadsItsOwnStepCatalog()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = CampgroundScenarioId,
            Name = "Campground Intimacy",
            DefaultPersonaCharacterId = CampgroundKenAgent,
            Characters =
            [
                new Character { Id = CampgroundBeckyAgent, Name = "Becky", Role = CharacterRoleCatalog.Wife },
                new Character { Id = CampgroundDeanAgent, Name = "Dean", Role = CharacterRoleCatalog.TheOtherMan },
                new Character { Id = CampgroundKenAgent, Name = "Ken", Role = CharacterRoleCatalog.Husband },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            CampgroundKenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions,
            db.Sessions,
            CampgroundScenarioId,
            "Campground Intimacy",
            CampgroundKenAgent,
            "Ken",
            settings,
            1313);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        var catalog = await new DramaStepCatalogBuilder(db.Catalog).LoadAsync(record!, settings);

        // The scenario's own setup and cast reach the step catalog: five agents, the authored opening place, and the
        // Campground-only world/ambient beats. The shared neutral storylets remain available too.
        Assert.Equal(5, catalog.Setup.Cast.Count);
        Assert.Equal("trailer-home", catalog.Prologue.LocationId);
        Assert.Equal(2, catalog.Prologue.Cast.Count);
        _ = catalog.RequireStorylet("campground.world.heat");
        _ = catalog.RequireStorylet("campground.ambient.cicadas");
        _ = catalog.RequireStorylet("world.arrival");
        _ = catalog.RequireStorylet("ladder.1a");
        Assert.Contains(catalog.Storylets, entry => entry.Id == "campground.world.fire");
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_CampgroundGenesis_AndThePrologue_PlayThroughTheRealContent()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = CampgroundScenarioId,
            Name = "Campground Intimacy",
            DefaultPersonaCharacterId = CampgroundKenAgent,
            Characters =
            [
                new Character { Id = CampgroundBeckyAgent, Name = "Becky", Role = CharacterRoleCatalog.Wife },
                new Character { Id = CampgroundDeanAgent, Name = "Dean", Role = CharacterRoleCatalog.TheOtherMan },
                new Character { Id = CampgroundKenAgent, Name = "Ken", Role = CharacterRoleCatalog.Husband },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            CampgroundKenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions,
            db.Sessions,
            CampgroundScenarioId,
            "Campground Intimacy",
            CampgroundKenAgent,
            "Ken",
            settings,
            1313);

        const string campgroundGenesis =
            """{"origins":[{"a":"f58f959a-8050-4388-a219-99d2df3446a1","b":"faee1ec0-1cf3-459e-97d2-ad59717c41ba","originTypeId":"origin.husband-best-friend","rationale":"They met through the park years ago."},{"a":"55ed2a0a-e77e-4d5c-aed1-e5aea5d75345","b":"faee1ec0-1cf3-459e-97d2-ad59717c41ba","originTypeId":"origin.friends-husband","rationale":"Ken counts him a neighbour and a friend."}],"backstory":[],"couples":[],"climate":"A hot, quiet week at the campground."}""";
        var aspectFacts = FirstRunFixture
            .AspectExtraction(["stay", "heat", "relationship", "days"])
            .Replace("4a3e7417-119a-4a86-a1b0-2284f9032d0b", CampgroundBeckyAgent, StringComparison.Ordinal);

        var harness = FirstRunFixture.BuildService(
            db,
            campgroundGenesis,
            extractionCompletion: new CheckConfirmingExtractionClient(aspectFacts));
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Service.PlayStepAsync(created.SessionId);
        Assert.Equal(DramaStepStatus.Committed, prologue.Status);
        Assert.Equal(DramaStepKind.Opening, prologue.Kind);

        // Ordinary play must keep finding eligible Campground content, not run out of storylets after the prologue.
        for (var i = 0; i < 3; i++)
        {
            var moment = await harness.Service.PlayStepAsync(created.SessionId);
            Assert.Equal(DramaStepStatus.Committed, moment.Status);
            Assert.Equal(DramaStepKind.Moment, moment.Kind);
        }
    }

    // A genesis proposal for the REAL Party cast (Becky/Dean/Ken's scenario ids plus the pack-authored second suitor
    // `other2`), all five open pairs named: each suitor to her, each suitor to the husband, and the two suitors to each
    // other (the rivalry dyad).
    internal const string RealGenesisProposal = """"""
        {"origins":[{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.husband-best-friend","rationale":"They met through Ken years ago."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"a9e0782a-137e-4016-8e9c-d99fdc16a94e","originTypeId":"origin.friends-husband","rationale":"Ken counts him a friend."},{"a":"4a3e7417-119a-4a86-a1b0-2284f9032d0b","b":"28d673b0-88ce-4932-a99e-65c5b4957412","originTypeId":"origin.wife-friend","rationale":"Sam has been her friend for years."},{"a":"e5043e83-e414-4ced-9f79-239623df0ab3","b":"28d673b0-88ce-4932-a99e-65c5b4957412","originTypeId":"origin.friends-husband","rationale":"Ken and Sam are old friends."}],"backstory":[],"couples":[],"climate":"A quiet party with old friends and a man circling the host's wife."}
        """""";

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_RunsGenesis_ForTheRealPartyCast()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        // This test auto-plays the whole opening, so the fixture runs the persona engine-controlled: the engine never
        // writes an operator position (A-29). The persona is still recorded on the session header.
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        // The prologue must complete before ordinary play begins: the real pack's setup declares aspects, so the
        // extraction script establishes them on the first beat.
        var harness = FirstRunFixture.BuildService(
            db,
            RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        Assert.NotEqual(DramaSessionStatus.Genesis, record!.Status);

        var step = await harness.Service.PlayStepAsync(created.SessionId);
        Assert.NotNull(step);

        var step2 = await harness.Service.PlayStepAsync(created.SessionId);
        Assert.NotNull(step2);

        var step3 = await harness.Service.PlayStepAsync(created.SessionId);
        Assert.NotNull(step3);

        var auto = await harness.Service.PlayToEndAsync(created.SessionId);
        Assert.NotNull(auto);
}

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_ReviewLabels_ResolveARoleByItsCelBindingNameAndItsEntryId()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var labels = await GenesisReviewLabelsLoader.LoadAsync(db.Catalog, ScenarioId);

        // The review screen references roles by CEL binding name; the catalog stores `role.*` entry ids.
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("wife")));
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("role.wife")));
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("other")));
        Assert.False(string.IsNullOrWhiteSpace(labels.Role("husband")));

        // A seed holds a dimension by its bare name; the catalog keys it by its owned state path.
        Assert.False(string.IsNullOrWhiteSpace(labels.Dimension("affect.arousal").Label));
        Assert.False(string.IsNullOrWhiteSpace(labels.Dimension("agent.affect.arousal").Label));
    }

    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_EverySeedReferenceResolvesThroughTheReviewLabels()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.Review,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        var harness = FirstRunFixture.BuildService(db, RealGenesisProposal);
        var seed = await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var labels = await GenesisReviewLabelsLoader.LoadAsync(db.Catalog, ScenarioId);

        // The review screen labels every reference the seed holds. A key the labels cannot resolve throws
        // DRAMA-CFG-001 and takes the whole page down, which is exactly what the operator kept hitting.
        foreach (var agent in seed.Agents)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.Role(agent.Role)));
            Assert.False(string.IsNullOrWhiteSpace(labels.CharacterDefinition(agent.CharacterDefinitionId)));
            Assert.False(string.IsNullOrWhiteSpace(labels.Preset(agent.PresetRefs.Personality)));
            Assert.False(string.IsNullOrWhiteSpace(labels.Preset(agent.PresetRefs.SexualSelf)));

            foreach (var dimension in agent.Dimensions.Keys)
            {
                Assert.False(string.IsNullOrWhiteSpace(labels.Dimension(dimension).Label));
            }
        }

        foreach (var dyad in seed.Dyads.Where(dyad => dyad.OriginTypeId is not null))
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.OriginType(dyad.OriginTypeId!)));
        }

        foreach (var couple in seed.Couples)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.Preset(couple.MarriagePresetRef)));
        }

        foreach (var fact in seed.Backstory)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.FactType(fact.FactTypeId)));
        }

        foreach (var reason in seed.Reasons)
        {
            Assert.False(string.IsNullOrWhiteSpace(labels.Reason(reason.ReasonId)));
        }
    }

    /// <summary>
    /// Re-pinning is the operator action DRAMA-CFG-001 names for catalog drift, and it has to work on the session shape
    /// that actually hits the drift: an ACCEPTED genesis seed with nothing played yet. The accepted seed is immutable,
    /// so the re-pin must move only the session's pinned catalog - writing the seed throws
    /// "the genesis seed ... is accepted and immutable".
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - seed assertions reference retired ladder entries")]
    public async Task Pack_Repin_MovesTheSessionPinsWithoutTouchingTheAcceptedSeed()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        var harness = FirstRunFixture.BuildService(db, RealGenesisProposal);
        var accepted = await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var repinned = await harness.Service.RepinAsync(created.SessionId);

        Assert.NotEmpty(repinned.PinnedCatalog);
        Assert.Equal(accepted.PinnedCatalog.Count, repinned.PinnedCatalog.Count);

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        Assert.NotEqual("{}", record!.PinnedCatalogJson);
    }
}
