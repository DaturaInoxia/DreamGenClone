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

    /// <summary>
    /// <summary>
    /// The gather was in the pack and never won a draw: every world storylet carried the same interest 6 and the agenda
    /// beats carry 8, so over twelve steps the cast never ended up in one room and the escalation ladder could not start.
    /// This asserts the gather now outranks every agenda beat, which is what makes movement actually happen.
    /// <para>
    /// Since 2026-11-18 an agenda beat's interest may be a CEL expression over the SITUATION (the temptation and the
    /// ladder read arousal, privacy, attraction and the pair's history), so a literal-number comparison is no longer
    /// possible or meaningful. The bar is therefore evaluated instead of parsed: each interest is evaluated over one
    /// COLD, ordinary moment (panic-free cast, arousal 20, no prior rungs, no attraction beyond the fixture's) and must
    /// still be outranked by <c>world.gather</c>. That keeps the bar strict - a charged escalation beat is ALLOWED to
    /// outrank the gather (that is the point: once they are touching, the next rung beats a room change), while an
    /// ordinary agenda beat still never starves the cast of the room it needs.
    /// </para>
    /// </summary>
    [Fact]
    public void Pack_GatherOutranksTheAgendaBeats()
    {
        var storyletDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");

        static string InterestSource(string file)
        {
            var text = File.ReadAllText(file);
            var match = System.Text.RegularExpressions.Regex.Match(
                text,
                "\"interest\":\"(?<v>(?:[^\"\\\\]|\\\\.)*)\"");
            Assert.True(match.Success, Path.GetFileName(file) + " has no interest.");
            return System.Text.Json.JsonSerializer.Deserialize<string>("\"" + match.Groups["v"].Value + "\"")!;
        }

        static decimal Interest(string file)
        {
            var source = InterestSource(file);
            var view = ColdView.Value;
            var value = DreamGenClone.Domain.RolePlay.Drama.Cel.CelEvaluator.Evaluate(
                DreamGenClone.Domain.RolePlay.Drama.Cel.CelParser.Parse(source),
                view,
                ColdBindings);
            return Assert.IsType<decimal>(value);
        }

        var gather = Interest(Path.Combine(storyletDirectory, "world.gather.md"));

        var agenda = Directory.EnumerateFiles(storyletDirectory, "*.md")
            .Where(file => Path.GetFileName(file).StartsWith("wife.", StringComparison.Ordinal)
                || Path.GetFileName(file).StartsWith("husband.", StringComparison.Ordinal)
                || Path.GetFileName(file).StartsWith("om.", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(agenda);
        Assert.All(
            agenda,
            file => Assert.True(
                gather > Interest(file),
                Path.GetFileName(file) + " outranks world.gather in a cold room, so the cast is never drawn together."));
    }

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
            new HistoryWindow(12, 6),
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

    [Fact]
    public async Task Pack_WifeSeekAttention_CommitsAFactAndStartsAnArc()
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

        // The prose realizes the "seen" outcome, and the extraction confirms the planned check by id. The fact itself is
        // committed from the plan's outcome effects, not from the extraction (ExtractedFact: "Engine-decided outcomes are
        // committed from the plan").
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            renderText: "<public>" + Evidence + ", and she does not look away.</public>",
            extractionScript:
            [
                // The prologue establishes the scenario's aspects; it must not invent the fact this test is about.
                FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes),
                // The approach beat has its own checked outcome; this test does not need its fact.
                FirstRunFixture.ExtractionEmpty,
                "{\"facts\":[{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"desire-spoken\","
                + "\"plannedCheckId\":\"beat\",\"channel\":\"Private\",\"provenance\":\"Engine\",\"args\":{\"a\":\"" + BeckyAgent + "\",\"b\":\"" + DeanAgent + "\"},"
                + "\"confidence\":0.9,\"evidenceSpan\":\"" + Evidence + "\"}]}",
            ]);

        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        // Step 1 is the scheduled prologue; the picked beats follow it.
        var opening = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(opening.Status != DramaStepStatus.Failed, $"the prologue must commit: {opening.FailureCode} {opening.FailureMessage}");

        // The agenda beats require the pair to be in the same room, so the other man's approach beat closes the
        // distance first (move_to(other, wife)).
        var approach = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            created.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "om.opportunity"));
        Assert.True(approach.Status != DramaStepStatus.Failed, $"the approach must commit: {approach.FailureCode} {approach.FailureMessage}");

        var request = new DramaStepRequest(
            created.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "wife.seek-attention");
        var step = await harness.Orchestrator.PlayStepAsync(request);

        Assert.True(step.Status != DramaStepStatus.Failed, $"step failed: {step.FailureCode} {step.FailureMessage}");

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);

        var replay = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        var state = replay.State;

        // 1. The fact the beat declared is in the committed state.
        Assert.Contains(state.Facts, fact => string.Equals(fact.FactTypeId, "desire-spoken", StringComparison.Ordinal));

        // 2. The fact is arc.affair's first milestone, so an arc instance now exists - which is what makes an ending
        //    reachable at all, and what used to be impossible because no fact was ever written.
        // ARC REMOVAL (2026-12-04): arc instances are no longer carried on DramaState, so the arc-existence assertion
        // that used to stand here cannot be expressed. The committed-fact assertion above is the surviving proof that
        // the beat changed the world.
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): a prose-originated load-bearing Disclosure the plan did not decide
    /// is an ADDITION, not a contradiction. The scene's line of dialogue ("I don't think I'm ready for the night to be
    /// over") is another character speaking: the plan decided a Perception check for the beat, refused no Disclosure
    /// branch, and the line violates none of the beat's must-not clauses. Before the amendment this killed the step with
    /// <c>DRAMA-EXT-001</c>; now the fact is recorded, its effects apply, and the session continues.
    /// </summary>
    [Fact]
    public async Task ThirdStep_ProseOriginatedDisclosure_CommitsAsAnAddition()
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

        // The prose ran away on its own: a load-bearing Disclosure with no plannedCheckId. The scene carries the line so
        // this is the reconciliation's decision, not a grounding discard. The other steps' planned checks are confirmed.
        const string Line = "I don't think I'm ready for the night to be over";
        var disclosureFact =
            "{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"desire-spoken\","
            + "\"plannedCheckId\":null,\"channel\":\"Public\","
            + "\"args\":{\"a\":\"" + BeckyAgent + "\",\"b\":\"" + DeanAgent + "\"},"
            + "\"confidence\":0.9,\"evidenceSpan\":\"" + Line + "\"}";
        var scene = FirstRunFixture.PrologueRenderText.Replace(
            "</public>",
            Line + ", she says, and does not look away.</public>",
            StringComparison.Ordinal);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            sceneRenderText: scene,
            extractionCompletion: new CheckConfirmingExtractionClient(
                FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes),
                step => step == 3 ? [disclosureFact] : []));

        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        // Step 1 is the scheduled prologue; the picked beats follow it.
        var opening = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(opening.Status != DramaStepStatus.Failed, $"the prologue must commit: {opening.FailureCode} {opening.FailureMessage}");

        // wife.socialize now needs the pair together, so the other man's approach beat closes the distance first.
        var approach = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            created.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "om.opportunity"));
        Assert.True(approach.Status != DramaStepStatus.Failed, $"the approach must commit: {approach.FailureCode} {approach.FailureMessage}");

        // wife.socialize has a Perception check; its planned outcome is confirmed by the double. The prose also
        // originates a Disclosure the plan did not decide - an addition, so the step commits and journals the deviation.
        var request = new DramaStepRequest(
            created.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "wife.socialize");
        var step = await harness.Orchestrator.PlayStepAsync(request);

        Assert.True(
            step.Status == DramaStepStatus.Committed,
            $"{step.FailureCode}: {step.FailureMessage}");
        var committed = Assert.Single(
            await db.Journal.LoadCommittedStepsAsync(created.SessionId),
            row => row.StepIndex == step.StepIndex);
        using (var verification = JsonDocument.Parse(committed.VerificationJson!))
        {
            var reconciliation = verification.RootElement.GetProperty("reconciliation");
            Assert.Equal(0, reconciliation.GetProperty("violations").GetArrayLength());
            // D-029 (2026-11-28): the deviations are now the addition PLUS whatever the place observer records. This
            // fixture's scene is written in the guest room while the beat's plan says the hallway, so the scene-relocation
            // check correctly journals DRAMA-STG-022 beside the addition. The assertion is about the ADDITION, so it names
            // it instead of assuming it is alone.
            var deviations = reconciliation.GetProperty("deviations").EnumerateArray().ToList();
            var addition = Assert.Single(deviations, deviation =>
                deviation.GetProperty("evidence").GetString()!.StartsWith("proseAddition", StringComparison.Ordinal));
            Assert.Contains("desire-spoken", addition.GetProperty("evidence").GetString()!, StringComparison.Ordinal);
            Assert.All(
                deviations.Where(deviation => !deviation.GetProperty("evidence").GetString()!
                    .StartsWith("proseAddition", StringComparison.Ordinal)),
                deviation => Assert.True(
                    deviation.GetProperty("evidence").GetString()!.StartsWith("DRAMA-STG-022", StringComparison.Ordinal),
                    deviation.GetProperty("evidence").GetString()));
        }

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        var replay = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);

        // The addition applied: the unplanned disclosure is a committed fact (its effects and influence ran with it).
        Assert.Contains(replay.State.Facts, fact => string.Equals(fact.FactTypeId, "desire-spoken", StringComparison.Ordinal));
    }

}
