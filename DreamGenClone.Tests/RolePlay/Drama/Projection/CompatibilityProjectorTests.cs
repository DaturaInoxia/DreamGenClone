using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Projection;

/// <summary>
/// T-S2-41 / DATA-MODEL section 9: the compatibility projector writes the reader transcript exactly once per committed
/// step, marks a Drama session <c>Completed</c> on its close, and reports a projection failure as a value so the
/// orchestrator blocks the next step.
/// </summary>
public sealed class CompatibilityProjectorTests
{
    private const string SessionId = "session-1";
    private const string StepId = "session-1:step:1:1";
    private const string CloseText = "The room holds its breath while the moment settles between them.";

    [Fact]
    public async Task Project_PlanWithDurableEncounterId_WritesTheReaderTranscript()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var sessions = NewSessionService(db);
        var turns = new RolePlayStateRepository(db.PersistenceOptions);
        await SaveLegacySessionAsync(sessions, RolePlayEngineKind.Drama, RolePlaySessionStatus.InProgress);
        await AppendMomentStepAsync(db, encounterId: EncounterId.ForOpening(1, 1));
        var projector = new CompatibilityProjector(sessions, turns, db.Journal);

        var result = await projector.ProjectAsync(MomentRequest());

        Assert.False(result.Failed);
        var session = await sessions.LoadRolePlaySessionAsync(SessionId);
        Assert.NotNull(session);
        var becky = Assert.Single(session.Interactions, interaction => interaction.ActorName == "Becky");
        Assert.Equal("She smiles.\n\nHis hand brushes hers.\n\n*She wants more.*", becky.Content);
        Assert.Equal(result.TurnId, Assert.Single(await turns.LoadTurnsAsync(SessionId)).TurnId);
    }

    [Fact]
    public async Task Project_Twice_WritesEachInteractionAndTheTurnOnlyOnce()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var sessions = NewSessionService(db);
        var turns = new RolePlayStateRepository(db.PersistenceOptions);
        await SaveLegacySessionAsync(sessions, RolePlayEngineKind.Drama, RolePlaySessionStatus.InProgress);

        await AppendMomentStepAsync(db);
        var projector = new CompatibilityProjector(sessions, turns, db.Journal);
        var request = MomentRequest();

        var first = await projector.ProjectAsync(request);
        var second = await projector.ProjectAsync(request);

        Assert.False(first.Failed);
        Assert.False(second.Failed);
        Assert.Equal(first.TurnId, second.TurnId);

        var session = await sessions.LoadRolePlaySessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(RolePlayEngineKind.Drama, session!.EngineKind);
        Assert.Equal(RolePlaySessionStatus.InProgress, session.Status);
        Assert.Equal(2, session.Interactions.Count);
        Assert.Single(session.Interactions, interaction => interaction.ActorName == "Becky");
        Assert.Single(session.Interactions, interaction => interaction.ActorName == "Summary");

        var becky = Assert.Single(session.Interactions, interaction => interaction.ActorName == "Becky");
        Assert.Equal(InteractionType.Npc, becky.InteractionType);
        Assert.Equal("DramaRender", becky.GeneratedByCommand);
        Assert.Equal("She smiles.\n\nHis hand brushes hers.\n\n*She wants more.*", becky.Content);
        Assert.Equal("deepseek-flash", becky.GeneratedByModelId);
        Assert.Equal("TestProvider", becky.GeneratedByProvider);

        var narrative = Assert.Single(session.Interactions, interaction => interaction.ActorName == "Summary");
        Assert.Equal(InteractionType.System, narrative.InteractionType);
        Assert.Equal("DramaSummary", narrative.GeneratedByCommand);
        Assert.Equal(CloseText, narrative.Content);

        var writtenTurns = await turns.LoadTurnsAsync(SessionId);
        var turn = Assert.Single(writtenTurns);
        Assert.Equal(first.TurnId, turn.TurnId);
        Assert.Equal("DramaStep", turn.TurnKind);
        Assert.Equal("Continue", turn.TriggerSource);
        Assert.Equal("Becky", turn.InitiatedByActorName);
        Assert.Equal(RolePlayTurnStatus.Completed, turn.Status);
        Assert.Equal(2, turn.OutputInteractionIds.Count);

        var step = await db.Journal.LoadStepAsync(SessionId, StepId);
        Assert.NotNull(step);
        Assert.Equal(turn.TurnId, step!.TurnId);
    }

    [Fact]
    public async Task Project_SilentPosition_SkipsItsRowAndStillProjectsTheClose()
    {
        // Live session 94b8af25 step 2: the scene render wrote the beat and one position contributed no public, covert,
        // or private text. That is a silent character, not corruption; projecting an empty row would print a blank
        // paragraph attributed to someone who said nothing.
        await using var db = await DramaTestDb.CreateAsync();
        var sessions = NewSessionService(db);
        var turns = new RolePlayStateRepository(db.PersistenceOptions);
        await SaveLegacySessionAsync(sessions, RolePlayEngineKind.Drama, RolePlaySessionStatus.InProgress);
        await AppendMomentStepAsync(db);

        var projector = new CompatibilityProjector(sessions, turns, db.Journal);
        var request = MomentRequest() with
        {
            Renders = [new RenderRecord("becky", string.Empty, [], string.Empty, ["call-render-1"])],
        };

        var result = await projector.ProjectAsync(request);

        Assert.False(result.Failed);
        var session = await sessions.LoadRolePlaySessionAsync(SessionId);
        Assert.NotNull(session);
        var close = Assert.Single(session!.Interactions);
        Assert.Equal(DramaProjectionIds.CloseInteractionId(StepId), close.Id);
        Assert.DoesNotContain(
            session.Interactions,
            interaction => interaction.Id == DramaProjectionIds.PositionInteractionId(StepId, "becky"));

        var turn = Assert.Single(await turns.LoadTurnsAsync(SessionId));
        Assert.Equal(close.Id, Assert.Single(turn.OutputInteractionIds));
    }

    [Fact]
    public async Task Project_ClosingStep_WritesTheNarrativeCloseAndCompletesTheSession()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var sessions = NewSessionService(db);
        var turns = new RolePlayStateRepository(db.PersistenceOptions);
        await SaveLegacySessionAsync(sessions, RolePlayEngineKind.Drama, RolePlaySessionStatus.InProgress);
        await AppendMomentStepAsync(db, DramaStepKind.Closing);

        var projector = new CompatibilityProjector(sessions, turns, db.Journal);
        var request = MomentRequest() with
        {
            Kind = DramaStepKind.Closing,
            Renders = [],
        };

        var result = await projector.ProjectAsync(request);

        Assert.False(result.Failed);
        var session = await sessions.LoadRolePlaySessionAsync(SessionId);
        Assert.NotNull(session);
        Assert.Equal(RolePlaySessionStatus.Completed, session!.Status);

        var close = Assert.Single(session.Interactions);
        Assert.Equal("Summary", close.ActorName);
        Assert.Equal(InteractionType.System, close.InteractionType);
        Assert.Equal("DramaSummary", close.GeneratedByCommand);
        Assert.Equal(CloseText, close.Content);
        Assert.Equal(DramaProjectionIds.CloseInteractionId(StepId), close.Id);
    }

    [Fact]
    public async Task Project_MissingLegacySession_FailsAndTheNextStepSurfacesTheLegibleError()
    {
        await using var harness = await DramaStepOrchestratorTests.Harness.CreateWithProjectorAsync(
            maxRepairs: 0,
            [SmallTalk()],
            db => new CompatibilityProjector(
                new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance),
                new RolePlayStateRepository(db.PersistenceOptions),
                db.Journal),
            "<public>She holds his gaze across the table and says nothing at all.</public>",
            "{\"violations\":[]}",
            "{\"facts\":[]}",
            CloseText);

        var first = await harness.Orchestrator.PlayStepAsync(SessionId);

        Assert.Equal(DramaStepStatus.Committed, first.Status);
        Assert.True(first.ProjectionFailed);
        Assert.Equal("DRAMA-PRJ-001", first.ProjectionFailureCode);
        Assert.Null(first.ProjectionTurnId);

        var journaled = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
        Assert.Null(journaled.TurnId);

        var session = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(session);
        // The harness starts after the played prologue (step 1), so a failed projection leaves it at 1.
        Assert.Equal(1, session!.ProjectionStepIndex);
        Assert.Equal(2, session.HeadStepIndex);

        // DATA-MODEL 9.4: the lag is drained (the projection is retried), and because the header really is missing the
        // drain reports ONE legible error naming the step and the cause instead of the old generic block. The journal is
        // untouched: the committed step and the session head are exactly what they were.
        var blocked = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(SessionId));
        Assert.Equal("DRAMA-PRJ-001", blocked.Code);
        Assert.Contains("Projection failed at step 2", blocked.Message, StringComparison.Ordinal);
        Assert.Contains("no role-play session header", blocked.Message, StringComparison.Ordinal);
        Assert.Contains("the journal is intact", blocked.Message, StringComparison.Ordinal);

        var unchanged = await harness.Db.Sessions.GetSessionAsync(SessionId);
        Assert.NotNull(unchanged);
        Assert.Equal(2, unchanged!.HeadStepIndex);
        Assert.Equal(1, unchanged.ProjectionStepIndex);
        Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(SessionId));
    }

    [Fact]
    public void SessionsList_RoutesADramaSessionToTheDramaWorkspace()
    {
        var drama = new RolePlaySession { Id = "drama-session", EngineKind = RolePlayEngineKind.Drama };
        var legacy = new RolePlaySession { Id = "legacy-session", EngineKind = RolePlayEngineKind.Legacy };

        Assert.Equal("/drama/session/drama-session", RolePlayRoutes.GetSessionWorkspace(drama));
        Assert.Equal("/roleplay/workspace/legacy-session", RolePlayRoutes.GetSessionWorkspace(legacy));
    }

    [Fact]
    public async Task SessionsList_ReportsTheDramaSessionsCompletedStatus()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var sessions = NewSessionService(db);
        var session = new RolePlaySession
        {
            Id = SessionId,
            Title = "The Party",
            ScenarioId = "the-party",
            EngineKind = RolePlayEngineKind.Drama,
            Status = RolePlaySessionStatus.Completed,
        };
        session.Interactions.Add(new RolePlayInteraction
        {
            Id = DramaProjectionIds.CloseInteractionId(StepId),
            InteractionType = InteractionType.System,
            ActorName = "Summary",
            Content = CloseText,
            GeneratedByCommand = "DramaSummary",
        });
        await sessions.SaveRolePlaySessionAsync(session);

        var items = await sessions.GetSessionsByTypeAsync(SessionService.RolePlaySessionType);

        var item = Assert.Single(items);
        Assert.Equal(nameof(RolePlaySessionStatus.Completed), item.Status);
        Assert.Equal(1, item.InteractionCount);
        Assert.Equal("The Party", item.Title);
    }

    private static ISessionService NewSessionService(DramaTestDb db)
        => new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);

    private static async Task SaveLegacySessionAsync(
        ISessionService sessions,
        RolePlayEngineKind engineKind,
        RolePlaySessionStatus status)
    {
        var session = new RolePlaySession
        {
            Id = SessionId,
            Title = "The Party",
            ScenarioId = "the-party",
            EngineKind = engineKind,
            Status = status,
        };
        await sessions.SaveRolePlaySessionAsync(session);
    }

    private static async Task AppendMomentStepAsync(
        DramaTestDb db, DramaStepKind kind = DramaStepKind.Moment, EncounterId? encounterId = null)
    {
        var now = DateTime.UtcNow;
        var call = new DramaLlmCallRecord(
            "call-render-1",
            SessionId,
            StepId,
            "DramaRender",
            "render:becky",
            1,
            "deepseek-flash",
            "TestProvider",
            "{}",
            "<public>She smiles.</public>",
            null,
            7,
            now,
            null);
        var closeCall = new DramaLlmCallRecord(
            "call-close-1",
            SessionId,
            StepId,
            "DramaNarrativeClose",
            "close",
            1,
            "deepseek-flash",
            "TestProvider",
            "{}",
            CloseText,
            null,
            4,
            now,
            null);

        var step = new DramaStepRecord(
            StepId,
            SessionId,
            1,
            1,
            DramaStepStatus.Committed,
            kind,
            null,
            "{\"kind\":\"Continue\"}",
            JsonSerializer.Serialize(Plan() with { EncounterId = encounterId }, DramaJson.Options),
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
            now);

        await db.Journal.AppendStepAsync(step, [call, closeCall]);
    }

    private static StepPlan Plan()
        => new(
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
            [
                new PositionPlan(
                    "becky",
                    AgentControl.Engine,
                    new BeatContract("becky", [], [], "the beat stops", "tempo.steady", 3, new WordRange(1, 500), [], [], [])),
            ],
            3,
            "tempo.steady",
            []);

    private static DramaProjectionRequest MomentRequest()
        => new(
            SessionId,
            StepId,
            1,
            DramaStepKind.Moment,
            [
                new RenderRecord(
                    "becky",
                    "She smiles.",
                    [new CovertSegment("touch", "His hand brushes hers.")],
                    "She wants more.",
                    ["call-render-1"]),
            ],
            CloseText,
            "living-room",
            "Becky",
            "Continue",
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky" },
            "call-close-1");

    private static StoryletEntry SmallTalk()
        => DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize", "content:flirt"],
            interest: "10");
}
