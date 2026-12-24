using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama.Images;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;
using DreamGenClone.Web.Application.RolePlay.Models;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Projection;

/// <summary>
/// B-170 T-S2-60 / DATA-MODEL 9.1-9.3: the image pipeline contract over a projected Drama session. The compatibility
/// projector is the seam that makes a Drama step look like a legacy turn, so these tests assert the three inputs the
/// scene-image pipeline needs are resolved <b>from the Drama journal and the committed step</b>:
/// <list type="number">
/// <item><see cref="SceneImageTurnResolver"/> resolves the Drama turn (the projected <c>DramaStep</c> turn and both of
/// its interactions, with the close as the <c>Narrative</c> synthesis);</item>
/// <item><see cref="SceneImageBeatAnalysisService"/> builds its input from that turn (the close as the authoritative
/// narrative, the committed position's reader text as supporting evidence);</item>
/// <item>the explicitness phase comes from the committed step's <see cref="IntensityRung.ImageNarrativePhase"/> through
/// <see cref="ISceneImageNarrativeContext"/>, and an undeclared value fails with the named diagnostic.</item>
/// </list>
/// </summary>
public sealed class ImagePipelineContractTests
{
    private const string SessionId = "session-1";
    private const string StepId = "session-1:step:1:1";
    private const string CloseText = "The room holds its breath while the moment settles between them.";
    private const string PublicText = "She holds his gaze across the table and says nothing at all.";
    private const string CovertText = "his hand brushes hers beneath the table";
    private const string PrivateText = "she wants more than the game";

    /// <summary>The rung the committed step was rendered at; the catalog declares a different phase on rung 2.</summary>
    private const int CommittedRung = 4;

    [Fact]
    public async Task SceneImageTurnResolver_ResolvesTheCommittedDramaTurn()
    {
        await using var fixture = await ImagePipelineFixture.CreateAsync("Climax");
        var resolver = new SceneImageTurnResolver(fixture.Turns);

        var fullTurn = await resolver.ResolveAsync(fixture.Session, fixture.PositionInteractionId);

        Assert.NotNull(fullTurn.Turn);
        Assert.Equal("DramaStep", fullTurn.Turn!.TurnKind);
        Assert.Equal("Continue", fullTurn.Turn.TriggerSource);
        Assert.Equal(RolePlayTurnStatus.Completed, fullTurn.Turn.Status);
        Assert.Equal(2, fullTurn.Turn.OutputInteractionIds.Count);

        // DATA-MODEL 9.1: one interaction per position plus the close, both from the committed step.
        Assert.Equal(2, fullTurn.Interactions.Count);
        Assert.Equal(fixture.PositionInteractionId, fullTurn.SelectedInteraction.Id);
        Assert.Equal("Becky", fullTurn.SelectedInteraction.ActorName);

        var narrative = Assert.Single(fullTurn.Interactions, interaction => interaction.ActorName == "Summary");
        Assert.Equal(fixture.CloseInteractionId, narrative.Id);
        Assert.Equal(CloseText, narrative.Content);
        Assert.Equal(fixture.CloseInteractionId, fullTurn.NarrativeInteraction!.Id);

        // Selecting the close resolves the same turn: both projected interactions belong to the one Drama step.
        var fromClose = await resolver.ResolveAsync(fixture.Session, fixture.CloseInteractionId);
        Assert.NotNull(fromClose.Turn);
        Assert.Equal(fullTurn.Turn.TurnId, fromClose.Turn!.TurnId);
        Assert.Equal(fixture.CloseInteractionId, fromClose.SelectedInteraction.Id);
        Assert.Equal(fixture.PositionInteractionId, Assert.Single(
            fromClose.Interactions,
            interaction => interaction.ActorName == "Becky").Id);
    }

    [Fact]
    public async Task BeatAnalysisInput_IsBuiltFromTheDramaTurnsCloseAndPositions()
    {
        await using var fixture = await ImagePipelineFixture.CreateAsync("Climax");
        var fullTurn = await new SceneImageTurnResolver(fixture.Turns)
            .ResolveAsync(fixture.Session, fixture.CloseInteractionId);

        var (system, user) = new SceneImageBeatAnalysisService().BuildMessages(fullTurn, fixture.Session, characters: null);

        // The Drama close is the authoritative synthesis (DATA-MODEL 9.1: ActorName = "Narrative"), and it appears once,
        // before the supporting evidence — the role the legacy Narrative interaction plays.
        Assert.Contains("AUTHORITATIVE NARRATIVE SYNTHESIS:", user, StringComparison.Ordinal);
        Assert.Contains(CloseText, user, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(user, CloseText));
        Assert.True(
            user.IndexOf(CloseText, StringComparison.Ordinal)
                < user.IndexOf("SUPPORTING CHARACTER INTERACTIONS:", StringComparison.Ordinal),
            "the Drama close must be the authoritative narrative, before the supporting interactions.");

        // The committed position's reader text (9.2: public, then covert, then the italic private paragraph) is the
        // supporting evidence, keyed by its projected interaction id.
        Assert.Contains("SUPPORTING CHARACTER INTERACTIONS:", user, StringComparison.Ordinal);
        Assert.Contains("[" + fixture.PositionInteractionId + "] Becky", user, StringComparison.Ordinal);
        Assert.Contains(PublicText, user, StringComparison.Ordinal);
        Assert.Contains(CovertText, user, StringComparison.Ordinal);
        Assert.Contains("*" + PrivateText + "*", user, StringComparison.Ordinal);
        Assert.DoesNotContain(CloseText, SupportingSection(user), StringComparison.Ordinal);

        // The structured-output contract the analysis parses is the same for a Drama turn.
        Assert.Contains("\"schemaVersion\":3", system, StringComparison.Ordinal);
        Assert.Contains("Narrative", system, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BeatAnalysis_RequiresTheDramaCloseAsTheAuthoritativeNarrative()
    {
        await using var fixture = await ImagePipelineFixture.CreateAsync("Climax");
        var fullTurn = await new SceneImageTurnResolver(fixture.Turns)
            .ResolveAsync(fixture.Session, fixture.PositionInteractionId);

        // Without the close there is no authoritative synthesis, so the pipeline refuses the turn instead of quietly
        // analyzing only one position (the legacy fallback is not a legitimate Drama turn).
        var withoutClose = new FullTurnContext
        {
            Turn = fullTurn.Turn,
            Interactions = [fullTurn.SelectedInteraction],
            SelectedInteraction = fullTurn.SelectedInteraction,
            NarrativeInteraction = null,
        };

        var exception = Assert.Throws<InvalidOperationException>(() =>
        {
            _ = new SceneImageBeatAnalysisService().BuildMessages(withoutClose, fixture.Session, characters: null);
        });

        Assert.Contains("Narrative synthesis interaction", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Climax")]
    [InlineData("Approaching")]
    public async Task ExplicitnessPhase_ComesFromTheCommittedStepsRung(string configuredPhase)
    {
        await using var fixture = await ImagePipelineFixture.CreateAsync(configuredPhase);

        // Resolved through the engine-routing port: the Drama session is routed to its rung's phase, never to
        // AdaptiveState (which a Drama session does not have).
        ISceneImageNarrativeContext context = new SceneImageNarrativeContext(
            fixture.Sessions,
            new LegacySceneImageNarrativeContext(fixture.Turns),
            new DramaSceneImageNarrativeContext(fixture.Db.Sessions, fixture.Db.Journal, fixture.Catalog));

        var phase = await context.GetExplicitnessPhaseNameAsync(SessionId, fixture.PositionInteractionId);

        Assert.Equal(configuredPhase, phase);
        // The rung 2 entry declares another phase; the committed step's rung (4) is what the pipeline reads.
        Assert.NotEqual(ImagePipelineFixture.UnusedRungPhase, phase);
        // The image handler parses this name into the legacy enum; an undeclared name would have failed here already.
        Assert.True(SceneImageNarrativePhaseNames.IsDeclaredName(phase));
    }

    [Fact]
    public async Task InvalidPhaseName_FailsWithTheNamedDiagnostic()
    {
        await using var fixture = await ImagePipelineFixture.CreateAsync("NotAPhase");

        ISceneImageNarrativeContext context = new SceneImageNarrativeContext(
            fixture.Sessions,
            new LegacySceneImageNarrativeContext(fixture.Turns),
            new DramaSceneImageNarrativeContext(fixture.Db.Sessions, fixture.Db.Journal, fixture.Catalog));

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => context.GetExplicitnessPhaseNameAsync(SessionId, fixture.PositionInteractionId));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("imageNarrativePhase", exception.Message, StringComparison.Ordinal);
        Assert.Contains("NotAPhase", exception.Message, StringComparison.Ordinal);
        Assert.Contains("rung." + CommittedRung, exception.Message, StringComparison.Ordinal);
    }

    private static string SupportingSection(string userPrompt)
    {
        var marker = "SUPPORTING CHARACTER INTERACTIONS:";
        var index = userPrompt.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(index >= 0, "the beat-analysis prompt has no supporting-interactions section.");
        return userPrompt[index..];
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    /// <summary>
    /// One Drama session projected into the legacy transcript (the projector writes the interactions and the
    /// <c>DramaStep</c> turn), with the committed step's rung pinned in a small in-memory catalog.
    /// </summary>
    private sealed class ImagePipelineFixture : IAsyncDisposable
    {
        internal const string UnusedRungPhase = "Opening";

        private ImagePipelineFixture(
            DramaTestDb db,
            ISessionService sessions,
            RolePlaySession session,
            RolePlayStateRepository turns,
            InMemoryDramaCatalogStore catalog,
            string positionInteractionId,
            string closeInteractionId)
        {
            Db = db;
            Sessions = sessions;
            Session = session;
            Turns = turns;
            Catalog = catalog;
            PositionInteractionId = positionInteractionId;
            CloseInteractionId = closeInteractionId;
        }

        internal DramaTestDb Db { get; }

        internal ISessionService Sessions { get; }

        internal RolePlaySession Session { get; }

        internal RolePlayStateRepository Turns { get; }

        internal InMemoryDramaCatalogStore Catalog { get; }

        internal string PositionInteractionId { get; }

        internal string CloseInteractionId { get; }

        internal static async Task<ImagePipelineFixture> CreateAsync(string committedPhaseName)
        {
            var db = await DramaTestDb.CreateAsync();
            try
            {
                var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
                await sessions.SaveRolePlaySessionAsync(new RolePlaySession
                {
                    Id = SessionId,
                    Title = "The Party",
                    ScenarioId = "the-party",
                    EngineKind = RolePlayEngineKind.Drama,
                    Status = RolePlaySessionStatus.InProgress,
                });

                var catalog = BuildCatalog(committedPhaseName);
                await db.Sessions.UpsertSessionAsync(SessionRecord());
                await AppendCommittedStepAsync(db);

                var turns = new RolePlayStateRepository(db.PersistenceOptions);
                var projector = new CompatibilityProjector(sessions, turns, db.Journal);
                var projection = await projector.ProjectAsync(new DramaProjectionRequest(
                    SessionId,
                    StepId,
                    1,
                    DramaStepKind.Moment,
                    [new RenderRecord("becky", PublicText, [new CovertSegment("touch", CovertText)], PrivateText, ["call-render-1"])],
                    CloseText,
                    DramaFixtures.LivingRoom,
                    "Becky",
                    "Continue",
                    new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "Becky" },
                    "call-close-1"));

                Assert.False(projection.Failed, projection.FailureMessage);
                Assert.NotNull(projection.TurnId);

                var session = await sessions.LoadRolePlaySessionAsync(SessionId);
                Assert.NotNull(session);
                Assert.Equal(RolePlayEngineKind.Drama, session!.EngineKind);

                return new ImagePipelineFixture(
                    db,
                    sessions,
                    session,
                    turns,
                    catalog,
                    DramaProjectionIds.PositionInteractionId(StepId, "becky"),
                    DramaProjectionIds.CloseInteractionId(StepId));
            }
            catch
            {
                await db.DisposeAsync();
                throw;
            }
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();

        /// <summary>Two rungs: the committed step's rung carries the phase under test, rung 2 a different one.</summary>
        private static InMemoryDramaCatalogStore BuildCatalog(string committedPhaseName)
        {
            var catalog = new InMemoryDramaCatalogStore();
            catalog.AddPayload(
                CatalogKinds.IntensityRung,
                "rung.2",
                "Global",
                new IntensityRung(
                    2,
                    "Warm",
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    [],
                    [],
                    UnusedRungPhase,
                    SpeechExplicitnessCeiling: 1));
            catalog.AddPayload(
                CatalogKinds.IntensityRung,
                "rung." + CommittedRung,
                "Global",
                new IntensityRung(
                    CommittedRung,
                    "Erotic",
                    new IntensityDirectives("scene", "prose", "voice", "tone", "focus", "heat"),
                    [],
                    [],
                    committedPhaseName,
                    SpeechExplicitnessCeiling: 2));
            return catalog;
        }

        private static DramaSessionRecord SessionRecord()
        {
            var now = DateTime.UtcNow;
            var pinned = new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal)
            {
                [CatalogKinds.IntensityRung] = new SortedDictionary<string, int>(StringComparer.Ordinal)
                {
                    ["rung.2"] = 1,
                    ["rung." + CommittedRung] = 1,
                },
            };

            return new DramaSessionRecord(
                SessionId,
                "the-party",
                DramaSessionStatus.Running,
                42L,
                JsonSerializer.Serialize(pinned, DramaJson.Options),
                JsonSerializer.Serialize(DramaFixtures.Settings(), DramaJson.Options),
                1,
                "head-hash",
                1,
                null,
                now,
                now);
        }

        /// <summary>One committed Drama step at the rung under test, with the render and close calls it names.</summary>
        private static async Task AppendCommittedStepAsync(DramaTestDb db)
        {
            var now = DateTime.UtcNow;
            var renderCall = new DramaLlmCallRecord(
                "call-render-1",
                SessionId,
                StepId,
                "DramaRender",
                "render:becky",
                1,
                "deepseek-flash",
                "TestProvider",
                "{}",
                "<public>" + PublicText + "</public>",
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
                DramaStepKind.Moment,
                null,
                "{\"kind\":\"Continue\"}",
                JsonSerializer.Serialize(Plan(), DramaJson.Options),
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
                "head-hash",
                null,
                null,
                now);

            await db.Journal.AppendStepAsync(step, [renderCall, closeCall]);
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
                new SortedDictionary<string, string>(StringComparer.Ordinal)
                {
                    ["wife"] = "becky",
                    ["other"] = "dean",
                    ["husband"] = "ken",
                },
                [],
                [
                    new PositionPlan(
                        "becky",
                        AgentControl.Engine,
                        new BeatContract(
                            "becky",
                            [],
                            [],
                            "the beat stops when she looks away",
                            "tempo.steady",
                            CommittedRung,
                            new WordRange(1, 500),
                            [],
                            [],
                            [])),
                ],
                CommittedRung,
                "tempo.steady",
                []);
    }
}
