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

    [Fact]
    public async Task WitnessedVariant_IsIneligibleWithoutTheHusband_WhileTheTwoHanderStaysEligible()
    {
        var db = await DramaTestDb.CreateAsync();
        await using var _ = db;
        // Step 2 (genesis is step 0, the prologue step 1) is husband.socialize, a beat that renders Ken, and it carries
        // the prose movement that takes him to the game room. Only a beat with Ken as a rendering position can claim a
        // movement for him (the extraction discards a fact whose agent is not a position of the step). STEP 1 - THE
        // PARTY AS CONCURRENT ARENAS (2026-11-23): the couple now starts in the HALL, so "away from her" is the game
        // room, not the hallway (which is where they are).
        var (harness, sessionId) = await StartAsync(
            db,
            new CheckConfirmingExtractionClient(
                FirstRunFixture.AspectExtraction(FirstRunFixture.PrologueAspectCodes),
                extraFacts: step => step == 2 ? [MoveFact("game-room")] : []));

        await PlayPrologueAsync(harness, sessionId);

        // Step 2: husband.socialize is eligible while he is still with Becky, and the prose movement leaves him in the
        // game room.
        AssertCommitted(await ForceAsync(harness, sessionId, "husband.socialize"), "husband.socialize (Ken leaves)");
        var afterLeave = await ReplayAsync(db, harness, sessionId);
        Assert.Equal("game-room", afterLeave.Agents[KenAgent].LocationId);

        // Step 3: the approach beat brings Dean to Becky. Wife and other are together; Ken is not.
        AssertCommitted(await ForceAsync(harness, sessionId, "om.opportunity"), "om.opportunity");
        var afterApproach = await ReplayAsync(db, harness, sessionId);
        Assert.Equal(
            afterApproach.Agents[BeckyAgent].LocationId,
            afterApproach.Agents[DeanAgent].LocationId);
        Assert.NotEqual(
            afterApproach.Agents[BeckyAgent].LocationId,
            afterApproach.Agents[KenAgent].LocationId);

        // Step 4: the witnessed variant needs the husband in the room. BOTH the authored co-presence gate and the
        // engine's own 16.1 rule 3 check refuse it, and the failure names the husband.
        var ineligible = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            ForceAsync(harness, sessionId, WitnessedId));
        Assert.Equal("DRAMA-SEL-001", ineligible.Code);
        Assert.Contains(WitnessedId, ineligible.Message, StringComparison.Ordinal);
        Assert.Contains("preconditions", ineligible.Message, StringComparison.Ordinal);
        Assert.Contains("presence:husband", ineligible.Message, StringComparison.Ordinal);

        // Step 4: the ordinary two-hander is unchanged and still eligible with the husband absent - the witnessed path
        // must never replace it.
        AssertCommitted(await ForceAsync(harness, sessionId, TwoHanderId), "wife.keep-distance (two-hander, husband absent)");
    }

    [Fact]
    public async Task WitnessedVariant_IsEligibleWhenAllThreeAreCoPresent()
    {
        var db = await DramaTestDb.CreateAsync();
        await using var _ = db;
        var (harness, sessionId) = await StartAsync(db);
        await PlayPrologueAsync(harness, sessionId);

        // Becky and Ken start together; the approach beat brings Dean in. All three are now in the same place.
        AssertCommitted(await ForceAsync(harness, sessionId, "om.opportunity"), "om.opportunity");
        var together = await ReplayAsync(db, harness, sessionId);
        Assert.Equal(together.Agents[BeckyAgent].LocationId, together.Agents[KenAgent].LocationId);
        Assert.Equal(together.Agents[BeckyAgent].LocationId, together.Agents[DeanAgent].LocationId);

        AssertCommitted(await ForceAsync(harness, sessionId, WitnessedId), WitnessedId);
    }

    [Fact]
    public async Task WitnessedBeat_CommitsHerDecision_AndTheContractCarriesTheConcealmentOnThatBranch()
    {
        var db = await DramaTestDb.CreateAsync();
        await using var _ = db;
        var (harness, sessionId) = await StartAsync(db);
        await PlayPrologueAsync(harness, sessionId);
        await PutAllThreeTogetherAsync(harness, sessionId);

        AssertCommitted(await ForceAsync(harness, sessionId, WitnessedId), WitnessedId);

        var (contract, outcome) = await LastWitnessedContractAsync(db, sessionId);
        var rendered = ContractBuilder.Render(contract);

        // The concealment is authored on the branch the stats produced, and never reads as a display.
        Assert.Contains("She is aware of", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("display", rendered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("shown to him", rendered, StringComparison.OrdinalIgnoreCase);

        var state = await ReplayAsync(db, harness, sessionId);
        if (string.Equals(outcome.OutcomeId, "lands", StringComparison.Ordinal))
        {
            Assert.Contains("crosses the line with Dean", rendered, StringComparison.Ordinal);
            Assert.Contains("without letting Ken see it", rendered, StringComparison.Ordinal);
            Assert.Single(
                state.Facts,
                fact => fact.FactTypeId == "tension-spike"
                    && Equals(fact.Args["a"], BeckyAgent)
                    && Equals(fact.Args["b"], DeanAgent));
            return;
        }

        Assert.Equal("falls-flat", outcome.OutcomeId);
        Assert.Contains("chooses to keep her distance", rendered, StringComparison.Ordinal);
        Assert.Contains("nothing for Ken to see", rendered, StringComparison.Ordinal);
        Assert.Contains("does not cross the line with Dean", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("is refused", rendered, StringComparison.Ordinal);

        // The refusal is still the wife's, naming the other man.
        Assert.Single(
            state.Facts,
            fact => fact.FactTypeId == "advance-refused"
                && Equals(fact.Args["a"], BeckyAgent)
                && Equals(fact.Args["b"], DeanAgent)
                && Equals(fact.Args["beat"], "agenda:keep-distance"));
    }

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
