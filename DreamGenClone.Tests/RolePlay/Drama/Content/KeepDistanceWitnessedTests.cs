using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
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

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The WITNESSED variant <c>wife.keep-distance.witnessed</c>, driven end to end on the REAL pack. It is additive: the
/// ordinary two-hander <c>wife.keep-distance</c> still exists and stays eligible with the husband absent, and it is
/// forced in the ineligibility test below to prove that. The witnessed variant is the public-facade path: Becky is
/// tempted by Dean while Ken is IN the room, and she can close the distance without letting Ken see or keep it. The
/// check is hers (a Crossing step decided by her stats); the concealment travels in the action and on both branches.
/// It is not a display and the affair does not have to happen in front of him - this is one path among the ordinary
/// beats.
/// <para>
/// Driven assertions against the shipped content and the real orchestrator:
/// <list type="bullet">
/// <item>the witnessed variant is INELIGIBLE when the husband is not co-present, while the ordinary two-hander is
/// still eligible in the same state;</item>
/// <item>the witnessed variant is eligible when all three are co-present;</item>
/// <item>a lands step commits <c>tension-spike{a: wife, b: other}</c> and its contract states that she chose to close
/// without Ken seeing it;</item>
/// <item>a falls-flat step's contract states that she chose to keep the distance and that Ken saw nothing, and the
/// refusal is still hers.</item>
/// </list>
/// The branch is decided by the real check draw, so each branch test plays until the draw produces it (the same
/// deterministic loop <c>ReaffirmAsync</c> uses for <c>wife.couple-time</c>); the arc recognizers are retired so a
/// session cannot complete while the loop is running.
/// </para>
/// </summary>
public sealed class KeepDistanceWitnessedTests
{
    private const string WitnessedId = "wife.keep-distance.witnessed";
    private const string TwoHanderId = "wife.keep-distance";

    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const int BranchAttempts = 12;

    private static async Task PutAllThreeTogetherAsync(FirstRunHarness harness, string sessionId)
        => AssertCommitted(await ForceAsync(harness, sessionId, "om.opportunity"), "om.opportunity");

    private static async Task PlayPrologueAsync(FirstRunHarness harness, string sessionId)
        => AssertCommitted(
            await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId)),
            "prologue");

    private static async Task<(FirstRunHarness Harness, string SessionId)> StartAsync(
        DramaTestDb db,
        ICompletionClient? extraction = null)
    {
        try
        {
            var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
            var seeder = new DramaContentSeeder(
                db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
            await seeder.SeedAsync(packDirectory);

            // Measurement isolation (RealPackMeasurementSession): retirement keeps the session from completing on an
            // unrelated basin while the loop searches for a branch.
            foreach (var entry in await db.Catalog.QueryAsync(
                         CatalogKinds.ArcRecognizer, "Global", DramaCatalogStatus.Active, CancellationToken.None))
            {
                await db.Catalog.RetireAsync(CatalogKinds.ArcRecognizer, entry.EntryId, CancellationToken.None);
            }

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
                extractionScript: extraction is null ? FirstRunFixture.PrologueThenOrdinaryExtraction : null,
                extractionCompletion: extraction,
                projectorOverride: new NoOpProjector());
            await harness.Service.AutoAcceptGenesisAsync(created.SessionId);
            return (harness, created.SessionId);
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    private static async Task<DramaStepResult> ForceAsync(FirstRunHarness harness, string sessionId, string storyletId)
        => await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: storyletId));

    private static void AssertCommitted(DramaStepResult step, string what)
        => Assert.True(
            step.Status == DramaStepStatus.Committed,
            $"{what} did not commit: {step.Status} {step.FailureCode}: {step.FailureMessage}");

    private static async Task<DramaState> ReplayAsync(DramaTestDb db, FirstRunHarness harness, string sessionId)
    {
        var record = await db.Sessions.GetSessionAsync(sessionId, CancellationToken.None);
        Assert.NotNull(record);
        var replay = await harness.Replayer.ReplayToAsync(sessionId, record!.HeadStepIndex);
        return replay.State;
    }

    /// <summary>The wife's contract and the resolved outcome of the most recently committed step.</summary>
    private static async Task<(BeatContract Contract, ContractOutcome Outcome)> LastWitnessedContractAsync(
        DramaTestDb db,
        string sessionId)
    {
        var steps = await db.Journal.LoadCommittedStepsAsync(sessionId);
        var plan = JsonSerializer.Deserialize<StepPlan>(steps[^1].PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        Assert.Equal(WitnessedId, plan!.StoryletId);
        // The check is the wife's decision, so the resolved outcome is on HER contract; the husband is a rendering
        // position of the scene, not the subject of the check.
        var position = Assert.Single(plan.Positions, item => item.AgentId == BeckyAgent);
        var outcome = Assert.Single(position.Contract.ResolvedOutcomes!);
        return (position.Contract, outcome);
    }

    /// <summary>A prose-originated <c>moved</c> fact for Ken; the evidence is a verbatim line of the canned scene.</summary>
    private static string MoveFact(string location)
        => JsonSerializer.Serialize(
            new
            {
                agentId = KenAgent,
                factTypeId = "moved",
                plannedCheckId = (string?)null,
                args = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["a"] = KenAgent,
                    ["loc"] = location,
                },
                channel = "Public",
                confidence = 0.9m,
                evidenceSpan = "the door is not quite shut behind them",
            },
            DramaJson.Options);

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
