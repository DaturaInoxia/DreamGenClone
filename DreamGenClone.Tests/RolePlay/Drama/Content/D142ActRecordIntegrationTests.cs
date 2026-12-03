using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-142 (spec v2 §9/§10): THE ACT RECORD, END TO END, ON THE REAL PACK. The unit tests pin the reader and the clauses;
/// this one proves the ENGINE writes the record when an act actually lands, that the boundary stamps it with the scene, that
/// the next act's beat closes it as <c>escalated</c> and opens its own, and that the second beat's contract carries the
/// continuity clause instead of the one-act rule. That is the whole change as a writer would meet it.
/// </summary>
public sealed class D142ActRecordIntegrationTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    [Fact]
    public async Task AnActThatLands_WritesTheRecord_AndTheNextActClosesItAsEscalated()
    {
        await using var db = await DramaTestDb.CreateAsync();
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
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 11);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);
        // A wife whose state says yes: the acts' willingness gates are content, and this test is about the record.
        await WillingWife.PinAsync(harness.Service, created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.Equal(DramaStepStatus.Committed, prologue.Status);

        // The party gathers: the acts need the pair together, and `om.opportunity` is the scenario's own beat for crossing
        // the house to her. It is not part of what is under test; the record is.
        var afterPrologue = await HeadAsync(harness, created.SessionId);
        var together = string.Equals(
            afterPrologue.Agents[BeckyAgent].LocationId,
            afterPrologue.Agents[DeanAgent].LocationId,
            StringComparison.Ordinal);
        if (!together)
        {
            var approach = await harness.Orchestrator.PlayStepAsync(Pinned(created.SessionId, "om.opportunity"));
            Assert.True(approach.Status == DramaStepStatus.Committed, $"{approach.FailureCode}: {approach.FailureMessage}");
        }

        // 1c: the first act lands. Its record names the pair, the code, the act's own words, the step and the scene.
        var first = await harness.Orchestrator.PlayStepAsync(Pinned(created.SessionId, "act.kiss"));
        Assert.True(first.Status == DramaStepStatus.Committed, $"{first.FailureCode}: {first.FailureMessage}");

        var opened = await OpenActOfAsync(harness, created.SessionId);
        Assert.Equal("1c", opened.Code);
        Assert.Equal("a kiss", opened.What);
        Assert.Equal(1, opened.Scene);

        // 1d: the next act. The open 1c is closed FIRST (escalated), and the new record names 1d.
        var second = await harness.Orchestrator.PlayStepAsync(Pinned(created.SessionId, "act.neck"));
        Assert.True(second.Status == DramaStepStatus.Committed, $"{second.FailureCode}: {second.FailureMessage}");

        var head = await HeadAsync(harness, created.SessionId);
        var closes = head.Facts
            .Where(fact => string.Equals(fact.FactTypeId, ActContinuity.ClosedFactType, StringComparison.Ordinal))
            .ToList();
        Assert.Contains(closes, fact =>
            string.Equals(fact.Args["code"] as string, "1c", StringComparison.Ordinal)
            && string.Equals(fact.Args["how"] as string, ActContinuity.EscalatedHow, StringComparison.Ordinal));

        var reopened = ActContinuity.Open(head.Facts, BeckyAgent, DeanAgent);
        Assert.NotNull(reopened);
        Assert.Equal("1d", reopened!.Code);

        // And the second beat's contract told the writer to continue, not to start one act and stop.
        var plan = JsonSerializer.Deserialize<StepPlan>(
            (await db.Journal.LoadStepsAsync(created.SessionId))
                .Last(record => record.StepIndex == second.StepIndex && record.Status == DramaStepStatus.Committed)
                .PlanJson!,
            DramaJson.Options);
        Assert.NotNull(plan);

        var wife = plan!.Positions.Single(position => position.AgentId == BeckyAgent).Contract;
        Assert.DoesNotContain(ContractBuilder.OneActClause, wife.MustInclude);
        Assert.DoesNotContain(ContractBuilder.NewActProhibition, wife.MustNot);
        Assert.Contains(
            wife.MustInclude,
            clause => clause.StartsWith(ContractBuilder.ContinuityClauseBody, StringComparison.Ordinal));
        Assert.Contains(wife.MustInclude, clause => clause.Contains("a kiss", StringComparison.Ordinal));
    }

    private static DramaStepRequest Pinned(string sessionId, string storyletId)
        => new(sessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), storyletId);

    private static async Task<OpenAct> OpenActOfAsync(FirstRunHarness harness, string sessionId)
    {
        var head = await HeadAsync(harness, sessionId);
        var open = ActContinuity.Open(head.Facts, BeckyAgent, DeanAgent);
        Assert.NotNull(open);
        return open!;
    }

    private static async Task<DramaState> HeadAsync(FirstRunHarness harness, string sessionId)
    {
        var record = await harness.Db.Sessions.GetSessionAsync(sessionId);
        Assert.NotNull(record);
        var head = await harness.Replayer.ReplayToAsync(sessionId, record!.HeadStepIndex);
        return head.State;
    }
}

