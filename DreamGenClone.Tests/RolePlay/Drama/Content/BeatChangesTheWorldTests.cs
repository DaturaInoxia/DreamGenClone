using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// I-01 (ISSUES.md): the proof that a beat can change the world. The whole catalog used to declare no outcome, so no
/// fact was ever written and no arc could start. This test drives the REAL pack, the REAL orchestrator and the REAL
/// state committer through one beat - <c>wife.seek-attention</c> with a forced pick - and asserts three things the
/// earlier suite never asserted: the committed fact, the dimension movement its FactType carries, and the arc instance
/// the fact starts.
/// <para>
/// Only the LLM is scripted: the render text and the extraction response. That is the external dependency, not the
/// engine, so this does not repeat the mistake P5 names.
/// </para>
/// </summary>
public sealed class BeatChangesTheWorldTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string Evidence = "She lets him see that she wants him";

    private static readonly SortedDictionary<string, object> ColdBindings =
        new(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
            ["husband"] = "ken",
        };

    /// <summary>One cold, ordinary moment: arousal 20, no history, the fixture's declared places and the click dyad.</summary>
    private static readonly Lazy<StateCelView> ColdView = new(() =>
    {
        var state = DramaFixtures.State(
            agents: DramaFixtures.DefaultAgents(),
            dyads: [DramaFixtures.Dyad("becky", "dean"), DramaFixtures.Dyad("dean", "becky")],
            facts: []);
        return DramaFixtures.View(state);
    });

    /// <summary>
    /// THE root-cause test (the three ladder failures of 2026-11-06 all slipped past 797 green tests). It runs the real
    /// pack through the real orchestrator and asserts the three things that were each broken separately: the cast starts
    /// APART, the director's gather beat brings the pair into one room, and the ladder's first rung can then fire and write
    /// the fact the next rung reads. If any link regresses, this fails instead of the operator finding it in live play.
    [Fact(Skip = "D-132: retired-ladder fixture - pins ladder.1a (retired by D-089); the playability proof needs a current-act rewrite")]
    public async Task Playability_DirectorGathersThePairThenTheLadderCanStart()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        // This is a selection/escalation playability run of several ordinary beats; retire the arc recognizers so the
        // state-driven ending (ARCHITECTURE-V2 section 11.12) does not close the night before the ladder rung.
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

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
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        // 1. The cast starts apart - a party as it actually is.
        var start = await harness.Replayer.ReplayToAsync(created.SessionId, 0);
        Assert.NotEqual(start.State.Agents[BeckyAgent].LocationId, start.State.Agents[DeanAgent].LocationId);

        // 1b. Step 1 is the scenario's prologue: it is scheduled, and it establishes rather than advances.
        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status != DramaStepStatus.Failed, prologue.FailureCode + ": " + prologue.FailureMessage);
        Assert.Equal(DramaStepKind.Opening, prologue.Kind);

        // 2. Advance the clock to the gather's window. The agenda beats that need the other man are gated on
        //    together(wife, other) now, so the couple's own beats (they start together) do the clock work.
        var advancePicks = new[] { "wife.couple-time", "husband.check-in", "wife.couple-time", "husband.check-in" };
        foreach (var pick in advancePicks)
        {
            var beat = await harness.Orchestrator.PlayStepAsync(
                new DramaStepRequest(created.SessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), pick));
            Assert.True(beat.Status != DramaStepStatus.Failed, beat.FailureCode + ": " + beat.FailureMessage);
        }

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        var beforeGather = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        Assert.NotEqual(beforeGather.State.Agents[BeckyAgent].LocationId, beforeGather.State.Agents[DeanAgent].LocationId);

        // 3. The DIRECTOR brings them together: world.gather moves the other man and the husband to wherever the wife
        //    is, instead of a hardcoded room.
        var gather = await harness.Orchestrator.PlayStepAsync(
            new DramaStepRequest(created.SessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), "world.gather"));
        Assert.True(gather.Status != DramaStepStatus.Failed, gather.FailureCode + ": " + gather.FailureMessage);

        record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        var afterGather = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        Assert.Equal(afterGather.State.Agents[BeckyAgent].LocationId, afterGather.State.Agents[DeanAgent].LocationId);
        Assert.Equal(afterGather.State.Agents[BeckyAgent].LocationId, afterGather.State.Agents[KenAgent].LocationId);

        // 4. The ladder's first rung is now eligible (together(wife, other)) and writes the fact the next rung reads.
        var rung = await harness.Orchestrator.PlayStepAsync(
            new DramaStepRequest(created.SessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), "ladder.1a"));
        Assert.True(rung.Status != DramaStepStatus.Failed, rung.FailureCode + ": " + rung.FailureMessage);

        record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        var after = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        // Does the render's view actually see the state's facts? This is the PERCEIVED HISTORY the prompt renders.
        var becky = after.State.Agents[BeckyAgent];
        var contract = new BeatContract(
            BeckyAgent, [], [], "stop", "tempo.steady", 2, new WordRange(200, 400), [], [], []);
        var views = ViewBuilder.Build(new ViewRequest(
            after.State,
            [new PositionPlan(BeckyAgent, AgentControl.Engine, contract)],
            [],
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = BeckyAgent },
            [],
            DramaFixtures.Intentions(),
            becky.LocationId!,
            new HistoryWindow(12, 6, new MemoryWindow(1, 4, 2, 400)),
            new SortedDictionary<string, string>(StringComparer.Ordinal), [], DramaFixtures.Setup()));
        Assert.True(
            views[0].PerceivedHistory.Count > 0,
            "perceived history empty: facts=" + after.State.Facts.Count
                + " scene=" + becky.LocationId
                + " stateStep=" + after.State.StepIndex
                + " clock=" + after.State.Clock.Minute
                + " factSteps=" + string.Join("/", after.State.Facts.Select(f => f.StepIndex + "@" + f.ClockMinute + ":" + f.Channel)));
        Assert.Contains(
            after.State.Facts,
            fact => string.Equals(fact.FactTypeId, "intimacy-step", StringComparison.Ordinal)
                && fact.Args.ContainsKey("code")
                && string.Equals(fact.Args["code"]?.ToString(), "1a", StringComparison.Ordinal));
    }

}
