using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The approach beat must be able to start the scenario: while the pair are apart and the other man has already noticed
/// her, <c>om.opportunity</c> outranks the couple's routine agendas (interest 9 vs 8) and is the step's drawn storylet.
/// Once they are together, its <c>not together</c> precondition fails and it stops competing.
/// </summary>
public sealed class ApproachSalienceTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string TheoAgent = "other2";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string Approach = "om.opportunity";
    private const string ShapeStorylet = "test.approach.shape";

    [Fact]
    public async Task ApproachBeat_OutranksTheCouplesRoutine_WhileApart_AndStopsCompetingOnceTogether()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var (harness, sessionId) = await StartAsync(db);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.Equal(DramaStepStatus.Committed, prologue.Status);

        var afterPrologue = await harness.Replayer.ReplayToAsync(sessionId, prologue.StepIndex);
        Assert.NotEqual(
            afterPrologue.State.Agents[BeckyAgent].LocationId,
            afterPrologue.State.Agents[DeanAgent].LocationId);

        // STEP 1 - THE PARTY AS CONCURRENT ARENAS (2026-11-23): the night now begins with the ARRIVAL beat, which owns the
        // first ordinary draw (its `content:arrival` reservation) and gathers the three in one room. The state this test
        // measures is the one AFTER the party began: a shape beat records that the party had gathered and then scattered
        // them (the wife and the other man in the kitchen, the husband in the hall), which is the live shape the approach
        // beats exist for.
        var shape = await harness.Orchestrator.PlayStepAsync(Picked(sessionId, ShapeStorylet));
        Assert.Equal(DramaStepStatus.Committed, shape.Status);
        var shaped = await harness.Replayer.ReplayToAsync(sessionId, shape.StepIndex);
        Assert.NotEqual(
            shaped.State.Agents[BeckyAgent].LocationId,
            shaped.State.Agents[DeanAgent].LocationId);

        // Step 2: apart, noticed present. The approach must beat every eligible wife/husband routine on salience.
        // The operator picks it here so the salience comparison is deterministic: the selector is a weighted draw, so a
        // lower-salience routine can legitimately win a draw even when the approach outranks it.
        var natural = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.Equal(DramaStepStatus.Committed, natural.Status);

        var approachReport = await EligibilityAsync(db, sessionId, natural.StepIndex);
        var approachRow = approachReport.Candidates.Single(row => string.Equals(row.StoryletId, Approach, StringComparison.Ordinal));
        Assert.True(approachRow.Eligible);

        // The escalation beats now GATHER TOO (they declare move_to('other','wife')), so one of them may legitimately be
        // the highest row while the pair are apart: a charged situation outranking a room change is the design. The bar
        // this test exists for is unchanged: the approach still outranks the couple's ROUTINE beats, which are the ones
        // that would otherwise keep the cast apart all night.
        var highest = approachReport.Candidates
            .Where(row => row.Eligible && !row.StoryletId.StartsWith("ladder.", StringComparison.Ordinal))
            .Where(row => !string.Equals(row.StoryletId, "wife.keep-distance", StringComparison.Ordinal)
                && !string.Equals(row.StoryletId, "wife.keep-distance.witnessed", StringComparison.Ordinal))
            .OrderByDescending(row => row.Salience)
            .First();
        Assert.Equal(Approach, highest.StoryletId);
        var routines = approachReport.Candidates
            .Where(row => row.Eligible
                && (row.StoryletId.StartsWith("wife.", StringComparison.Ordinal)
                    || row.StoryletId.StartsWith("husband.", StringComparison.Ordinal)))
            // The temptation family is an ESCALATION beat, not a routine: it outranking the approach while they are apart
            // is exactly the new behaviour (it gathers too), and it was the wife's routine set that this bar was written
            // against.
            .Where(row => !string.Equals(row.StoryletId, "wife.keep-distance", StringComparison.Ordinal)
                && !string.Equals(row.StoryletId, "wife.keep-distance.witnessed", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(routines);
        foreach (var routine in routines)
        {
            Assert.True(
                approachRow.Salience > routine.Salience,
                $"{Approach} ({approachRow.Salience}) must outrank routine '{routine.StoryletId}' ({routine.Salience}).");
        }

        var approach = natural;
        if (!string.Equals(approachReport.Drawn, Approach, StringComparison.Ordinal))
        {
            approach = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
                sessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                Approach));
            Assert.Equal(DramaStepStatus.Committed, approach.Status);
        }

        var afterApproach = await harness.Replayer.ReplayToAsync(sessionId, approach.StepIndex);
        Assert.Equal(
            afterApproach.State.Agents[BeckyAgent].LocationId,
            afterApproach.State.Agents[DeanAgent].LocationId);

        // Step 3: together now, so the approach is ineligible and no om beat outranks the couple.
        var next = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.Equal(DramaStepStatus.Committed, next.Status);

        var togetherReport = await EligibilityAsync(db, sessionId, next.StepIndex);
        var ineligible = togetherReport.Candidates.Single(row => string.Equals(row.StoryletId, Approach, StringComparison.Ordinal));
        Assert.False(ineligible.Eligible);
        Assert.Contains("preconditions", ineligible.Failed, StringComparer.Ordinal);
        Assert.NotEqual(Approach, togetherReport.Drawn);

        var bestCouple = togetherReport.Candidates
            .Where(row => row.Eligible
                && (row.StoryletId.StartsWith("wife.", StringComparison.Ordinal)
                    || row.StoryletId.StartsWith("husband.", StringComparison.Ordinal)))
            .Select(row => row.Salience)
            .DefaultIfEmpty(0m)
            .Max();
        foreach (var om in togetherReport.Candidates.Where(row => row.Eligible && row.StoryletId.StartsWith("om.", StringComparison.Ordinal)))
        {
            Assert.True(
                om.Salience <= bestCouple,
                $"while together, '{om.StoryletId}' ({om.Salience}) must not outrank the couple ({bestCouple}).");
        }
    }

    [Fact]
    public void OnlyTheApproachBeatHasInterestNine()
    {
        var storyletDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var nine = new List<string>();
        foreach (var file in Directory.GetFiles(storyletDirectory, "*.md"))
        {
            var payload = File.ReadLines(file).First(line => line.StartsWith("{\"", StringComparison.Ordinal));
            using var document = JsonDocument.Parse(payload);
            // C5 (2026-12-01): the approach beat's interest is no longer the literal 9 — it is a CEL whose FLOOR is 9
            // (the travel beat must outrank the routine 8 and stay below the charged 12-44), so the marker is the floor.
            if (document.RootElement.TryGetProperty("interest", out var interest)
                && interest.ValueKind == JsonValueKind.String
                && (string.Equals(interest.GetString(), "9", StringComparison.Ordinal)
                    || interest.GetString()!.StartsWith("clamp(9", StringComparison.Ordinal)))
            {
                nine.Add(Path.GetFileNameWithoutExtension(file));
            }
        }

        Assert.Equal([Approach], nine);
    }

    private static async Task<EligibilityReport> EligibilityAsync(DramaTestDb db, string sessionId, int stepIndex)
    {
        var step = (await db.Journal.LoadStepsAsync(sessionId))
            .Single(record => record.StepIndex == stepIndex
                && record.Status == DramaStepStatus.Committed
                && record.Kind != DramaStepKind.Genesis);
        Assert.NotNull(step.EligibilityJson);
        var report = JsonSerializer.Deserialize<EligibilityReport>(step.EligibilityJson!, DramaJson.Options);
        Assert.NotNull(report);
        return report;
    }

    private static async Task<(FirstRunHarness Harness, string SessionId)> StartAsync(DramaTestDb db)
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        // E1 (2026-12-01): this fixture shapes a ONE-suitor night; keep the topology it was written for.
        // O-CD-11 (2026-12-01): the one-suitor topology is a first-class fixture - the setup is built from the
        // pack's own object (places added, Sam removed) and handed to the session as its resolved setup.
        var oneSuitorSetupJson = await PartySetupFixture.SetupJsonAsync(db, ScenarioId, oneSuitor: true);

        // STEP 1 - THE PARTY AS CONCURRENT ARENAS: the shape beat this test pins to produce the "party began, then they
        // scattered" state. `gathered` is the arrival beat's own no-repeat fact, so its presence switches the arrival
        // reservation off exactly as a real night's arrival would.
        await SeedStoryletAsync(
            db,
            ShapeStorylet,
            [
                Move(BeckyAgent, "kitchen"),
                Move(DeanAgent, "game-room"),
                Move(KenAgent, "hallway"),
                "fact('scene-beat', {code: 'world.join-the-party'}, channel: 'Public')",
                "fact('gathered', {a: '" + BeckyAgent + "', b: '" + DeanAgent + "', c: '" + KenAgent + "'}, "
                    + "channel: 'Public')",
                "fact('scene-beat', {code: '" + ShapeStorylet + "'}, channel: 'Public')",
            ]);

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
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313,
            resolvedSetupJson: oneSuitorSetupJson);

        // The prologue establishes the aspects. A prose-originated Perception fact is not injected here: with the seeded
        // §13 policy, a Perception fact the plan did not decide is a rejection, and the prologue has no planned check.
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        return (harness, created.SessionId);
    }

    private static string Move(string agentId, string locationId) => $"move('{agentId}', '{locationId}')";

    private static async Task SeedStoryletAsync(DramaTestDb db, string storyletId, IReadOnlyList<string> effects)
    {
        var payload = DramaFixtures.MakeStorylet(
            storyletId,
            initiatorRole: "wife",
            roles: [DramaFixtures.Role("wife", order: 0, renders: true)],
            effects: effects,
            // The shape beat plays exactly once: its own trace is the no-repeat gate, so the ordinary draw that follows
            // it cannot re-draw it (a duration cooldown would depend on how far the clock moved).
            preconditions: $"not exists(fact('scene-beat', {{code: '{storyletId}'}}))",
            cooldown: new StoryletCooldown(60, null, new StoryletScope()));
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.Storylet,
            storyletId,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-approach-salience",
            storyletId,
            "A test beat that stages the live shape.",
            "[]",
            JsonSerializer.Serialize(payload.Payload, DramaJson.Options),
            "hash-Storylet-" + storyletId,
            DateTime.UtcNow,
            "seeder:test-approach-salience"));
    }

    private static DramaStepRequest Picked(string sessionId, string storyletId)
        => new(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            storyletId);
}
