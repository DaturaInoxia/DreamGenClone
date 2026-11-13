using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama.Images;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;

namespace DreamGenClone.Tests.RolePlay.Drama.Images;

/// <summary>
/// T-S2-42 / DATA-MODEL 9.3: the image-explicitness port. The legacy implementation must return exactly the phase the
/// image handler read before the port existed; the Drama implementation returns the committed rung's configured
/// <c>imageNarrativePhase</c> and refuses a missing or undeclared value.
/// </summary>
public sealed class SceneImageNarrativeContextTests
{
    private const string SessionId = "session-1";
    private const string StepId = "session-1:step:1:1";
    private const string InteractionId = "drama:session-1:step:1:1:position:becky";

    [Fact]
    public async Task Legacy_ReturnsThePersistedAdaptivePhaseName_Unchanged()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var state = new AdaptiveScenarioState
        {
            SessionId = SessionId,
            CurrentPhase = NarrativePhase.Climax,
        };
        var repository = new RolePlayStateRepository(db.PersistenceOptions);
        await repository.SaveAdaptiveStateAsync(state);

        var context = new LegacySceneImageNarrativeContext(repository);

        Assert.Equal("Climax", await context.GetExplicitnessPhaseNameAsync(SessionId, InteractionId));
    }

    [Fact]
    public async Task Legacy_NoPersistedAdaptiveState_ReturnsTheSessionDefaultPhase()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var context = new LegacySceneImageNarrativeContext(new RolePlayStateRepository(db.PersistenceOptions));

        Assert.Equal(NarrativePhase.Opening.ToString(), await context.GetExplicitnessPhaseNameAsync(SessionId, InteractionId));
    }

    [Fact]
    public async Task Drama_ReturnsTheRungImageNarrativePhase()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var catalog = Catalog("Climax");
        await SaveDramaSessionAsync(db, catalog);
        await AppendStepAsync(db, rung: 4);

        var context = new DramaSceneImageNarrativeContext(db.Sessions, db.Journal, catalog);

        Assert.Equal("Climax", await context.GetExplicitnessPhaseNameAsync(SessionId, InteractionId));
    }

    [Fact]
    public async Task Drama_InvalidPhaseName_FailsWithANamedDiagnostic()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var catalog = Catalog("NotAPhase");
        await SaveDramaSessionAsync(db, catalog);
        await AppendStepAsync(db, rung: 4);

        var context = new DramaSceneImageNarrativeContext(db.Sessions, db.Journal, catalog);

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => context.GetExplicitnessPhaseNameAsync(SessionId, InteractionId));
        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("imageNarrativePhase", ex.Message, StringComparison.Ordinal);
        Assert.Contains("NotAPhase", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Drama_MissingPhaseName_FailsWithANamedDiagnostic()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var catalog = Catalog(string.Empty);
        await SaveDramaSessionAsync(db, catalog);
        await AppendStepAsync(db, rung: 4);

        var context = new DramaSceneImageNarrativeContext(db.Sessions, db.Journal, catalog);

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => context.GetExplicitnessPhaseNameAsync(SessionId, InteractionId));
        Assert.Contains("imageNarrativePhase", ex.Message, StringComparison.Ordinal);
    }

    private static InMemoryDramaCatalogStore Catalog(string phaseName)
    {
        var catalog = new InMemoryDramaCatalogStore();
        catalog.AddPayload(
            CatalogKinds.IntensityRung,
            "rung.4",
            "Global",
            new IntensityRung(
                4,
                "Erotic",
                new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                [],
                [],
                phaseName));
        return catalog;
    }

    private static async Task SaveDramaSessionAsync(DramaTestDb db, InMemoryDramaCatalogStore catalog)
    {
        var now = DateTime.UtcNow;
        var pinned = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal)
        {
            [CatalogKinds.IntensityRung] = new SortedDictionary<string, int>(StringComparer.Ordinal)
            {
                ["rung.4"] = 1,
            },
        };

        await db.Sessions.UpsertSessionAsync(new DramaSessionRecord(
            SessionId,
            "the-party",
            DramaSessionStatus.Running,
            42L,
            JsonSerializer.Serialize(pinned, DramaJson.Options),
            "{}",
            1,
            "hash",
            1,
            null,
            now,
            now));
    }

    private static async Task AppendStepAsync(DramaTestDb db, int rung)
    {
        var now = DateTime.UtcNow;
        var plan = new StepPlan(
            StepId,
            1,
            0,
            10,
            "party.smalltalk",
            1,
            "living-room",
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky" },
            [],
            [],
            rung,
            "tempo.steady",
            []);

        await db.Journal.AppendStepAsync(new DramaStepRecord(
            StepId,
            SessionId,
            1,
            1,
            DramaStepStatus.Committed,
            DramaStepKind.Moment,
            null,
            "{\"kind\":\"Continue\"}",
            JsonSerializer.Serialize(plan, DramaJson.Options),
            null,
            null,
            "[]",
            null,
            null,
            null,
            null,
            0,
            10,
            null,
            "hash",
            null,
            null,
            now), []);
    }
}
