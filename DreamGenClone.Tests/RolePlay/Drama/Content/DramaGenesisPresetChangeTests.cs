using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// FIX-1 acceptance on the REAL pack and the REAL service the review screen calls. The operator path is: create the
/// draft (GEN mode: Review), change the wife's two presets, save (which runs the draft edit and its validation), then
/// accept (which journals step 0). Nothing here edits a stat by hand.
/// </summary>
public sealed class DramaGenesisPresetChangeTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const string Uninhibited = "wife.uninhibited";
    private const string HighLibido = "sexself.high-libido";
    private const string Reserved = "wife.reserved";
    private const string LowLibido = "sexself.low-libido";
    private const string Exhibitionist = "sexself.exhibitionist";

    private readonly ITestOutputHelper _output;

    public DramaGenesisPresetChangeTests(ITestOutputHelper output) => _output = output;

    /// <summary>
    /// B-193 section 2 / operator decision 2026-11-21: a sexual-self preset that shares a dimension with the wife's
    /// personality preset is a legal operator choice. The sexual-self layer owns the value, the save succeeds, and the
    /// seed records that preset as the value's source. Before this rule the four overlapping sexual-self entries could
    /// not be saved with any wife personality (GEN-007, "one source per value").
    /// </summary>
    [Fact]
    public async Task OperatorPath_OverlappingSexualityPreset_SavesWithTheSexualSelfValue()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var session = await CreatePartySessionAsync(db, seed: 20261121L);
        var service = FirstRunFixture.BuildService(db, PackSeedingTests.RealGenesisProposal).Service;

        var draft = await service.CreateGenesisDraftAsync(session.SessionId);
        var saved = await service.EditGenesisDraftAsync(
            session.SessionId,
            WithWifePresets(draft, Reserved, Exhibitionist));
        var wife = RequireAgent(saved, BeckyAgent);

        Assert.Equal(Reserved, wife.PresetRefs.Personality);
        Assert.Equal(Exhibitionist, wife.PresetRefs.SexualSelf);

        // sexself.exhibitionist is 70-90; wife.reserved puts the same disposition at 0-10. The sexual-self layer wins.
        Assert.InRange(wife.Dimensions["disposition.exhibitionism"], 70m, 90m);
        Assert.InRange(wife.Dimensions["sex.libido"], 70m, 90m);
        Assert.Equal(
            Exhibitionist,
            saved.Provenance["agent." + BeckyAgent + ".dimensions.disposition.exhibitionism"].Ref);

        // The accepted step 0 carries the re-derived value, not just the draft.
        await service.AcceptGenesisAsync(session.SessionId);
        var snapshot = await db.Journal.LoadLatestSnapshotAsync(session.SessionId);
        Assert.NotNull(snapshot);
        var state = JsonSerializer.Deserialize<DramaState>(snapshot!.StateJson, DramaJson.Options);
        Assert.NotNull(state);
        Assert.InRange(state!.Agents[BeckyAgent].Dims["disposition.exhibitionism"], 70m, 90m);
    }

    /// <summary>
    /// The reported operator path: the wife moves to <c>wife.uninhibited</c> + <c>sexself.high-libido</c>, the draft is
    /// saved with no stat edits, accepted, and step 0 carries the re-derived profile.
    /// </summary>
    [Fact]
    public async Task OperatorPath_ChangingWifePresets_RederivesStats_SavesAndAccepts()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var session = await CreatePartySessionAsync(db, seed: 20261118L);
        var service = FirstRunFixture.BuildService(db, PackSeedingTests.RealGenesisProposal).Service;

        var draft = await service.CreateGenesisDraftAsync(session.SessionId);
        var before = RequireAgent(draft, BeckyAgent);
        var edited = WithWifePresets(draft, Uninhibited, HighLibido);

        // This is the call SaveEditsAsync makes. Before the preset-change repair the stale 40-60/35-65 values failed
        // GEN-007 here.
        var saved = await service.EditGenesisDraftAsync(session.SessionId, edited);
        var savedWife = RequireAgent(saved, BeckyAgent);
        AssertProfileInRanges(savedWife);

        _output.WriteLine(
            $"BEFORE {before.PresetRefs.Personality} + {before.PresetRefs.SexualSelf}: "
            + $"sex.libido={before.Dimensions["sex.libido"]:0.##}, "
            + $"disposition.conscience={before.Dimensions["disposition.conscience"]:0.##}");
        _output.WriteLine(
            $"AFTER  {savedWife.PresetRefs.Personality} + {savedWife.PresetRefs.SexualSelf}: "
            + $"sex.libido={savedWife.Dimensions["sex.libido"]:0.##}, "
            + $"disposition.conscience={savedWife.Dimensions["disposition.conscience"]:0.##}");

        // The save persisted the same values the review screen will now show.
        var reloaded = await service.GetGenesisDraftAsync(session.SessionId);
        Assert.NotNull(reloaded);
        Assert.Equal(
            JsonSerializer.Serialize(savedWife.Dimensions, DramaJson.Options),
            JsonSerializer.Serialize(RequireAgent(reloaded!, BeckyAgent).Dimensions, DramaJson.Options));

        // The re-derivation ran on its own per-agent stream: visible, replayable evidence in the seed.
        var stream = GenesisProfileRederivation.StreamName(savedWife.PresetRefs, BeckyAgent);
        Assert.Contains(saved.Draws, draw => draw.StreamName == stream);

        // Create a session from that draft: the accept journals step 0 with the new profile.
        await service.AcceptGenesisAsync(session.SessionId);
        var snapshot = await db.Journal.LoadLatestSnapshotAsync(session.SessionId);
        Assert.NotNull(snapshot);
        Assert.Equal(0, snapshot!.StepIndex);
        var state = JsonSerializer.Deserialize<DramaState>(snapshot.StateJson, DramaJson.Options);
        Assert.NotNull(state);

        var stepZeroWife = state!.Agents[BeckyAgent];
        AssertProfileInRanges(savedWife, stepZeroWife.Dims["sex.libido"], stepZeroWife.Dims["disposition.conscience"]);
        _output.WriteLine(
            $"STEP 0 {stepZeroWife.DisplayName}: sex.libido={stepZeroWife.Dims["sex.libido"]:0.##}, "
            + $"disposition.conscience={stepZeroWife.Dims["disposition.conscience"]:0.##}");
    }

    /// <summary>
    /// The live failure reproduced exactly: the draft still carries the OLD preset draw (libido 50 from
    /// <c>sexself.balanced</c>, conscience 95 from <c>wife.devoted</c>) while the selection says uninhibited/high-libido.
    /// The blocking validator rejects it, and the draft edit repairs it instead of surfacing GEN-007.
    /// </summary>
    [Fact]
    public async Task StaleOldDraw_FailsTheBareValidator_ButTheDraftEditRederivesIt()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var session = await CreatePartySessionAsync(db, seed: 1313L);
        var record = await db.Sessions.GetSessionAsync(session.SessionId);
        Assert.NotNull(record);
        var snapshot = await new GenesisCatalogBuilder(db.Catalog)
            .LoadAsync(record!, session.Settings);
        var service = FirstRunFixture.BuildService(db, PackSeedingTests.RealGenesisProposal).Service;

        var draft = await service.CreateGenesisDraftAsync(session.SessionId);
        var staleWife = RequireAgent(draft, BeckyAgent);
        var dimensions = new SortedDictionary<string, decimal>(staleWife.Dimensions, StringComparer.Ordinal)
        {
            ["sex.libido"] = 50m,             // the old sexself.balanced draw
            ["disposition.conscience"] = 95m, // the old wife.devoted draw
        };
        var stale = WithWifePresets(draft, Uninhibited, HighLibido) with
        {
            Agents = draft.Agents
                .Select(agent => agent.AgentId == BeckyAgent
                    ? agent with { PresetRefs = new GenesisPresetRefs(Uninhibited, HighLibido, null), Dimensions = dimensions }
                    : agent)
                .ToList(),
        };

        // The reported failure, before the repair runs.
        var ex = Assert.Throws<DramaConfigurationException>(
            () => GenesisValidator.Validate(snapshot.Input, stale, allowOpenPairs: true));
        Assert.Equal("GEN-007", ex.Code);
        Assert.Contains("outside the preset range", ex.Message, StringComparison.Ordinal);

        // The operator path repairs it and accepts.
        var saved = await service.EditGenesisDraftAsync(session.SessionId, stale);
        var savedWife = RequireAgent(saved, BeckyAgent);
        AssertProfileInRanges(savedWife);
        Assert.NotEqual(50m, savedWife.Dimensions["sex.libido"]);
        Assert.NotEqual(95m, savedWife.Dimensions["disposition.conscience"]);
    }

    /// <summary>
    /// Determinism: the same session seed and the same preset selection reproduce the same stats; a different selection
    /// gives different stats. Three sessions share one seed, so the only difference is the selection.
    /// </summary>
    [Fact]
    public async Task SameSeedAndSelection_IsDeterministic_DifferentSelectionDiffers()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var first = await CreatePartySessionAsync(db, seed: 1313L);
        var second = await CreatePartySessionAsync(db, seed: 1313L);
        var third = await CreatePartySessionAsync(db, seed: 1313L);

        // A fresh harness per session: the genesis client is a one-answer script, and each session's first draft consumes it.
        var firstSaved = await EditWifeAsync(db, first.SessionId, Uninhibited, HighLibido);
        var secondSaved = await EditWifeAsync(db, second.SessionId, Uninhibited, HighLibido);
        var thirdSaved = await EditWifeAsync(db, third.SessionId, Reserved, LowLibido);

        AssertSameDimensions(
            RequireAgent(firstSaved, BeckyAgent),
            RequireAgent(secondSaved, BeckyAgent));

        var wild = RequireAgent(firstSaved, BeckyAgent);
        var reserved = RequireAgent(thirdSaved, BeckyAgent);
        Assert.NotEqual(wild.Dimensions["sex.libido"], reserved.Dimensions["sex.libido"]);
        Assert.NotEqual(
            wild.Dimensions["disposition.impulseControl"],
            reserved.Dimensions["disposition.impulseControl"]);
        Assert.InRange(reserved.Dimensions["sex.libido"], 10m, 30m);
        Assert.InRange(reserved.Dimensions["disposition.conscience"], 80m, 100m);
    }

    private static async Task<GenesisSeed> EditWifeAsync(
        DramaTestDb db,
        string sessionId,
        string personality,
        string sexualSelf)
    {
        var service = FirstRunFixture.BuildService(db, PackSeedingTests.RealGenesisProposal).Service;
        var draft = await service.CreateGenesisDraftAsync(sessionId);
        return await service.EditGenesisDraftAsync(sessionId, WithWifePresets(draft, personality, sexualSelf));
    }

    private static void AssertProfileInRanges(AgentSeed wife)
    {
        AssertProfileInRanges(
            wife,
            wife.Dimensions["sex.libido"],
            wife.Dimensions["disposition.conscience"]);
    }

    private static void AssertProfileInRanges(AgentSeed wife, decimal libido, decimal conscience)
    {
        Assert.Equal(Uninhibited, wife.PresetRefs.Personality);
        Assert.Equal(HighLibido, wife.PresetRefs.SexualSelf);
        Assert.InRange(libido, 70m, 90m);   // sexself.high-libido
        Assert.InRange(conscience, 10m, 85m); // wife.uninhibited
    }

    private static async Task<CreatedPartySession> CreatePartySessionAsync(
        DramaTestDb db,
        long seed,
        IReadOnlyDictionary<string, SessionPresetOverride>? presetOverrides = null)
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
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
            autoPlay: false,
            presetOverrides: presetOverrides);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed);
        return new CreatedPartySession(created.SessionId, settings);
    }

    /// <summary>
    /// B-193 8.2: a preset chosen on the session-creation step is the session's configuration. The genesis draft opens
    /// with that preset already selected and its values re-derived, and step 0 carries them.
    /// </summary>
    [Fact]
    public async Task CreationStepPresets_ReachTheDraftAndStepZero()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [BeckyAgent] = new SessionPresetOverride("wife.uninhibited", "sexself.high-libido"),
        };
        var session = await CreatePartySessionAsync(db, seed: 20261122L, presetOverrides: overrides);
        var service = FirstRunFixture.BuildService(db, PackSeedingTests.RealGenesisProposal).Service;

        var draft = await service.CreateGenesisDraftAsync(session.SessionId);
        var wife = RequireAgent(draft, BeckyAgent);
        Assert.Equal("wife.uninhibited", wife.PresetRefs.Personality);
        Assert.Equal("sexself.high-libido", wife.PresetRefs.SexualSelf);
        Assert.InRange(wife.Dimensions["sex.libido"], 70m, 90m);

        // The accepted step 0 carries the same re-derived value.
        await service.AcceptGenesisAsync(session.SessionId);
        var snapshot = await db.Journal.LoadLatestSnapshotAsync(session.SessionId);
        Assert.NotNull(snapshot);
        var state = JsonSerializer.Deserialize<DramaState>(snapshot!.StateJson, DramaJson.Options);
        Assert.NotNull(state);
        Assert.InRange(state!.Agents[BeckyAgent].Dims["sex.libido"], 70m, 90m);
    }

    [Fact]
    public async Task CreationStepSpeechPin_ReachesTheDraft()
    {
        // D-437 (Â§0 ruling 11, amended 2026-12-18): a per-axis speech pin replaces the drawn baseline on the agent seed
        // and sets the effective profile to the character's standing one, so the review and the accepted seed carry the
        // operator's choice; the pack's Becky authors the standing profile and its warming variant.
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [BeckyAgent] = new SessionPresetOverride(null, null, 2, 2, SpeechAdoration.Praise),
        };
        var db = await DramaTestDb.CreateAsync();
        var session = await CreatePartySessionAsync(db, seed: 20261122L, presetOverrides: overrides);
        var service = FirstRunFixture.BuildService(db, PackSeedingTests.RealGenesisProposal).Service;

        var draft = await service.CreateGenesisDraftAsync(session.SessionId);
        var becky = RequireAgent(draft, BeckyAgent);
        Assert.Equal(2, becky.SpeechVocal);
        Assert.Equal(2, becky.SpeechExplicit);
        Assert.Equal(SpeechAdoration.Praise, becky.SpeechAdoration);
        // The effective profile is the character's standing one (the operator's direct choice supersedes the draw).
        Assert.Equal(new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None), becky.SpeechProfile);
    }

    [Fact]
    public async Task CreationStepHusbandReferencePin_ReachesTheDraft()
    {
        // D-525: the other man's fourth-axis pin reaches the draft and the effective profile stays his standing one.
        var overrides = new SortedDictionary<string, SessionPresetOverride>(StringComparer.Ordinal)
        {
            [DeanAgent] = new SessionPresetOverride(null, null, null, null, null, SpeechHusbandReference.Compare),
        };
        var db = await DramaTestDb.CreateAsync();
        var session = await CreatePartySessionAsync(db, seed: 20261122L, presetOverrides: overrides);
        var service = FirstRunFixture.BuildService(db, PackSeedingTests.RealGenesisProposal).Service;

        var draft = await service.CreateGenesisDraftAsync(session.SessionId);
        var dean = RequireAgent(draft, DeanAgent);

        Assert.Equal(SpeechHusbandReference.Compare, dean.SpeechHusbandReference);
        Assert.Equal(
            new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare),
            dean.SpeechProfile);
    }

    private static GenesisSeed WithWifePresets(GenesisSeed seed, string personality, string sexualSelf)
    {
        return seed with
        {
            Agents = seed.Agents
                .Select(agent => agent.AgentId == BeckyAgent
                    ? agent with { PresetRefs = new GenesisPresetRefs(personality, sexualSelf, null) }
                    : agent)
                .ToList(),
        };
    }

    private static AgentSeed RequireAgent(GenesisSeed seed, string agentId)
        => seed.Agents.Single(agent => string.Equals(agent.AgentId, agentId, StringComparison.Ordinal));

    private static void AssertSameDimensions(AgentSeed expected, AgentSeed actual)
    {
        Assert.Equal(expected.Dimensions.Count, actual.Dimensions.Count);
        foreach (var pair in expected.Dimensions)
        {
            Assert.True(actual.Dimensions.TryGetValue(pair.Key, out var value));
            Assert.Equal(pair.Value, value);
        }
    }

    private sealed record CreatedPartySession(string SessionId, SessionSettings Settings);
}
